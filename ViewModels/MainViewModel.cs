using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using ZWall.Common;
using ZWall.Models;
using ZWall.Providers;
using ZWall.Services;
using Application = System.Windows.Application;

namespace ZWall.ViewModels;

/// <summary>
/// Main window state. Split into partial files:
/// <list type="bullet">
/// <item><c>MainViewModel.cs</c> — fields, lifecycle, callbacks, observable state.</item>
/// <item><c>MainViewModel.Localization.cs</c> — localized display strings and language refresh.</item>
/// <item><c>MainViewModel.Actions.cs</c> — command handlers and settings persistence.</item>
/// </list>
/// </summary>
public partial class MainViewModel : ViewModelBase, IDisposable
{
    private readonly AppSettings _settings;
    private readonly Scheduler _scheduler;
    private readonly Action _requestCloseOrHide;
    private readonly LiveWallpaperService _liveWallpaper;
    private bool _disposed;

    // 0 = Sources, 1 = Displays, 2 = Settings, 3 = Live Video
    private int _selectedTabIndex = 0;

    // Settings state
    private WallpaperMode _mode;
    private WallpaperScale _scale;
    private string _sourceType = "Pexels";
    private string _redditSubreddit = "wallpapers";
    private string _wallhavenQuery = "nature";
    private string _wallhavenApiKey = string.Empty;
    private string _localFolderPath = string.Empty;
    private string _pexelsApiKey = ProviderConfig.DefaultPexelsApiKey;
    private string _pexelsQuery = "nature";
    private string _unsplashQuery = "landscape";
    private string _unsplashApiKey = string.Empty;
    private int _intervalMinutes = 15;
    private bool _autoStart = true;
    private string _language = "bilingual";
    private int _blacklistCount;

    // Live preview & status
    private string? _currentWallpaperPath;
    private bool _isChangingWallpaper;
    private string _providerDescription = string.Empty;
    private string _changeNowButtonText = LocalizationManager.Get("UI_ChangeNowBtn");

    // In-window toast / InfoBar
    private string _statusMessage = string.Empty;
    private string _statusSeverity = "Info"; // "Success", "Info", "Warning", "Error"
    private bool _isStatusVisible;
    private readonly System.Windows.Threading.DispatcherTimer _toastTimer;
    private Func<Task>? _lastFailedAction;

    // Playback state
    private bool _isPaused;
    private bool _canGoBack;

    // Countdown timer
    private readonly System.Windows.Threading.DispatcherTimer _countdownTimer;
    private string _nextSwitchCountdownText = string.Empty;
    public string NextSwitchCountdownText
    {
        get => _nextSwitchCountdownText;
        set => SetProperty(ref _nextSwitchCountdownText, value);
    }

    public ObservableCollection<MonitorItemViewModel> Monitors { get; } = [];
    public ObservableCollection<int> CacheLimitOptions { get; } = [5, 10, 20, 50];

    // Commands
    public ICommand SelectTabCommand { get; }
    public ICommand BrowseFolderCommand { get; }
    public ICommand ClearBlacklistCommand { get; }
    public ICommand ChangeNowCommand { get; }
    public ICommand TestSampleCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand SelectPexelsTagCommand { get; }
    public ICommand SelectRedditTagCommand { get; }
    public ICommand SelectWallhavenTagCommand { get; }
    public ICommand ClearCurrentTopicsCommand { get; }
    public ICommand SelectIntervalPresetCommand { get; }
    public ICommand SaveCurrentPictureAsCommand { get; }
    public ICommand OpenCurrentInExplorerCommand { get; }
    public ICommand AddToFavoritesCommand { get; }
    public ICommand ClearCacheNowCommand { get; }
    public ICommand OpenFavoritesFolderCommand { get; }
    public ICommand BlacklistCurrentWallpaperCommand { get; }
    public ICommand DismissStatusCommand { get; }
    public ICommand BrowseLiveVideoCommand { get; }
    public ICommand ToggleLiveWallpaperCommand { get; }
    public ICommand ToggleThemeCommand { get; }
    public ICommand PreviousWallpaperCommand { get; }
    public ICommand TogglePauseCommand { get; }
    public ICommand RetryLastActionCommand { get; }
    public ICommand RefreshMonitorsCommand { get; }

    public MainViewModel(AppSettings settings, Scheduler scheduler, Action requestCloseOrHide, LiveWallpaperService? liveWallpaperService = null)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        _requestCloseOrHide = requestCloseOrHide ?? throw new ArgumentNullException(nameof(requestCloseOrHide));
        _liveWallpaper = liveWallpaperService ?? new LiveWallpaperService();
        _isLiveWallpaperRunning = _liveWallpaper.IsActive;
        _liveVideoPath = _liveWallpaper.CurrentVideoPath ?? string.Empty;
        _isPaused = _scheduler.IsPaused;
        _canGoBack = _scheduler.History.CanGoBack;

        SelectTabCommand = new RelayCommand(p =>
        {
            if (p != null && int.TryParse(p.ToString(), out int tab))
            {
                SelectedTabIndex = tab;
            }
        });

        BrowseFolderCommand = new RelayCommand(BrowseFolder);
        ClearBlacklistCommand = new RelayCommand(ClearBlacklist);
        ChangeNowCommand = new AsyncRelayCommand(ChangeWallpaperNowAsync, () => !IsChangingWallpaper);
        SaveCommand = new RelayCommand(SaveSettings);

        SelectPexelsTagCommand = new RelayCommand(p =>
        {
            if (p is string tag && !string.IsNullOrWhiteSpace(tag))
            {
                PexelsQuery = TopicResolver.ToggleTopic(PexelsQuery, tag);
                ShowTopicToast("Pexels", PexelsQuery);
            }
        });

        SelectRedditTagCommand = new RelayCommand(p =>
        {
            if (p is string sub && !string.IsNullOrWhiteSpace(sub))
            {
                RedditSubreddit = TopicResolver.ToggleTopic(RedditSubreddit, sub);
                ShowTopicToast("Subreddit", RedditSubreddit);
            }
        });

        SelectWallhavenTagCommand = new RelayCommand(p =>
        {
            if (p is string q && !string.IsNullOrWhiteSpace(q))
            {
                WallhavenQuery = TopicResolver.ToggleTopic(WallhavenQuery, q);
                ShowTopicToast("Wallhaven", WallhavenQuery);
            }
        });

        ClearCurrentTopicsCommand = new RelayCommand(() =>
        {
            if (IsSourcePexels) PexelsQuery = string.Empty;
            else if (IsSourceWallhaven) WallhavenQuery = string.Empty;
            else if (IsSourceReddit) RedditSubreddit = string.Empty;
            else if (IsSourceUnsplash) UnsplashQuery = string.Empty;
            ShowToast(LocalizationManager.Get("Msg_TopicCleared"), "Info");
        });

        SelectIntervalPresetCommand = new RelayCommand(p =>
        {
            if (p != null && int.TryParse(p.ToString(), out int mins))
            {
                IntervalMinutes = mins;
                ShowToast(string.Format(LocalizationManager.Get("Msg_IntervalUpdated"), mins), "Info");
            }
        });

        SaveCurrentPictureAsCommand = new RelayCommand(SaveCurrentPictureAs);
        OpenCurrentInExplorerCommand = new RelayCommand(OpenCurrentInExplorer);
        AddToFavoritesCommand = new RelayCommand(AddToFavorites);
        ClearCacheNowCommand = new RelayCommand(ClearCacheNow);
        OpenFavoritesFolderCommand = new RelayCommand(OpenFavoritesFolder);
        BlacklistCurrentWallpaperCommand = new AsyncRelayCommand(BlacklistCurrentAsync);
        DismissStatusCommand = new RelayCommand(DismissStatus);
        TestSampleCommand = new AsyncRelayCommand(TestSampleAsync, () => !IsChangingWallpaper);
        BrowseLiveVideoCommand = new RelayCommand(BrowseLiveVideo);
        ToggleLiveWallpaperCommand = new RelayCommand(ToggleLiveWallpaper);
        ToggleThemeCommand = new RelayCommand(ToggleTheme);
        PreviousWallpaperCommand = new AsyncRelayCommand(PreviousWallpaperAsync);
        TogglePauseCommand = new RelayCommand(() => _scheduler.TogglePause());
        RetryLastActionCommand = new AsyncRelayCommand(RetryLastActionAsync, () => !IsChangingWallpaper);
        RefreshMonitorsCommand = new RelayCommand(LoadMonitors);

        // Auto-dismisses Success/Info toasts only.
        _toastTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(4)
        };
        _toastTimer.Tick += OnToastTimerTick;

        _countdownTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _countdownTimer.Tick += OnCountdownTimerTick;
        _countdownTimer.Start();
        UpdateCountdownText();

        _scheduler.OnWallpaperChanged += OnWallpaperChangedCallback;
        _scheduler.OnPauseStateChanged += OnPauseStateChangedCallback;
        _liveWallpaper.StateChanged += OnLiveWallpaperStateChanged;

        LoadFromSettings();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _scheduler.OnWallpaperChanged -= OnWallpaperChangedCallback;
        _scheduler.OnPauseStateChanged -= OnPauseStateChangedCallback;
        _liveWallpaper.StateChanged -= OnLiveWallpaperStateChanged;

        _countdownTimer.Stop();
        _countdownTimer.Tick -= OnCountdownTimerTick;
        _toastTimer.Stop();
        _toastTimer.Tick -= OnToastTimerTick;

        GC.SuppressFinalize(this);
    }

    private void ShowTopicToast(string sourceLabel, string topics)
    {
        ShowToast(string.Format(LocalizationManager.Get("Msg_TopicUpdated"), sourceLabel, topics), "Info");
    }

    private void OnCountdownTimerTick(object? sender, EventArgs e) => UpdateCountdownText();

    private void UpdateCountdownText()
    {
        if (IsPaused)
        {
            NextSwitchCountdownText = LocalizationManager.Get("UI_PausedStatus");
            return;
        }

        var remaining = _scheduler.GetRemainingTime();
        if (remaining <= TimeSpan.Zero)
        {
            NextSwitchCountdownText = LocalizationManager.Get("UI_SwitchingSoon");
        }
        else if (remaining.TotalHours >= 1)
        {
            NextSwitchCountdownText = $"{LocalizationManager.Get("UI_NextCountdown")} {(int)remaining.TotalHours}h {remaining.Minutes:D2}m {remaining.Seconds:D2}s";
        }
        else
        {
            NextSwitchCountdownText = $"{LocalizationManager.Get("UI_NextCountdown")} {remaining.Minutes}m {remaining.Seconds:D2}s";
        }
    }

    private void OnPauseStateChangedCallback(bool isPaused)
    {
        Application.Current?.Dispatcher?.BeginInvoke(new Action(() =>
        {
            if (_disposed) return;
            IsPaused = isPaused;
        }));
    }

    private void OnLiveWallpaperStateChanged(bool _)
    {
        Application.Current?.Dispatcher?.BeginInvoke(new Action(() =>
        {
            if (_disposed) return;
            IsLiveWallpaperRunning = _liveWallpaper.IsActive;
        }));
    }

    private void OnWallpaperChangedCallback()
    {
        Application.Current?.Dispatcher?.BeginInvoke(new Action(() =>
        {
            if (_disposed) return;
            CurrentWallpaperPath = _scheduler.GetCurrentActiveWallpaperPath();
            CanGoBack = _scheduler.History.CanGoBack;
            BlacklistCount = BlacklistManager.Instance.Count;
            RefreshCacheStats();

            foreach (var mon in Monitors)
            {
                if (_scheduler.CurrentWallpapers.TryGetValue(mon.MonitorId, out var p) && !string.IsNullOrEmpty(p))
                {
                    mon.CurrentWallpaperPath = p;
                }
                else if (Mode != WallpaperMode.PerMonitor && !string.IsNullOrEmpty(CurrentWallpaperPath))
                {
                    mon.CurrentWallpaperPath = CurrentWallpaperPath;
                }
            }
        }));
    }

    #region Navigation Tab Properties

    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set
        {
            if (SetProperty(ref _selectedTabIndex, value))
            {
                OnPropertyChanged(nameof(IsTabSources));
                OnPropertyChanged(nameof(IsTabDisplays));
                OnPropertyChanged(nameof(IsTabSettings));
                OnPropertyChanged(nameof(IsTabLiveVideo));
            }
        }
    }

    public bool IsTabSources => SelectedTabIndex == 0;
    public bool IsTabDisplays => SelectedTabIndex == 1;
    public bool IsTabSettings => SelectedTabIndex == 2;
    public bool IsTabLiveVideo => SelectedTabIndex == 3;

    #endregion

    #region Live Video Wallpaper Properties

    private string _liveVideoPath = string.Empty;
    public string LiveVideoPath
    {
        get => _liveVideoPath;
        set => SetProperty(ref _liveVideoPath, value);
    }

    private bool _isLiveWallpaperRunning;
    public bool IsLiveWallpaperRunning
    {
        get => _isLiveWallpaperRunning;
        set
        {
            if (SetProperty(ref _isLiveWallpaperRunning, value))
            {
                OnPropertyChanged(nameof(LiveWallpaperActionBtnText));
                OnPropertyChanged(nameof(LiveWallpaperStatusText));
            }
        }
    }

    public bool LivePauseOnFullscreen
    {
        get => _liveWallpaper.PauseOnFullscreen;
        set { _liveWallpaper.PauseOnFullscreen = value; OnPropertyChanged(); }
    }

    public bool LivePauseOnBattery
    {
        get => _liveWallpaper.PauseOnBattery;
        set { _liveWallpaper.PauseOnBattery = value; OnPropertyChanged(); }
    }

    public double LiveVolume
    {
        get => _liveWallpaper.Volume;
        set
        {
            _liveWallpaper.Volume = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LiveVolumePercentText));
        }
    }

    public string LiveVolumePercentText => $"{(int)Math.Round(LiveVolume * 100)}%";

    public string LiveWallpaperActionBtnText => IsLiveWallpaperRunning ? LocalizationManager.Get("UI_LiveStopBtn") : LocalizationManager.Get("UI_LiveStartBtn");

    public string LiveWallpaperStatusText => IsLiveWallpaperRunning ? LocalizationManager.Get("UI_LiveStatusRunning") : LocalizationManager.Get("UI_LiveStatusStopped");

    #endregion

    #region Live Wallpaper Preview Properties

    public string? CurrentWallpaperPath
    {
        get => _currentWallpaperPath;
        set
        {
            if (SetProperty(ref _currentWallpaperPath, value))
            {
                OnPropertyChanged(nameof(HasCurrentWallpaper));
                OnPropertyChanged(nameof(CurrentWallpaperFileName));
                OnPropertyChanged(nameof(CurrentWallpaperTitle));
                OnPropertyChanged(nameof(CurrentWallpaperAuthor));
                OnPropertyChanged(nameof(HasWallpaperAuthor));
                OnPropertyChanged(nameof(CurrentWallpaperAuthorDisplay));
                OnPropertyChanged(nameof(CurrentWallpaperDetails));
            }
        }
    }

    public bool HasCurrentWallpaper => !string.IsNullOrEmpty(CurrentWallpaperPath) && File.Exists(CurrentWallpaperPath);

    public string CurrentWallpaperFileName
    {
        get
        {
            if (string.IsNullOrEmpty(CurrentWallpaperPath)) return LocalizationManager.Get("UI_NoWallpaperTitle");
            return Path.GetFileName(CurrentWallpaperPath);
        }
    }

    public string CurrentWallpaperTitle
    {
        get
        {
            if (string.IsNullOrEmpty(CurrentWallpaperPath)) return LocalizationManager.Get("UI_NoWallpaperTitle");
            var meta = WallpaperMetadataManager.Instance.GetMetadata(CurrentWallpaperPath);
            if (meta != null && !string.IsNullOrWhiteSpace(meta.Title))
            {
                return meta.Title;
            }
            return Path.GetFileNameWithoutExtension(CurrentWallpaperPath);
        }
    }

    public string CurrentWallpaperAuthor
    {
        get
        {
            if (string.IsNullOrEmpty(CurrentWallpaperPath)) return string.Empty;
            var meta = WallpaperMetadataManager.Instance.GetMetadata(CurrentWallpaperPath);
            if (meta != null && !string.IsNullOrWhiteSpace(meta.Author))
            {
                return meta.Author;
            }
            return string.Empty;
        }
    }

    public bool HasWallpaperAuthor => !string.IsNullOrEmpty(CurrentWallpaperAuthor);

    public string CurrentWallpaperAuthorDisplay => HasWallpaperAuthor ? CurrentWallpaperAuthor : string.Empty;

    public string CurrentWallpaperDetails
    {
        get
        {
            if (string.IsNullOrEmpty(CurrentWallpaperPath) || !File.Exists(CurrentWallpaperPath))
            {
                return LocalizationManager.Get("UI_WaitingAutoSwitch");
            }
            try
            {
                var fi = new FileInfo(CurrentWallpaperPath);
                double sizeKb = fi.Length / 1024.0;
                var meta = WallpaperMetadataManager.Instance.GetMetadata(CurrentWallpaperPath);
                string provider = !string.IsNullOrEmpty(meta?.Provider) ? meta.Provider : SourceType;
                return string.Format(LocalizationManager.Get("UI_DetailsFormat"), provider, sizeKb, fi.LastWriteTime);
            }
            catch
            {
                return string.Format(LocalizationManager.Get("UI_DetailsSourceOnly"), SourceType);
            }
        }
    }

    #endregion

    #region Status Toast / InfoBar Properties

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string StatusSeverity
    {
        get => _statusSeverity;
        set => SetProperty(ref _statusSeverity, value);
    }

    public bool IsStatusVisible
    {
        get => _isStatusVisible;
        set => SetProperty(ref _isStatusVisible, value);
    }

    public bool HasRetryAction => _lastFailedAction != null;

    public void ShowToast(string message, string severity = "Success", Func<Task>? retryAction = null)
    {
        _toastTimer.Stop();

        StatusMessage = message;
        StatusSeverity = severity;
        IsStatusVisible = true;
        _lastFailedAction = retryAction;
        OnPropertyChanged(nameof(HasRetryAction));

        if (string.Equals(severity, "Success", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(severity, "Info", StringComparison.OrdinalIgnoreCase))
        {
            _toastTimer.Start();
        }
    }

    private void OnToastTimerTick(object? sender, EventArgs e)
    {
        _toastTimer.Stop();
        IsStatusVisible = false;
        _lastFailedAction = null;
        OnPropertyChanged(nameof(HasRetryAction));
    }

    private void DismissStatus()
    {
        _toastTimer.Stop();
        IsStatusVisible = false;
        _lastFailedAction = null;
        OnPropertyChanged(nameof(HasRetryAction));
    }

    private async Task RetryLastActionAsync()
    {
        var action = _lastFailedAction;
        if (action == null) return;

        _lastFailedAction = null;
        OnPropertyChanged(nameof(HasRetryAction));
        await action();
    }

    #endregion

    #region Theme & Playback Controls

    public bool IsDarkTheme => ZeroUI.Wpf.Theme.ZeroThemeEngine.IsDark;
    public string Theme => IsDarkTheme ? "obsidian_dark" : "clean_light";
    public string ThemeToggleText => IsDarkTheme ? LocalizationManager.Get("UI_ThemeLight") : LocalizationManager.Get("UI_ThemeDark");

    private void ToggleTheme()
    {
        ZeroUI.Wpf.Theme.ZeroThemeEngine.ToggleTheme();
        _settings.Theme = Theme;
        _settings.Save();
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(Theme));
        OnPropertyChanged(nameof(ThemeToggleText));
    }

    public bool IsPaused
    {
        get => _isPaused;
        private set
        {
            if (SetProperty(ref _isPaused, value))
            {
                OnPropertyChanged(nameof(PauseResumeBtnText));
                UpdateCountdownText();
            }
        }
    }

    public bool CanGoBack
    {
        get => _canGoBack;
        private set => SetProperty(ref _canGoBack, value);
    }

    public string PauseResumeBtnText => IsPaused ? LocalizationManager.Get("UI_ResumeBtn") : LocalizationManager.Get("UI_PauseBtn");

    #endregion

    #region Observable Settings Properties

    public WallpaperMode Mode
    {
        get => _mode;
        set
        {
            if (SetProperty(ref _mode, value))
            {
                OnPropertyChanged(nameof(IsModeSynced));
                OnPropertyChanged(nameof(IsModePerMonitor));
                OnPropertyChanged(nameof(IsModeSpan));
                OnPropertyChanged(nameof(IsPerMonitorVisible));
            }
        }
    }

    public bool IsModeSynced
    {
        get => Mode == WallpaperMode.Synced;
        set { if (value) Mode = WallpaperMode.Synced; }
    }

    public bool IsModePerMonitor
    {
        get => Mode == WallpaperMode.PerMonitor;
        set { if (value) Mode = WallpaperMode.PerMonitor; }
    }

    public bool IsModeSpan
    {
        get => Mode == WallpaperMode.Span;
        set { if (value) Mode = WallpaperMode.Span; }
    }

    public bool IsPerMonitorVisible => Mode == WallpaperMode.PerMonitor;

    public WallpaperScale Scale
    {
        get => _scale;
        set
        {
            if (SetProperty(ref _scale, value))
            {
                _settings.Scale = value;
                WallpaperManager.SetPosition(value, refreshImmediately: true);
                ShowToast($"{LocalizationManager.Get("UI_ScaleLabel")} {GetScaleDisplayName(value)}", "Info");
            }
        }
    }

    private static string GetScaleDisplayName(WallpaperScale scale)
    {
        return scale switch
        {
            WallpaperScale.Fill => LocalizationManager.Get("UI_ScaleFill"),
            WallpaperScale.Fit => LocalizationManager.Get("UI_ScaleFit"),
            WallpaperScale.Stretch => LocalizationManager.Get("UI_ScaleStretch"),
            WallpaperScale.Center => LocalizationManager.Get("UI_ScaleCenter"),
            WallpaperScale.Tile => LocalizationManager.Get("UI_ScaleTile"),
            WallpaperScale.Span => LocalizationManager.Get("UI_ScaleSpan"),
            _ => scale.ToString()
        };
    }

    public string SourceType
    {
        get => _sourceType;
        set
        {
            if (SetProperty(ref _sourceType, value))
            {
                OnPropertyChanged(nameof(IsSourceBing));
                OnPropertyChanged(nameof(IsSourceReddit));
                OnPropertyChanged(nameof(IsSourceWallhaven));
                OnPropertyChanged(nameof(IsSourceNasa));
                OnPropertyChanged(nameof(IsSourceLocal));
                OnPropertyChanged(nameof(IsSourcePexels));
                OnPropertyChanged(nameof(IsSourceUnsplash));

                OnPropertyChanged(nameof(IsRedditPanelVisible));
                OnPropertyChanged(nameof(IsWallhavenPanelVisible));
                OnPropertyChanged(nameof(IsLocalPanelVisible));
                OnPropertyChanged(nameof(IsPexelsPanelVisible));
                OnPropertyChanged(nameof(IsUnsplashPanelVisible));
                OnPropertyChanged(nameof(IsTopicSupportedSource));

                UpdateProviderDescription();
            }
        }
    }

    public bool IsSourceBing
    {
        get => string.Equals(SourceType, "BingDaily", StringComparison.OrdinalIgnoreCase);
        set { if (value) SourceType = "BingDaily"; }
    }

    public bool IsSourceReddit
    {
        get => string.Equals(SourceType, "Reddit", StringComparison.OrdinalIgnoreCase);
        set { if (value) SourceType = "Reddit"; }
    }

    public bool IsSourceWallhaven
    {
        get => string.Equals(SourceType, "Wallhaven", StringComparison.OrdinalIgnoreCase);
        set { if (value) SourceType = "Wallhaven"; }
    }

    public bool IsSourceNasa
    {
        get => string.Equals(SourceType, "Nasa", StringComparison.OrdinalIgnoreCase);
        set { if (value) SourceType = "Nasa"; }
    }

    public bool IsSourceLocal
    {
        get => string.Equals(SourceType, "Local", StringComparison.OrdinalIgnoreCase);
        set { if (value) SourceType = "Local"; }
    }

    public bool IsSourcePexels
    {
        get => string.Equals(SourceType, "Pexels", StringComparison.OrdinalIgnoreCase);
        set { if (value) SourceType = "Pexels"; }
    }

    public bool IsSourceUnsplash
    {
        get => string.Equals(SourceType, "Unsplash", StringComparison.OrdinalIgnoreCase);
        set { if (value) SourceType = "Unsplash"; }
    }

    public bool IsRedditPanelVisible => IsSourceReddit;
    public bool IsWallhavenPanelVisible => IsSourceWallhaven;
    public bool IsLocalPanelVisible => IsSourceLocal;
    public bool IsPexelsPanelVisible => IsSourcePexels;
    public bool IsUnsplashPanelVisible => IsSourceUnsplash;
    public bool IsTopicSupportedSource => IsSourcePexels || IsSourceWallhaven || IsSourceReddit || IsSourceUnsplash;

    public bool HasMonitors => Monitors.Count > 0;

    public string RedditSubreddit
    {
        get => _redditSubreddit;
        set => SetProperty(ref _redditSubreddit, value);
    }

    public string WallhavenQuery
    {
        get => _wallhavenQuery;
        set => SetProperty(ref _wallhavenQuery, value);
    }

    public string WallhavenApiKey
    {
        get => _wallhavenApiKey;
        set => SetProperty(ref _wallhavenApiKey, value);
    }

    public string LocalFolderPath
    {
        get => _localFolderPath;
        set => SetProperty(ref _localFolderPath, value);
    }

    public string PexelsApiKey
    {
        get => _pexelsApiKey;
        set => SetProperty(ref _pexelsApiKey, value);
    }

    public string PexelsQuery
    {
        get => _pexelsQuery;
        set => SetProperty(ref _pexelsQuery, value);
    }

    private TopicSelectionMode _topicMode = TopicSelectionMode.Random;

    public TopicSelectionMode TopicMode
    {
        get => _topicMode;
        set
        {
            if (SetProperty(ref _topicMode, value))
            {
                OnPropertyChanged(nameof(IsTopicModeRandom));
                OnPropertyChanged(nameof(IsTopicModeSequential));
            }
        }
    }

    public bool IsTopicModeRandom
    {
        get => TopicMode == TopicSelectionMode.Random;
        set { if (value) TopicMode = TopicSelectionMode.Random; }
    }

    public bool IsTopicModeSequential
    {
        get => TopicMode == TopicSelectionMode.Sequential;
        set { if (value) TopicMode = TopicSelectionMode.Sequential; }
    }

    public string UnsplashQuery
    {
        get => _unsplashQuery;
        set => SetProperty(ref _unsplashQuery, value);
    }

    public string UnsplashApiKey
    {
        get => _unsplashApiKey;
        set => SetProperty(ref _unsplashApiKey, value);
    }

    public int IntervalMinutes
    {
        get => _intervalMinutes;
        set
        {
            if (SetProperty(ref _intervalMinutes, Math.Max(1, value)))
            {
                _settings.IntervalMinutes = _intervalMinutes;
                _scheduler.UpdateSettings(_settings);
                UpdateCountdownText();
            }
        }
    }

    public bool AutoStart
    {
        get => _autoStart;
        set => SetProperty(ref _autoStart, value);
    }

    private bool _showWallpaperInfoOnDesktop;
    public bool ShowWallpaperInfoOnDesktop
    {
        get => _showWallpaperInfoOnDesktop;
        set => SetProperty(ref _showWallpaperInfoOnDesktop, value);
    }

    private bool _showWallpaperInfoInApp = true;
    public bool ShowWallpaperInfoInApp
    {
        get => _showWallpaperInfoInApp;
        set => SetProperty(ref _showWallpaperInfoInApp, value);
    }

    private int _maxCachedImages = 5;
    public int MaxCachedImages
    {
        get => _maxCachedImages;
        set
        {
            if (SetProperty(ref _maxCachedImages, value))
            {
                BaseHttpImageProvider.MaxCachedCount = value;
            }
        }
    }

    private bool _clearCacheOnExit;
    public bool ClearCacheOnExit
    {
        get => _clearCacheOnExit;
        set => SetProperty(ref _clearCacheOnExit, value);
    }

    // Populated by RefreshCacheStats() during LoadFromSettings().
    private string _cacheUsageText = string.Empty;
    public string CacheUsageText
    {
        get => _cacheUsageText;
        set => SetProperty(ref _cacheUsageText, value);
    }

    public string Language
    {
        get => _language;
        set
        {
            if (SetProperty(ref _language, value))
            {
                App.UpdateAppLanguage(value);
                RefreshLocalizationProperties();
            }
        }
    }

    public int BlacklistCount
    {
        get => _blacklistCount;
        set
        {
            if (SetProperty(ref _blacklistCount, value))
            {
                OnPropertyChanged(nameof(BlacklistCountText));
            }
        }
    }

    public string BlacklistCountText => $"{LocalizationManager.Get("UI_BlacklistInfo")} {BlacklistCount}";

    public string ProviderDescription
    {
        get => _providerDescription;
        set => SetProperty(ref _providerDescription, value);
    }

    public bool IsChangingWallpaper
    {
        get => _isChangingWallpaper;
        set
        {
            if (SetProperty(ref _isChangingWallpaper, value))
            {
                ChangeNowButtonText = value ? LocalizationManager.Get("UI_ChangingBtn") : LocalizationManager.Get("UI_ChangeNowBtn");
            }
        }
    }

    public string ChangeNowButtonText
    {
        get => _changeNowButtonText;
        set => SetProperty(ref _changeNowButtonText, value);
    }

    #endregion
}
