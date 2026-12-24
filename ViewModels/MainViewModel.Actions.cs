using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using Microsoft.Win32;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.ViewModels;

public partial class MainViewModel
{
    private void LoadFromSettings()
    {
        Language = string.IsNullOrWhiteSpace(_settings.Language) ? "bilingual" : _settings.Language;
        Mode = _settings.Mode;
        Scale = _settings.Scale;
        IntervalMinutes = Math.Max(1, _settings.IntervalMinutes);
        AutoStart = _settings.AutoStart;
        ShowWallpaperInfoOnDesktop = _settings.ShowWallpaperInfoOnDesktop;
        ShowWallpaperInfoInApp = _settings.ShowWallpaperInfoInApp;
        MaxCachedImages = _settings.MaxCachedImages;
        ClearCacheOnExit = _settings.ClearCacheOnExit;
        RefreshCacheStats();

        var source = _settings.GlobalSource;
        SourceType = string.IsNullOrWhiteSpace(source.Type) ? "Pexels" : source.Type;
        RedditSubreddit = string.IsNullOrWhiteSpace(source.RedditSubreddit) ? "wallpapers" : source.RedditSubreddit;
        WallhavenQuery = string.IsNullOrWhiteSpace(source.WallhavenQuery) ? "nature" : source.WallhavenQuery;
        WallhavenApiKey = source.WallhavenApiKey ?? string.Empty;
        LocalFolderPath = source.LocalFolderPath ?? string.Empty;
        PexelsApiKey = string.IsNullOrWhiteSpace(source.PexelsApiKey) ? ProviderConfig.DefaultPexelsApiKey : source.PexelsApiKey;
        PexelsQuery = string.IsNullOrWhiteSpace(source.PexelsQuery) ? "nature" : source.PexelsQuery;
        TopicMode = source.TopicMode;
        UnsplashQuery = string.IsNullOrWhiteSpace(source.UnsplashQuery) ? "landscape" : source.UnsplashQuery;
        UnsplashApiKey = source.UnsplashApiKey ?? string.Empty;

        LoadMonitors();

        BlacklistCount = BlacklistManager.Instance.Count;
        CurrentWallpaperPath = _scheduler.GetCurrentActiveWallpaperPath();

        RefreshLocalizationProperties();
    }

    private void LoadMonitors()
    {
        Monitors.Clear();
        var currentMonitors = WallpaperManager.GetMonitors();
        foreach (var m in currentMonitors)
        {
            var saved = _settings.Monitors.FirstOrDefault(x =>
                (!string.IsNullOrEmpty(x.MonitorId) && x.MonitorId == m.MonitorId) ||
                (!string.IsNullOrEmpty(x.DeviceName) && x.DeviceName == m.DeviceName));

            var vm = new MonitorItemViewModel(m, saved, _scheduler, _settings, (msg, sev) => ShowToast(msg, sev));
            Monitors.Add(vm);
        }

        OnPropertyChanged(nameof(HasMonitors));
    }

    private void SaveToSettings()
    {
        _settings.Language = Language;
        _settings.Theme = Theme;
        _settings.Mode = Mode;
        _settings.Scale = Scale;
        _settings.IntervalMinutes = Math.Max(1, IntervalMinutes);
        _settings.AutoStart = AutoStart;
        _settings.ShowWallpaperInfoOnDesktop = ShowWallpaperInfoOnDesktop;
        _settings.ShowWallpaperInfoInApp = ShowWallpaperInfoInApp;
        _settings.MaxCachedImages = MaxCachedImages;
        _settings.ClearCacheOnExit = ClearCacheOnExit;

        _settings.GlobalSource.Type = SourceType;
        _settings.GlobalSource.RedditSubreddit = string.IsNullOrWhiteSpace(RedditSubreddit) ? "wallpapers" : RedditSubreddit.Trim();
        _settings.GlobalSource.WallhavenQuery = string.IsNullOrWhiteSpace(WallhavenQuery) ? "nature" : WallhavenQuery.Trim();
        _settings.GlobalSource.WallhavenApiKey = WallhavenApiKey.Trim();
        _settings.GlobalSource.LocalFolderPath = LocalFolderPath.Trim();
        _settings.GlobalSource.PexelsApiKey = string.IsNullOrWhiteSpace(PexelsApiKey) ? ProviderConfig.DefaultPexelsApiKey : PexelsApiKey.Trim();
        _settings.GlobalSource.PexelsQuery = string.IsNullOrWhiteSpace(PexelsQuery) ? "nature" : PexelsQuery.Trim();
        _settings.GlobalSource.TopicMode = TopicMode;
        _settings.GlobalSource.UnsplashQuery = string.IsNullOrWhiteSpace(UnsplashQuery) ? "landscape" : UnsplashQuery.Trim();
        _settings.GlobalSource.UnsplashApiKey = UnsplashApiKey.Trim();

        foreach (var m in Monitors)
        {
            m.SaveToSettingsConfig();
        }
    }

    private void BrowseFolder()
    {
        using var dialog = new FolderBrowserDialog();
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            LocalFolderPath = dialog.SelectedPath;
        }
    }

    private void BrowseLiveVideo()
    {
        using var dialog = new System.Windows.Forms.OpenFileDialog
        {
            Title = LocalizationManager.Get("UI_LiveBrowseVideoBtn"),
            Filter = "Video Files (*.mp4;*.wmv;*.avi;*.mkv)|*.mp4;*.wmv;*.avi;*.mkv|All Files (*.*)|*.*"
        };
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            LiveVideoPath = dialog.FileName;
            ShowToast(string.Format(LocalizationManager.Get("Msg_TopicUpdated"), LocalizationManager.Get("UI_LiveBrowseVideoBtn"), Path.GetFileName(LiveVideoPath)), "Info");
        }
    }

    private void ToggleLiveWallpaper()
    {
        if (IsLiveWallpaperRunning)
        {
            _liveWallpaper.Stop();
            IsLiveWallpaperRunning = false;
            ShowToast(LocalizationManager.Get("Msg_LiveStopped"), "Info");
            return;
        }

        if (string.IsNullOrWhiteSpace(LiveVideoPath) || !File.Exists(LiveVideoPath))
        {
            ShowToast(LocalizationManager.Get("Msg_LiveSelectValidVideo"), "Warning");
            return;
        }

        bool ok = _liveWallpaper.Start(LiveVideoPath);
        IsLiveWallpaperRunning = _liveWallpaper.IsActive;
        if (ok)
        {
            ShowToast(LocalizationManager.Get("Msg_LiveStarted"), "Success");
        }
        else
        {
            ShowToast(LocalizationManager.Get("Msg_LiveAttachFailed"), "Error");
        }
    }

    private void ClearBlacklist()
    {
        var confirmMsg = LocalizationManager.Get("Msg_ClearBlacklistConfirm");
        var result = System.Windows.MessageBox.Show(confirmMsg, "ZWall", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes)
        {
            BlacklistManager.Instance.Clear();
            BlacklistCount = BlacklistManager.Instance.Count;
            ShowToast(LocalizationManager.Get("Msg_ClearBlacklistDone"), "Success");
        }
    }

    private void SaveCurrentPictureAs()
    {
        var currentImg = _scheduler.GetCurrentActiveWallpaperPath();
        if (string.IsNullOrEmpty(currentImg) || !File.Exists(currentImg))
        {
            ShowToast(LocalizationManager.Get("Msg_NoWallpaperToSave"), "Warning");
            return;
        }

        var saveDialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = LocalizationManager.Get("Msg_SaveTitle"),
            Filter = "JPEG Image (*.jpg)|*.jpg|PNG Image (*.png)|*.png|All Files (*.*)|*.*",
            FileName = $"Wallpaper_{DateTime.Now:yyyyMMdd_HHmmss}.jpg",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
        };

        if (saveDialog.ShowDialog() != true) return;

        try
        {
            File.Copy(currentImg, saveDialog.FileName, true);
            ShowToast(LocalizationManager.Get("Msg_ImageSaved"), "Success");
        }
        catch (Exception ex)
        {
            ShowToast(string.Format(LocalizationManager.Get("Msg_SaveFailed"), ex.Message), "Error");
        }
    }

    private void OpenCurrentInExplorer()
    {
        var currentImg = _scheduler.GetCurrentActiveWallpaperPath();
        if (string.IsNullOrEmpty(currentImg) || !File.Exists(currentImg))
        {
            TrayIconService.OpenCacheFolder();
            return;
        }

        try
        {
            Process.Start("explorer.exe", $"/select,\"{currentImg}\"");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[MainViewModel] Could not open Explorer: {ex.Message}");
        }
    }

    private void RefreshCacheStats()
    {
        var stats = CacheManager.GetCacheStats();
        CacheUsageText = stats.FormattedText;
    }

    private void AddToFavorites()
    {
        var currentImg = _scheduler.GetCurrentActiveWallpaperPath();
        if (string.IsNullOrEmpty(currentImg) || !File.Exists(currentImg))
        {
            ShowToast(LocalizationManager.Get("Msg_NoWallpaperToSave"), "Warning");
            return;
        }

        var meta = WallpaperMetadataManager.Instance.GetMetadata(currentImg);
        var savedPath = CacheManager.SaveToFavorites(currentImg, meta, _settings.GetEffectiveFavoritesFolder());
        if (!string.IsNullOrEmpty(savedPath))
        {
            ShowToast($"{LocalizationManager.Get("Msg_FavoriteSaved")}: {Path.GetFileName(savedPath)}", "Success");
        }
        else
        {
            ShowToast(LocalizationManager.Get("Msg_FavoriteFailed"), "Error");
        }
    }

    private void ClearCacheNow()
    {
        var activeFiles = _scheduler.CurrentWallpapers.Values.ToList();
        int deleted = CacheManager.ClearAllCache(activeFiles);
        RefreshCacheStats();
        ShowToast($"{LocalizationManager.Get("Msg_CacheCleared")} ({deleted} files)", "Success");
    }

    private void OpenFavoritesFolder()
    {
        try
        {
            var folder = _settings.GetEffectiveFavoritesFolder();
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo("explorer.exe", folder) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowToast(string.Format(LocalizationManager.Get("Msg_OpenFolderFailed"), ex.Message), "Error");
        }
    }

    private async Task BlacklistCurrentAsync()
    {
        await _scheduler.BlacklistCurrentAsync();
        CurrentWallpaperPath = _scheduler.GetCurrentActiveWallpaperPath();
        BlacklistCount = BlacklistManager.Instance.Count;
        CanGoBack = _scheduler.History.CanGoBack;
        ShowToast(LocalizationManager.Get("Msg_BlacklistApplied"), "Info");
    }

    private ProviderConfig BuildCurrentProviderConfig()
    {
        return new ProviderConfig
        {
            Type = SourceType,
            RedditSubreddit = string.IsNullOrWhiteSpace(RedditSubreddit) ? "wallpapers" : RedditSubreddit.Trim(),
            WallhavenQuery = string.IsNullOrWhiteSpace(WallhavenQuery) ? "nature" : WallhavenQuery.Trim(),
            WallhavenApiKey = WallhavenApiKey.Trim(),
            LocalFolderPath = LocalFolderPath.Trim(),
            PexelsApiKey = string.IsNullOrWhiteSpace(PexelsApiKey) ? ProviderConfig.DefaultPexelsApiKey : PexelsApiKey.Trim(),
            PexelsQuery = string.IsNullOrWhiteSpace(PexelsQuery) ? "nature" : PexelsQuery.Trim(),
            TopicMode = TopicMode,
            UnsplashQuery = string.IsNullOrWhiteSpace(UnsplashQuery) ? "landscape" : UnsplashQuery.Trim(),
            UnsplashApiKey = UnsplashApiKey.Trim()
        };
    }

    private async Task TestSampleAsync()
    {
        if (IsChangingWallpaper) return;

        try
        {
            IsChangingWallpaper = true;
            ShowToast(LocalizationManager.Get("Msg_FetchingSample"), "Info");

            var config = BuildCurrentProviderConfig();
            var samplePath = await _scheduler.FetchSampleImageAsync(config);

            if (!string.IsNullOrEmpty(samplePath) && File.Exists(samplePath))
            {
                CurrentWallpaperPath = samplePath;
                ShowToast(LocalizationManager.Get("UI_TestSampleSuccess"), "Success");
            }
            else
            {
                ShowToast(LocalizationManager.Get("Msg_SampleFailed"), "Warning", retryAction: TestSampleAsync);
            }
        }
        catch (Exception ex)
        {
            ShowToast($"{LocalizationManager.Get("Msg_SampleFailed")} ({ex.Message})", "Error", retryAction: TestSampleAsync);
        }
        finally
        {
            IsChangingWallpaper = false;
        }
    }

    private async Task ChangeWallpaperNowAsync()
    {
        if (IsChangingWallpaper) return;

        try
        {
            IsChangingWallpaper = true;
            SaveToSettings();
            _scheduler.UpdateSettings(_settings);

            bool success = await _scheduler.ChangeWallpaperAsync();
            if (!success)
            {
                ShowToast(LocalizationManager.Get("Msg_ChangeFailed"), "Warning", retryAction: ChangeWallpaperNowAsync);
                return;
            }

            CurrentWallpaperPath = _scheduler.GetCurrentActiveWallpaperPath();
            var meta = WallpaperMetadataManager.Instance.GetMetadata(CurrentWallpaperPath);
            if (ShowWallpaperInfoInApp && meta != null && !string.IsNullOrWhiteSpace(meta.Title))
            {
                string authorPart = !string.IsNullOrWhiteSpace(meta.Author) ? $" • {meta.Author}" : string.Empty;
                string label = LocalizationManager.Get("Msg_ChangeSuccess").TrimEnd('.');
                ShowToast(string.Format(LocalizationManager.Get("Msg_TopicUpdated"), label, meta.DisplayTitle + authorPart), "Success");
            }
            else
            {
                ShowToast(LocalizationManager.Get("Msg_ChangeSuccess"), "Success");
            }
        }
        catch (Exception ex)
        {
            ShowToast($"{LocalizationManager.Get("Msg_ChangeFailed")} ({ex.Message})", "Error", retryAction: ChangeWallpaperNowAsync);
        }
        finally
        {
            IsChangingWallpaper = false;
        }
    }

    private async Task PreviousWallpaperAsync()
    {
        await _scheduler.PreviousWallpaperAsync();
        CurrentWallpaperPath = _scheduler.GetCurrentActiveWallpaperPath();
        CanGoBack = _scheduler.History.CanGoBack;
    }

    private void SaveSettings()
    {
        if (IntervalMinutes <= 0)
        {
            ShowToast(LocalizationManager.Get("Msg_PositiveIntervalRequired"), "Warning");
            return;
        }

        SaveToSettings();
        ManageAutoStart(_settings.AutoStart);

        _settings.Save();
        _scheduler.UpdateSettings(_settings);
        _scheduler.Start();

        ShowToast(LocalizationManager.Get("Msg_SaveSuccess"), "Success");
    }

    private static void ManageAutoStart(bool enable)
    {
        try
        {
            using var rk = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
            if (rk == null) return;

            const string appName = "ZWall";
            var processPath = Environment.ProcessPath;

            if (string.IsNullOrEmpty(processPath)) return;

            if (enable)
            {
                rk.SetValue(appName, $"\"{processPath}\" --hidden");
            }
            else
            {
                rk.DeleteValue(appName, false);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AutoStart] Error configuring registry: {ex.Message}");
        }
    }
}
