using System.IO;
using ZWall.Services;

namespace ZWall.ViewModels;

public partial class MainViewModel
{
    private string? _currentWallpaperPath;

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
}
