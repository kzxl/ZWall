using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ZWall.Services;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;

namespace ZWall.Services;

public class TrayIconService : IDisposable
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private readonly Scheduler _scheduler;
    private readonly Action _showMainWindowAction;
    private readonly Action _exitAppAction;

    private NotifyIcon? _trayIcon;
    private Icon? _loadedIcon;
    private Font? _menuFont;
    private bool _disposed;

    private readonly Action<bool> _onPauseChangedHandler;
    private readonly Action _onWallpaperChangedHandler;

    public TrayIconService(Scheduler scheduler, Action showMainWindowAction, Action exitAppAction)
    {
        _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        _showMainWindowAction = showMainWindowAction ?? throw new ArgumentNullException(nameof(showMainWindowAction));
        _exitAppAction = exitAppAction ?? throw new ArgumentNullException(nameof(exitAppAction));

        _onPauseChangedHandler = _ => UpdateTrayTooltip();
        _onWallpaperChangedHandler = UpdateTrayTooltip;

        _scheduler.OnPauseStateChanged += _onPauseChangedHandler;
        _scheduler.OnWallpaperChanged += _onWallpaperChangedHandler;

        InitTrayIcon();
    }

    private void InitTrayIcon()
    {
        _menuFont = SystemFonts.MenuFont;
        var contextMenu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            Font = _menuFont,
            ShowImageMargin = false
        };

        contextMenu.Opening += (_, _) => PopulateContextMenu(contextMenu);

        _loadedIcon = LoadAppIcon();

        _trayIcon = new NotifyIcon
        {
            Icon = _loadedIcon,
            ContextMenuStrip = contextMenu,
            Visible = true
        };

        UpdateTrayTooltip();

        _trayIcon.DoubleClick += (_, _) => _showMainWindowAction();
    }

    private void UpdateTrayTooltip()
    {
        if (_trayIcon == null) return;

        try
        {
            string stateKey = _scheduler.IsPaused ? "Tray_TooltipPaused" : "Tray_TooltipActive";
            string tooltip = LocalizationManager.Get(stateKey);

            if (tooltip.Length > 63)
            {
                tooltip = tooltip.Substring(0, 60) + "...";
            }

            _trayIcon.Text = tooltip;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TrayIconService] Failed to update tooltip: {ex.Message}");
        }
    }

    private void PopulateContextMenu(ContextMenuStrip menu)
    {
        // Recursively dispose old items first to prevent WinForms GDI handle leaks
        ClearAndDisposeMenu(menu);

        var items = menu.Items;
        bool canGoBack = _scheduler.History.CanGoBack;

        AddItem(items, LocalizationManager.Get("Menu_Next"), MenuPalette.TextPrimary, () => FireAndForget(() => _scheduler.ChangeWallpaperAsync()));
        AddItem(items, LocalizationManager.Get("Menu_Previous"), canGoBack ? MenuPalette.TextPrimary : MenuPalette.TextSecondary,
            () => FireAndForget(_scheduler.PreviousWallpaperAsync), enabled: canGoBack);
        AddItem(items, LocalizationManager.Get(_scheduler.IsPaused ? "Menu_Resume" : "Menu_Pause"), MenuPalette.TextPrimary, _scheduler.TogglePause);
        items.Add(new ToolStripSeparator());

        AddItem(items, LocalizationManager.Get("Menu_SaveAs"), MenuPalette.TextPrimary, SaveCurrentPictureAs);
        AddItem(items, LocalizationManager.Get("Menu_ViewCurrent"), MenuPalette.TextPrimary, () => OpenInExplorer(_scheduler.GetCurrentActiveWallpaperPath()));
        AddItem(items, LocalizationManager.Get("Menu_NeverShowAgain"), MenuPalette.Danger, () => FireAndForget(() => _scheduler.BlacklistCurrentAsync()));
        AddItem(items, LocalizationManager.Get("Menu_OpenCache"), MenuPalette.TextPrimary, OpenCacheFolder);
        items.Add(new ToolStripSeparator());

        AddMultiMonitorMenu(menu);

        AddItem(items, LocalizationManager.Get("Menu_ClearBackground"), MenuPalette.TextSecondary, _scheduler.ClearWallpaper);
        AddItem(items, LocalizationManager.Get("Menu_Settings"), MenuPalette.TextPrimary, _showMainWindowAction);
        items.Add(new ToolStripSeparator());

        AddItem(items, LocalizationManager.Get("Menu_Exit"), MenuPalette.Danger, _exitAppAction);
    }

    private void AddMultiMonitorMenu(ContextMenuStrip menu)
    {
        var monitors = WallpaperManager.GetMonitors();
        if (monitors.Count <= 1) return;

        var multiMenu = new ToolStripMenuItem(LocalizationManager.Get("Menu_MultiMonitor"))
        {
            ForeColor = MenuPalette.Accent,
            DropDown = new ToolStripDropDownMenu
            {
                Renderer = new DarkMenuRenderer(),
                Font = _menuFont ?? menu.Font,
                ShowImageMargin = false
            }
        };

        foreach (var monitor in monitors)
        {
            AddItem(multiMenu.DropDownItems, $"{LocalizationManager.Get("Menu_MonitorNext")} {monitor.FriendlyName}", MenuPalette.TextPrimary,
                () => FireAndForget(() => _scheduler.ChangeWallpaperForMonitorAsync(monitor.Index)));
        }

        multiMenu.DropDownItems.Add(new ToolStripSeparator());
        AddItem(multiMenu.DropDownItems, LocalizationManager.Get("Menu_SyncAll"), MenuPalette.Success, () => FireAndForget(() => _scheduler.ChangeWallpaperAsync()));

        menu.Items.Add(multiMenu);
        menu.Items.Add(new ToolStripSeparator());
    }

    private static void AddItem(ToolStripItemCollection items, string text, Color color, Action onClick, bool enabled = true)
    {
        var item = new ToolStripMenuItem(text) { ForeColor = color, Enabled = enabled };
        item.Click += (_, _) => onClick();
        items.Add(item);
    }

    private static void FireAndForget(Func<Task> action) => _ = RunGuardedAsync(action);

    private static async Task RunGuardedAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            Debug.WriteLine("[TrayIconService] Tray action cancelled.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TrayIconService] Tray action failed: {ex}");
        }
    }

    private static void ClearAndDisposeMenu(ContextMenuStrip menu)
    {
        for (int i = menu.Items.Count - 1; i >= 0; i--)
        {
            var item = menu.Items[i];
            if (item is ToolStripDropDownItem dropDownItem && dropDownItem.HasDropDownItems)
            {
                ClearAndDisposeDropDownItems(dropDownItem);
            }
            item.Dispose();
        }
        menu.Items.Clear();
    }

    private static void ClearAndDisposeDropDownItems(ToolStripDropDownItem container)
    {
        for (int i = container.DropDownItems.Count - 1; i >= 0; i--)
        {
            var sub = container.DropDownItems[i];
            if (sub is ToolStripDropDownItem subDrop && subDrop.HasDropDownItems)
            {
                ClearAndDisposeDropDownItems(subDrop);
            }
            sub.Dispose();
        }
        container.DropDownItems.Clear();
    }

    private void SaveCurrentPictureAs()
    {
        var currentImg = _scheduler.GetCurrentActiveWallpaperPath();
        if (string.IsNullOrEmpty(currentImg) || !File.Exists(currentImg))
        {
            MessageBox.Show(LocalizationManager.Get("Msg_NoActiveWallpaper"), LocalizationManager.Get("Msg_SaveTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var saveDialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = LocalizationManager.Get("Msg_SaveTitle"),
            Filter = "JPEG Image (*.jpg)|*.jpg|PNG Image (*.png)|*.png|All Files (*.*)|*.*",
            FileName = $"Wallpaper_{DateTime.Now:yyyyMMdd_HHmmss}.jpg",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
        };

        if (saveDialog.ShowDialog() == true)
        {
            try
            {
                File.Copy(currentImg, saveDialog.FileName, true);
                MessageBox.Show(LocalizationManager.Get("Msg_SaveWallpaperSuccess"), LocalizationManager.Get("Msg_SaveTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                string errMsg = string.Format(LocalizationManager.Get("Msg_SaveError"), ex.Message);
                MessageBox.Show(errMsg, LocalizationManager.Get("Msg_SaveTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    /// <summary>Selects the image in Explorer, or opens the cache folder when the file is missing.</summary>
    public static void OpenInExplorer(string? imagePath)
    {
        if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath))
        {
            OpenCacheFolder();
            return;
        }

        try
        {
            Process.Start("explorer.exe", $"/select,\"{imagePath}\"");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TrayIconService] Failed to open Explorer: {ex.Message}");
        }
    }

    public static void OpenCacheFolder()
    {
        var cachePath = Path.Combine(Path.GetTempPath(), "ZWall");
        if (!Directory.Exists(cachePath))
        {
            Directory.CreateDirectory(cachePath);
        }
        try
        {
            Process.Start("explorer.exe", cachePath);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TrayIconService] Failed to open cache folder: {ex.Message}");
        }
    }

    private static Icon LoadAppIcon()
    {
        // 1. Try extracting associated icon from current PE process executable (Fastest & 100% accurate in dev and single-file publish)
        try
        {
            var processPath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(processPath) && File.Exists(processPath))
            {
                var assocIcon = Icon.ExtractAssociatedIcon(processPath);
                if (assocIcon != null)
                {
                    return assocIcon;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TrayIconService] Failed to extract process icon: {ex.Message}");
        }

        // 2. Try loading from WPF pack application resource stream
        try
        {
            var resUri = new Uri("pack://application:,,,/app.ico", UriKind.Absolute);
            var streamInfo = Application.GetResourceStream(resUri);
            if (streamInfo != null)
            {
                using (streamInfo.Stream)
                {
                    return new Icon(streamInfo.Stream, 32, 32);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TrayIconService] Failed to load packed icon: {ex.Message}");
        }

        // 3. Try loading from filesystem candidates
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var candidates = new[]
            {
                Path.Combine(baseDir, "app.ico"),
                Path.Combine(baseDir, "assets", "app.ico"),
                Path.Combine(baseDir, "assets", "app_icon_32.png"),
                Path.Combine(baseDir, "assets", "app_icon.png")
            };

            foreach (var path in candidates)
            {
                if (File.Exists(path))
                {
                    if (path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
                    {
                        return new Icon(path, 32, 32);
                    }
                    else
                    {
                        using var img = new Bitmap(path);
                        var hIcon = img.GetHicon();
                        try
                        {
                            using var temp = Icon.FromHandle(hIcon);
                            return (Icon)temp.Clone();
                        }
                        finally
                        {
                            DestroyIcon(hIcon); // Explicitly release native Win32 GDI handle
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TrayIconService] Error loading icon: {ex.Message}");
        }

        return SystemIcons.Application;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _scheduler.OnPauseStateChanged -= _onPauseChangedHandler;
            _scheduler.OnWallpaperChanged -= _onWallpaperChangedHandler;

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                if (_trayIcon.ContextMenuStrip != null)
                {
                    ClearAndDisposeMenu(_trayIcon.ContextMenuStrip);
                    _trayIcon.ContextMenuStrip.Dispose();
                }
                _trayIcon.Dispose();
                _trayIcon = null;
            }

            if (_loadedIcon != null)
            {
                _loadedIcon.Dispose();
                _loadedIcon = null;
            }

            if (_menuFont != null)
            {
                _menuFont.Dispose();
                _menuFont = null;
            }

            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }

    private static class MenuPalette
    {
        public static readonly Color Background = Color.FromArgb(0x15, 0x18, 0x22);
        public static readonly Color Hover = Color.FromArgb(0x22, 0x27, 0x36);
        public static readonly Color Pressed = Color.FromArgb(0x1A, 0x1E, 0x2A);
        public static readonly Color Border = Color.FromArgb(0x24, 0x29, 0x34);
        public static readonly Color TextPrimary = Color.FromArgb(0xE6, 0xE8, 0xEE);
        public static readonly Color TextSecondary = Color.FromArgb(0x86, 0x8E, 0xA0);
        public static readonly Color Accent = Color.FromArgb(0x75, 0x95, 0xC3);
        public static readonly Color Success = Color.FromArgb(0x5B, 0xA1, 0x71);
        public static readonly Color Danger = Color.FromArgb(0xCC, 0x7D, 0x7D);
    }

    private class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable()) { }

        private class DarkColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => MenuPalette.Background;
            public override Color MenuBorder => MenuPalette.Border;
            public override Color MenuItemBorder => Color.Transparent;
            public override Color MenuItemSelected => MenuPalette.Hover;
            public override Color MenuItemSelectedGradientBegin => MenuPalette.Hover;
            public override Color MenuItemSelectedGradientEnd => MenuPalette.Hover;
            public override Color MenuItemPressedGradientBegin => MenuPalette.Pressed;
            public override Color MenuItemPressedGradientEnd => MenuPalette.Pressed;
            public override Color ImageMarginGradientBegin => MenuPalette.Background;
            public override Color ImageMarginGradientMiddle => MenuPalette.Background;
            public override Color ImageMarginGradientEnd => MenuPalette.Background;
            public override Color SeparatorDark => MenuPalette.Border;
            public override Color SeparatorLight => MenuPalette.Border;
        }
    }
}
