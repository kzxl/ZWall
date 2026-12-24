using ZWall.Services;

namespace ZWall.ViewModels;

public partial class MainViewModel
{
    private bool _isRefreshingLocalization;

    #region Localized Strings for UI Binding

    public string PerMonitorActiveBannerText => LocalizationManager.Get("UI_PerMonitorActiveBanner");
    public string SyncedActiveBannerText => LocalizationManager.Get("UI_SyncedActiveBanner");
    public string ThemeToggleTooltipText => LocalizationManager.Get("UI_ThemeToggleTooltip");
    public string PreviousBtnText => LocalizationManager.Get("UI_PreviousBtn");
    public string CloseBtnText => LocalizationManager.Get("UI_CloseBtn");

    public string AppTitleText => LocalizationManager.Get("UI_Title");
    public string AppSubtitleText => LocalizationManager.Get("UI_Subtitle");
    public string LanguageLabelText => LocalizationManager.Get("UI_LanguageLabel");
    public string ModeSectionText => LocalizationManager.Get("UI_ModeSection");
    public string ModeSyncedText => LocalizationManager.Get("UI_ModeSynced");
    public string ModePerMonitorText => LocalizationManager.Get("UI_ModePerMonitor");
    public string ModeSpanText => LocalizationManager.Get("UI_ModeSpan");
    public string ScaleLabelText => LocalizationManager.Get("UI_ScaleLabel");

    public string SourceSectionText => LocalizationManager.Get("UI_SourceSection");
    public string SourceBingText => LocalizationManager.Get("UI_SourceBing");
    public string SourceRedditText => LocalizationManager.Get("UI_SourceReddit");
    public string SourceWallhavenText => LocalizationManager.Get("UI_SourceWallhaven");
    public string SourceNasaText => LocalizationManager.Get("UI_SourceNasa");
    public string SourceLocalText => LocalizationManager.Get("UI_SourceLocal");
    public string SourcePexelsText => LocalizationManager.Get("UI_SourcePexels");
    public string SourceUnsplashText => LocalizationManager.Get("UI_SourceUnsplash");

    public string RedditSubLabelText => LocalizationManager.Get("UI_RedditSub");
    public string RedditClientIdLabelText => LocalizationManager.Get("UI_RedditClientId");
    public string RedditClientIdHelpText => LocalizationManager.Get("UI_RedditClientIdHelp");
    public string WallhavenQueryLabelText => LocalizationManager.Get("UI_WallhavenQuery");
    public string WallhavenApiKeyLabelText => LocalizationManager.Get("UI_WallhavenApiKey");
    public string LocalFolderPathLabelText => LocalizationManager.Get("UI_LocalFolderPath");
    public string BrowseBtnText => LocalizationManager.Get("UI_BrowseBtn");
    public string PexelsApiKeyLabelText => LocalizationManager.Get("UI_PexelsApiKey");
    public string PexelsQueryLabelText => LocalizationManager.Get("UI_PexelsQuery");
    public string UnsplashQueryLabelText => LocalizationManager.Get("UI_UnsplashQuery");
    public string UnsplashApiKeyLabelText => LocalizationManager.Get("UI_UnsplashApiKey");
    public string TopicModeLabelText => LocalizationManager.Get("UI_TopicModeLabel");
    public string TopicModeRandomText => LocalizationManager.Get("UI_TopicModeRandom");
    public string TopicModeSequentialText => LocalizationManager.Get("UI_TopicModeSequential");
    public string TopicHelpText => LocalizationManager.Get("UI_TopicHelp");
    public string ClearTopicsBtnText => LocalizationManager.Get("UI_ClearTopicsBtn");

    public string IntervalLabelText => LocalizationManager.Get("UI_IntervalLabel");
    public string MinutesUnitText => LocalizationManager.Get("UI_MinutesUnit");
    public string AutoStartText => LocalizationManager.Get("UI_AutoStart");
    public string ShowWallpaperInfoOnDesktopText => LocalizationManager.Get("UI_ShowWallpaperInfoOnDesktop");
    public string ShowWallpaperInfoInAppText => LocalizationManager.Get("UI_ShowWallpaperInfoInApp");
    public string FavoriteBtnText => LocalizationManager.Get("UI_FavoriteBtn");
    public string CacheSectionText => LocalizationManager.Get("UI_CacheSection");
    public string MaxCachedImagesText => LocalizationManager.Get("UI_MaxCachedImages");
    public string ClearCacheOnExitText => LocalizationManager.Get("UI_ClearCacheOnExit");
    public string CurrentCacheUsageText => LocalizationManager.Get("UI_CurrentCacheUsage");
    public string ClearCacheNowBtnText => LocalizationManager.Get("UI_ClearCacheNowBtn");
    public string OpenFavoritesFolderBtnText => LocalizationManager.Get("UI_OpenFavoritesFolderBtn");
    public string ClearBlacklistBtnText => LocalizationManager.Get("UI_ClearBlacklistBtn");
    public string SaveBtnText => LocalizationManager.Get("UI_SaveBtn");

    // Navigation Tabs & Header
    public string NavSourcesText => LocalizationManager.Get("UI_NavSources");
    public string NavDisplaysText => LocalizationManager.Get("UI_NavDisplays");
    public string NavSettingsText => LocalizationManager.Get("UI_NavSettings");
    public string PexelsDefaultBadgeText => LocalizationManager.Get("UI_PexelsDefaultBadge");

    // Hero Preview Bar
    public string PreviewPlaceholderText => LocalizationManager.Get("UI_PreviewPlaceholder");
    public string SavePictureBtnText => LocalizationManager.Get("UI_SavePictureBtn");
    public string ViewFileBtnText => LocalizationManager.Get("UI_ViewFileBtn");
    public string BlacklistBtnText => LocalizationManager.Get("UI_BlacklistBtn");

    // Tab 0: Sources
    public string SelectSourceTitleText => LocalizationManager.Get("UI_SelectSourceTitle");
    public string CardTitlePexelsText => LocalizationManager.Get("UI_CardTitlePexels");
    public string CardTitleBingText => LocalizationManager.Get("UI_CardTitleBing");
    public string CardTitleWallhavenText => LocalizationManager.Get("UI_CardTitleWallhaven");
    public string CardTitleNasaText => LocalizationManager.Get("UI_CardTitleNasa");
    public string CardTitleUnsplashText => LocalizationManager.Get("UI_CardTitleUnsplash");
    public string CardTitleRedditText => LocalizationManager.Get("UI_CardTitleReddit");
    public string CardTitleLocalText => LocalizationManager.Get("UI_CardTitleLocal");
    public string BadgeUltraHdText => LocalizationManager.Get("UI_BadgeUltraHd");
    public string BadgeDailyText => LocalizationManager.Get("UI_BadgeDaily");
    public string BadgeArtText => LocalizationManager.Get("UI_BadgeArt");
    public string BadgeSpaceText => LocalizationManager.Get("UI_BadgeSpace");
    public string BadgeCommunityText => LocalizationManager.Get("UI_BadgeCommunity");
    public string BadgeOfflineText => LocalizationManager.Get("UI_BadgeOffline");

    public string CardPexelsDescText => LocalizationManager.Get("UI_CardPexelsDesc");
    public string CardBingDescText => LocalizationManager.Get("UI_CardBingDesc");
    public string CardWallhavenDescText => LocalizationManager.Get("UI_CardWallhavenDesc");
    public string CardNasaDescText => LocalizationManager.Get("UI_CardNasaDesc");
    public string CardUnsplashDescText => LocalizationManager.Get("UI_CardUnsplashDesc");
    public string CardRedditDescText => LocalizationManager.Get("UI_CardRedditDesc");
    public string CardLocalDescText => LocalizationManager.Get("UI_CardLocalDesc");

    public string ConfigPexelsTitleText => LocalizationManager.Get("UI_ConfigPexelsTitle");
    public string KeyValidText => LocalizationManager.Get("UI_KeyValid");
    public string QuickTopicHintText => LocalizationManager.Get("UI_QuickTopicHint");
    public string PexelsKeyHelpText => LocalizationManager.Get("UI_PexelsKeyHelp");
    public string ConfigWallhavenTitleText => LocalizationManager.Get("UI_ConfigWallhavenTitle");
    public string ConfigRedditTitleText => LocalizationManager.Get("UI_ConfigRedditTitle");
    public string ConfigLocalTitleText => LocalizationManager.Get("UI_ConfigLocalTitle");
    public string ConfigUnsplashTitleText => LocalizationManager.Get("UI_ConfigUnsplashTitle");
    public string BingNoConfigHintText => LocalizationManager.Get("UI_BingNoConfigHint");
    public string NasaNoConfigHintText => LocalizationManager.Get("UI_NasaNoConfigHint");

    // Tab 1: Displays & Scale
    public string ScaleFillText => LocalizationManager.Get("UI_ScaleFill");
    public string ScaleFitText => LocalizationManager.Get("UI_ScaleFit");
    public string ScaleStretchText => LocalizationManager.Get("UI_ScaleStretch");
    public string ScaleCenterText => LocalizationManager.Get("UI_ScaleCenter");
    public string ScaleTileText => LocalizationManager.Get("UI_ScaleTile");
    public string ScaleSpanText => LocalizationManager.Get("UI_ScaleSpan");
    public string DetectedMonitorsTitleText => LocalizationManager.Get("UI_DetectedMonitorsTitle");
    public string ConnectedStatusText => LocalizationManager.Get("UI_ConnectedStatus");

    // Tab 2: Settings & Presets
    public string IntervalSectionTitleText => LocalizationManager.Get("UI_IntervalSectionTitle");
    public string QuickIntervalTitleText => LocalizationManager.Get("UI_QuickIntervalTitle");
    public string Preset15MinText => LocalizationManager.Get("UI_Preset15Min");
    public string Preset30MinText => LocalizationManager.Get("UI_Preset30Min");
    public string Preset1HourText => LocalizationManager.Get("UI_Preset1Hour");
    public string Preset2HourText => LocalizationManager.Get("UI_Preset2Hour");
    public string Preset4HourText => LocalizationManager.Get("UI_Preset4Hour");
    public string Preset24HourText => LocalizationManager.Get("UI_Preset24Hour");
    public string MetadataSectionTitleText => LocalizationManager.Get("UI_MetadataSectionTitle");
    public string SpotlightHelpText => LocalizationManager.Get("UI_SpotlightHelpText");
    public string AppMetaHelpText => LocalizationManager.Get("UI_AppMetaHelpText");
    public string CacheHelpText => LocalizationManager.Get("UI_CacheHelpText");
    public string BlacklistSectionTitleText => LocalizationManager.Get("UI_BlacklistSectionTitle");
    public string BlacklistHelpText => LocalizationManager.Get("UI_BlacklistHelpText");

    // Bottom Sticky Bar
    public string TrayActiveHintText => LocalizationManager.Get("UI_TrayActiveHint");
    public string TrayActionHintText => LocalizationManager.Get("UI_TrayActionHint");

    // Sample preview & countdown
    public string TestSampleBtnText => LocalizationManager.Get("UI_TestSampleBtn");
    public string FrequencySliderLabelText => LocalizationManager.Get("UI_FrequencySliderLabel");
    public string NextCountdownText => LocalizationManager.Get("UI_NextCountdown");

    // Navigation, preview, empty states & live video
    public string NavLiveVideoText => LocalizationManager.Get("UI_NavLiveVideo");
    public string QuickSampleTitleText => LocalizationManager.Get("UI_QuickSampleTitle");
    public string QuickSampleDescText => LocalizationManager.Get("UI_QuickSampleDesc");
    public string LoadingPreviewText => LocalizationManager.Get("UI_LoadingPreview");
    public string RetryBtnText => LocalizationManager.Get("UI_RetryBtn");
    public string EmptyMonitorsTitleText => LocalizationManager.Get("UI_EmptyMonitorsTitle");
    public string EmptyMonitorsDescText => LocalizationManager.Get("UI_EmptyMonitorsDesc");
    public string RefreshDisplaysBtnText => LocalizationManager.Get("UI_RefreshDisplaysBtn");
    public string LiveVideoTitleText => LocalizationManager.Get("UI_LiveVideoTitle");
    public string LiveVideoDescText => LocalizationManager.Get("UI_LiveVideoDesc");
    public string LiveVideoFileLabelText => LocalizationManager.Get("UI_LiveVideoFileLabel");
    public string LiveBrowseVideoBtnText => LocalizationManager.Get("UI_LiveBrowseVideoBtn");
    public string LivePerfTitleText => LocalizationManager.Get("UI_LivePerfTitle");
    public string LivePauseFullscreenText => LocalizationManager.Get("UI_LivePauseFullscreen");
    public string LivePauseBatteryText => LocalizationManager.Get("UI_LivePauseBattery");
    public string LiveVolumeLabelText => LocalizationManager.Get("UI_LiveVolumeLabel");

    #endregion

    /// <summary>
    /// Re-raises every binding after a language switch. The guard prevents re-entrancy when a
    /// TwoWay binding (e.g. the Language ComboBox) writes back while the refresh is in flight.
    /// </summary>
    public void RefreshLocalizationProperties()
    {
        if (_isRefreshingLocalization) return;
        _isRefreshingLocalization = true;
        try
        {
            OnPropertyChanged(string.Empty);
            UpdateCountdownText();

            foreach (var mon in Monitors)
            {
                mon.RefreshLocalization();
            }

            if (!IsChangingWallpaper)
            {
                ChangeNowButtonText = LocalizationManager.Get("UI_ChangeNowBtn");
            }

            UpdateProviderDescription();
        }
        finally
        {
            _isRefreshingLocalization = false;
        }
    }

    private void UpdateProviderDescription()
    {
        ProviderDescription = SourceType.ToLowerInvariant() switch
        {
            "reddit" => LocalizationManager.Get("UI_RedditDesc"),
            "wallhaven" => LocalizationManager.Get("UI_WallhavenDesc"),
            "nasa" or "apod" => LocalizationManager.Get("UI_NasaDesc"),
            "local" => LocalizationManager.Get("UI_LocalDesc"),
            "pexels" => LocalizationManager.Get("UI_PexelsDesc"),
            "unsplash" => LocalizationManager.Get("UI_UnsplashDesc"),
            _ => LocalizationManager.Get("UI_BingDesc")
        };
    }
}
