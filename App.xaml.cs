using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using ZWall.Models;
using ZWall.Services;
using ZWall.ViewModels;
using Application = System.Windows.Application;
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
        string activeSkin = ThemeTokenService.NormalizeTheme(_settings.Theme);
        _settings.Theme = activeSkin;

        ZeroUI.Core.Theme.ZeroSkinManager.ResetToDefaults();
        ZeroUI.Wpf.Theme.ZeroThemeEngine.Initialize(this, activeSkin);
        ZeroUI.Wpf.Theme.ZeroWpfStyles.ApplyStyles(this);
        ThemeTokenService.Sync(this);

        ZeroUI.Wpf.Theme.ZeroWpfTheme.ThemeChanged += () =>
        {
            Dispatcher.BeginInvoke(new Action(() => ThemeTokenService.Sync(this)));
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
