using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using ZWall.Models;
using ZWall.Services;
using ZWall.ViewModels;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;
using MessageBox = System.Windows.MessageBox;

namespace ZWall;

public partial class App : Application
{
    private const string MutexName = "Global\\ZWall_SingleInstance_Mutex";
    private static Mutex? _singleInstanceMutex;
    private TrayIconService? _trayIconService;
    private Scheduler? _scheduler;
    private MainWindow? _mainWindow;
    private AppSettings _settings = new();
    private readonly LiveWallpaperService _liveWallpaperService = new();

    [DllImport("kernel32.dll")]
    private static extern bool SetProcessWorkingSetSize(IntPtr proc, int min, int max);

    protected override void OnStartup(StartupEventArgs e)
    {
        // 1. Single Instance Check
        _singleInstanceMutex = new Mutex(true, MutexName, out bool isOnlyInstance);
        if (!isOnlyInstance)
        {
            MessageBox.Show("ZWall is already running in the System Tray.", "ZWall", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        AppDomain.CurrentDomain.UnhandledException += (_, ev) =>
        {
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "ZWall_error.log"), $"[{DateTime.Now}] [Unhandled] {ev.ExceptionObject}\n"); } catch { }
        };
        DispatcherUnhandledException += (_, ev) =>
        {
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "ZWall_error.log"), $"[{DateTime.Now}] [Dispatcher] {ev.Exception}\n"); } catch { }
            if (_trayIconService == null && _mainWindow == null)
            {
                MessageBox.Show($"ZWall encountered an error on startup:\n{ev.Exception.Message}", "ZWall Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
                return;
            }
            ev.Handled = true;
        };

        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // 2. Load Settings first so the saved theme is honored on startup
        _settings = AppSettings.Load();
        string activeSkin = NormalizeTheme(_settings.Theme);
        _settings.Theme = activeSkin;

        ZeroUI.Core.Theme.ZeroSkinManager.ResetToDefaults();
        ZeroUI.Wpf.Theme.ZeroThemeEngine.Initialize(this, activeSkin);
        ZeroUI.Wpf.Theme.ZeroWpfStyles.ApplyStyles(this);
        SyncZeroUiTokens();

        ZeroUI.Wpf.Theme.ZeroWpfTheme.ThemeChanged += () =>
        {
            Dispatcher.BeginInvoke(new Action(SyncZeroUiTokens));
        };

        UpdateAppLanguage(_settings.Language);

        _scheduler = new Scheduler(_settings);
        _scheduler.OnError += msg =>
        {
            Debug.WriteLine($"[App] Scheduler error: {msg}");
        };

        // 3. Initialize System Tray Service
        _trayIconService = new TrayIconService(_scheduler, ShowMainWindow, ExitApplication);

        // 4. Check Startup Arguments
        bool isHiddenStart = e.Args.Any(a => 
            a.Equals("--hidden", StringComparison.OrdinalIgnoreCase) || 
            a.Equals("/autostart", StringComparison.OrdinalIgnoreCase));

        _scheduler.Start(isBootDelayed: isHiddenStart);

        if (!isHiddenStart)
        {
            ShowMainWindow();
        }
        else
        {
            TrimWorkingSetMemory();
        }
    }

    public static void UpdateAppLanguage(string? lang)
    {
        LocalizationManager.CurrentLanguage = lang?.ToLowerInvariant() switch
        {
            "en" => AppLanguage.English,
            "bilingual" => AppLanguage.Bilingual,
            _ => AppLanguage.Vietnamese
        };
    }

    public void ShowMainWindow()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(ShowMainWindow));
            return;
        }

        if (_mainWindow == null || !_mainWindow.IsLoaded)
        {
            var viewModel = new MainViewModel(_settings, _scheduler!, () =>
            {
                _mainWindow?.Hide();
                TrimWorkingSetMemory();
            }, _liveWallpaperService);

            _mainWindow = new MainWindow(viewModel);
            _mainWindow.Closed += (_, _) =>
            {
                if (_mainWindow?.DataContext is IDisposable disposable)
                {
                    disposable.Dispose();
                }
                _mainWindow = null;
                TrimWorkingSetMemory();
            };
        }

        _mainWindow.Show();
        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }
        _mainWindow.Activate();
        _mainWindow.Focus();
    }

    public void TrimWorkingSetMemory()
    {
        try
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, -1, -1);
        }
        catch { }
    }

    private static string NormalizeTheme(string? theme)
    {
        return string.Equals(theme, "clean_light", StringComparison.OrdinalIgnoreCase)
            ? "clean_light"
            : "obsidian_dark";
    }

    public void ApplyTheme(string themeName)
    {
        ZeroUI.Wpf.Theme.ZeroThemeEngine.ApplySkin(NormalizeTheme(themeName));
        SyncZeroUiTokens();
    }

    private void SyncZeroUiTokens()
    {
        // Neutrals
        bool isDark = ZeroUI.Wpf.Theme.ZeroThemeEngine.IsDark;
        Color bgPrimary = GetZeroColor("ZeroUI.BgPrimary", isDark ? Colors.Black : Colors.White);
        Color bgCard = GetZeroColor("ZeroUI.BgCard", bgPrimary);
        Color bgActive = GetZeroColor("ZeroUI.BgActive", bgCard);
        Color bgInput = GetZeroColor("ZeroUI.BgInput", bgCard);
        Color bgHover = GetZeroColor("ZeroUI.BgHover", bgActive);
        Color bgMedia = Blend(isDark ? Colors.Black : Colors.SlateGray, bgPrimary, isDark ? 0.28 : 0.08);
        Color textPrimary = GetZeroColor("ZeroUI.TextPrimary", isDark ? Colors.White : Colors.Black);
        Color textSecondary = GetZeroColor("ZeroUI.TextSecondary", textPrimary);
        Color rawTextMuted = GetZeroColor("ZeroUI.TextMuted", textSecondary);
        Color borderDefault = GetZeroColor("ZeroUI.BorderDefault", bgHover);
        Color borderSubtle = GetZeroColor("ZeroUI.BorderSubtle", borderDefault);
        Color borderStrong = Blend(textSecondary, borderDefault, 0.35);

        SetBrush("BrushBgDark", bgPrimary);
        SetBrush("BrushBgCard", bgCard);
        SetBrush("BrushBgCardElevated", bgActive);
        SetBrush("BrushBgInput", bgInput);
        SetBrush("BrushBgHover", bgHover);
        SetBrush("BrushBgMedia", bgMedia);
        SetBrush("BrushBorderDefault", borderDefault);
        SetBrush("BrushBorderSubtle", borderSubtle);
        SetBrush("BrushBorderStrong", borderStrong);

        // Text with guaranteed WCAG AA contrast across card, input, primary, and active surfaces
        Color contrastTarget = isDark ? Colors.White : textPrimary;
        Color textMuted = EnsureContrastOnSurfaces(rawTextMuted, contrastTarget, 4.6, bgCard, bgInput, bgPrimary, bgActive);
        SetBrush("BrushTextPrimary", textPrimary);
        SetBrush("BrushTextSecondary", EnsureContrastOnSurfaces(textSecondary, contrastTarget, 4.6, bgCard, bgActive));
        SetBrush("BrushTextMuted", textMuted);

        // Accents
        Color rawAccent = GetZeroColor("ZeroUI.PrimaryAccent", textPrimary);
        Color accent = EnsureContrastOnSurfaces(rawAccent, contrastTarget, 4.6, bgCard, bgActive);
        Color accentDark = GetZeroColor("ZeroUI.PrimaryAccentDark", accent);
        Color secondaryAccent = GetZeroColor("ZeroUI.SecondaryAccent", accent);
        SetBrush("BrushPrimaryAccent", accent);
        SetBrush("BrushPrimaryAccentDark", accentDark);
        SetBrush("BrushSecondaryAccent", secondaryAccent);

        // Flat primary button tokens
        if (isDark)
        {
            SetBrush("BrushPrimaryFill", Blend(rawAccent, bgCard, 0.22));
            SetBrush("BrushPrimaryFillHover", Blend(rawAccent, bgCard, 0.32));
            SetBrush("BrushPrimaryBorder", accent);
            SetBrush("BrushTextOnPrimary", textPrimary);
        }
        else
        {
            SetBrush("BrushPrimaryFill", rawAccent);
            SetBrush("BrushPrimaryFillHover", accentDark);
            SetBrush("BrushPrimaryBorder", rawAccent);
            SetBrush("BrushTextOnPrimary", PickContrastText(rawAccent, textPrimary));
        }

        // Semantic triplets with WCAG AA contrast on both card and tinted background
        SetSemanticTokens("Success", GetZeroColor("ZeroUI.SuccessAccent", accent), bgCard, contrastTarget);
        SetSemanticTokens("Info", GetZeroColor("ZeroUI.InfoAccent", rawAccent), bgCard, contrastTarget);
        SetSemanticTokens("Warning", GetZeroColor("ZeroUI.WarningAccent", accent), bgCard, contrastTarget);
        SetSemanticTokens("Danger", GetZeroColor("ZeroUI.DangerAccent", accent), bgCard, contrastTarget);
    }

    private void SetSemanticTokens(string state, Color stateColor, Color bgCard, Color contrastTarget)
    {
        Color bg = Blend(stateColor, bgCard, 0.14);
        Color fg = EnsureContrastOnSurfaces(stateColor, contrastTarget, 4.6, bgCard, bg);
        SetBrush($"Brush{state}Accent", fg);
        SetBrush($"Brush{state}Fg", fg);
        SetBrush($"Brush{state}Bg", bg);
        SetBrush($"Brush{state}Border", Color.FromArgb(72, stateColor.R, stateColor.G, stateColor.B));
    }

    private static Color EnsureContrastOnSurfaces(Color foreground, Color toward, double minRatio, params Color[] backgrounds)
    {
        if (backgrounds.All(bg => ContrastRatio(foreground, bg) >= minRatio))
        {
            return foreground;
        }

        for (int step = 1; step <= 20; step++)
        {
            Color candidate = Blend(toward, foreground, step / 20.0);
            if (backgrounds.All(bg => ContrastRatio(candidate, bg) >= minRatio))
            {
                return candidate;
            }
        }

        return toward;
    }

    private Color GetZeroColor(string key, Color fallback)
    {
        return TryFindResource(key) switch
        {
            SolidColorBrush brush => brush.Color,
            Color color => color,
            _ => fallback
        };
    }

    private void SetBrush(string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        Resources[key] = brush;
    }

    private static Color Blend(Color foreground, Color background, double amount)
    {
        byte Mix(byte fg, byte bg) => (byte)Math.Round(bg + (fg - bg) * amount);
        return Color.FromArgb(255, Mix(foreground.R, background.R), Mix(foreground.G, background.G), Mix(foreground.B, background.B));
    }

    private static Color PickContrastText(Color background, Color textPrimary)
    {
        double whiteContrast = ContrastRatio(Colors.White, background);
        if (whiteContrast >= 4.5) return Colors.White;

        double textContrast = ContrastRatio(textPrimary, background);
        return textContrast >= whiteContrast ? textPrimary : Colors.White;
    }

    private static double ContrastRatio(Color a, Color b)
    {
        double la = RelativeLuminance(a);
        double lb = RelativeLuminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double RelativeLuminance(Color c)
    {
        static double Channel(byte v)
        {
            double s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    public void ExitApplication()
    {
        _liveWallpaperService.Stop();
        _scheduler?.Stop();
        _scheduler?.Dispose();

        if (_trayIconService != null)
        {
            _trayIconService.Dispose();
            _trayIconService = null;
        }

        if (_mainWindow != null)
        {
            _mainWindow.ForceClose();
            _mainWindow = null;
        }

        if (_settings.ClearCacheOnExit)
        {
            try
            {
                var activeFiles = _scheduler?.CurrentWallpapers.Values.ToList();
                CacheManager.ClearAllCache(activeFiles);
            }
            catch { }
        }

        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        _singleInstanceMutex = null;

        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _liveWallpaperService.Stop();
        _scheduler?.Stop();
        _scheduler?.Dispose();
        _trayIconService?.Dispose();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
