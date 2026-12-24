using ZWall.Common;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.ViewModels;

public partial class MainViewModel
{
    private string _sourceType = ProviderConfig.DefaultSourceType;
    private string _redditSubreddit = "wallpapers";
    private string _redditClientId = string.Empty;
    private string _wallhavenQuery = "nature";
    private string _wallhavenApiKey = string.Empty;
    private string _localFolderPath = string.Empty;
    private string _pexelsApiKey = string.Empty;
    private string _pexelsQuery = "nature";
    private string _unsplashQuery = "landscape";
    private string _unsplashApiKey = string.Empty;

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

    public string RedditSubreddit
    {
        get => _redditSubreddit;
        set => SetProperty(ref _redditSubreddit, value);
    }

    public string RedditClientId
    {
        get => _redditClientId;
        set => SetProperty(ref _redditClientId, value);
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
        set
        {
            if (SetProperty(ref _pexelsApiKey, value))
            {
                OnPropertyChanged(nameof(HasPexelsApiKey));
            }
        }
    }

    public bool HasPexelsApiKey => !string.IsNullOrWhiteSpace(PexelsApiKey);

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

    private RelayCommand CreateTopicCommand(string sourceLabel, Func<string> getTopics, Action<string> setTopics) => new(p =>
    {
        if (p is not string topic || string.IsNullOrWhiteSpace(topic)) return;

        var topics = TopicResolver.ToggleTopic(getTopics(), topic);
        setTopics(topics);
        ShowToast(string.Format(LocalizationManager.Get("Msg_TopicUpdated"), sourceLabel, topics), "Info");
    });
}
