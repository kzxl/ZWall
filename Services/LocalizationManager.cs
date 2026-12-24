using System.Text.RegularExpressions;

namespace ZWall.Services;

public enum AppLanguage
{
    Bilingual = 0, // Song ngữ chuẩn: "Tiếng Việt (English)"
    Vietnamese = 1,
    English = 2
}

public static class LocalizationManager
{
    public static AppLanguage CurrentLanguage { get; set; } = AppLanguage.Vietnamese;

    private static readonly Dictionary<string, (string en, string vi)> Strings = new()
    {
        // Tray Context Menu Items
        { "Menu_Next", ("Next Background", "Ảnh tiếp theo") },
        { "Menu_Previous", ("Previous Background", "Ảnh trước đó") },
        { "Menu_Pause", ("Pause Changer", "Tạm dừng đổi ảnh") },
        { "Menu_Resume", ("Resume Changer", "Tiếp tục đổi ảnh") },
        { "Menu_SaveAs", ("Save Picture...", "Lưu ảnh về máy...") },
        { "Menu_ViewCurrent", ("View Current Picture", "Xem file ảnh gốc") },
        { "Menu_NeverShowAgain", ("Block Wallpaper", "Chặn ảnh này") },
        { "Menu_OpenCache", ("Open Cache Folder", "Mở thư mục Cache") },
        { "Menu_MultiMonitor", ("Multi-Monitor", "Đa màn hình") },
        { "Menu_MonitorNext", ("Next on", "Đổi ảnh") },
        { "Menu_SyncAll", ("Sync All Monitors", "Đồng bộ màn hình") },
        { "Menu_ClearBackground", ("Clear Background", "Xóa hình nền") },
        { "Menu_Settings", ("Settings...", "Cài đặt...") },
        { "Menu_Exit", ("Exit", "Thoát") },
        { "Tray_TooltipActive", ("ZWall — Active", "ZWall — Đang chạy") },
        { "Tray_TooltipPaused", ("ZWall — Paused", "ZWall — Đang tạm dừng") },
        { "Msg_NoActiveWallpaper", ("No active wallpaper to save.", "Không có hình nền nào đang hoạt động để lưu.") },
        { "Msg_SaveWallpaperSuccess", ("Wallpaper saved successfully.", "Đã lưu hình nền thành công.") },
        { "Msg_SaveError", ("Could not save image: {0}", "Không thể lưu hình ảnh: {0}") },
        { "Msg_SaveTitle", ("Save Wallpaper", "Lưu Hình Nền") },

        // MainWindow Navigation & Header
        { "UI_Title", ("ZWall", "ZWall") },
        { "UI_Subtitle", ("Dynamic multi-monitor wallpaper studio", "Bộ đổi hình nền tự động & đa màn hình") },
        { "UI_NavSources", ("Sources", "Nguồn ảnh") },
        { "UI_NavDisplays", ("Displays", "Màn hình") },
        { "UI_NavSettings", ("Settings", "Cài đặt") },
        { "UI_NavLiveVideo", ("Live Video", "Video động") },
        { "UI_PexelsDefaultBadge", ("● Pexels API", "● Pexels API") },
        { "UI_LanguageLabel", ("Language:", "Ngôn ngữ:") },
        { "UI_ThemeDark", ("Dark", "Tối") },
        { "UI_ThemeLight", ("Light", "Sáng") },
        { "UI_ThemeToggleTooltip", ("Switch Dark / Light theme", "Chuyển giao diện Tối / Sáng") },

        // Live Preview Hero Bar
        { "UI_PreviewPlaceholder", ("Preview", "Xem trước") },
        { "UI_FavoriteBtn", ("Favorite", "Yêu thích") },
        { "UI_SavePictureBtn", ("Save", "Lưu ảnh") },
        { "UI_ViewFileBtn", ("View File", "Xem file") },
        { "UI_BlacklistBtn", ("Blacklist", "Chặn ảnh") },
        { "UI_PreviousBtn", ("Previous", "Ảnh trước") },
        { "UI_PauseBtn", ("Pause", "Tạm dừng") },
        { "UI_ResumeBtn", ("Resume", "Tiếp tục") },

        // Tab 0: Sources - Section & Card Headers
        { "UI_SelectSourceTitle", ("Select Wallpaper Source", "Chọn nguồn hình nền") },
        { "UI_SourceSection", ("Wallpaper Source", "Nguồn hình nền") },
        { "UI_SourceBing", ("Bing Daily 4K", "Bing Daily 4K") },
        { "UI_SourceReddit", ("Reddit Wallpapers", "Reddit Wallpapers") },
        { "UI_SourceWallhaven", ("Wallhaven 4K/8K", "Wallhaven 4K/8K") },
        { "UI_SourceNasa", ("NASA APOD Space", "NASA APOD Vũ Trụ") },
        { "UI_SourceLocal", ("Local Folder", "Thư mục máy") },
        { "UI_SourcePexels", ("Pexels API", "Pexels API") },
        { "UI_SourceUnsplash", ("Unsplash Photos", "Unsplash Photos") },

        // Source Card Title Headers
        { "UI_CardTitlePexels", ("Pexels API", "Pexels API") },
        { "UI_CardTitleBing", ("Bing Daily 4K", "Bing Daily 4K") },
        { "UI_CardTitleWallhaven", ("Wallhaven", "Wallhaven") },
        { "UI_CardTitleNasa", ("NASA APOD", "NASA APOD") },
        { "UI_CardTitleUnsplash", ("Unsplash Photos", "Unsplash Photos") },
        { "UI_CardTitleReddit", ("Reddit Wallpapers", "Reddit Wallpapers") },
        { "UI_CardTitleLocal", ("Local Folder", "Thư Mục Máy") },

        // Badges on cards
        { "UI_BadgeUltraHd", ("Ultra HD 4K", "Ultra HD 4K") },
        { "UI_BadgeDaily", ("Daily", "Mỗi ngày") },
        { "UI_BadgeArt", ("Art 4K/8K", "Nghệ thuật 4K/8K") },
        { "UI_BadgeSpace", ("Universe", "Vũ Trụ") },
        { "UI_BadgeCommunity", ("Community", "Cộng Đồng") },
        { "UI_BadgeOffline", ("Offline", "Ngoại tuyến") },

        // Card Descriptions
        { "UI_CardPexelsDesc", ("High quality photography by keywords (free API key required).", "Ảnh chất lượng cao theo từ khóa (cần API key miễn phí).") },
        { "UI_CardBingDesc", ("Official Microsoft Bing Ultra HD wallpaper refreshed daily.", "Hình nền Ultra HD chính thức mỗi ngày của Microsoft Bing.") },
        { "UI_CardWallhavenDesc", ("Anime, cyberpunk, and artistic wallpapers in 4K/8K.", "Kho hình nền nghệ thuật, anime và cyberpunk chất lượng đỉnh cao.") },
        { "UI_CardNasaDesc", ("Deep space imagery from James Webb & Hubble telescopes.", "Ảnh thiên văn kỳ vĩ từ kính viễn vọng không gian James Webb & Hubble.") },
        { "UI_CardUnsplashDesc", ("Artistic landscape and nature photography from creators.", "Nhiếp ảnh phong cảnh & tự nhiên từ các nhiếp ảnh gia hàng đầu.") },
        { "UI_CardRedditDesc", ("High-resolution wallpapers from Reddit communities.", "Ảnh phân giải cao từ các cộng đồng r/wallpapers, EarthPorn.") },
        { "UI_CardLocalDesc", ("Scan and randomize pictures from your local folder.", "Đổi ngẫu nhiên ảnh trong thư mục ảnh trên máy tính của bạn.") },

        // Provider Configuration Panels
        { "UI_ConfigPexelsTitle", ("Pexels API Configuration", "Cấu hình Pexels API") },
        { "UI_KeyValid", ("Key set", "Đã có key") },
        { "UI_QuickTopicHint", ("Suggested Topics:", "Gợi ý chủ đề:") },
        { "UI_PexelsApiKey", ("Pexels API Key:", "Pexels API Key:") },
        { "UI_PexelsQuery", ("Search Keywords:", "Từ khóa chủ đề:") },
        { "UI_PexelsKeyHelp", ("Required. Get a free key at pexels.com/api. Keys are stored encrypted for your Windows account.", "Bắt buộc. Lấy key miễn phí tại pexels.com/api. Key được lưu mã hóa theo tài khoản Windows của bạn.") },

        { "UI_ConfigWallhavenTitle", ("Wallhaven 4K/8K Configuration", "Cấu hình Wallhaven 4K/8K") },
        { "UI_WallhavenQuery", ("Search Keywords:", "Từ khóa tìm kiếm:") },
        { "UI_WallhavenApiKey", ("Wallhaven API Key (Optional):", "Wallhaven API Key (Tùy chọn):") },

        { "UI_ConfigRedditTitle", ("Reddit Wallpapers Configuration", "Cấu hình Reddit Wallpapers") },
        { "UI_RedditSub", ("Subreddits (wallpapers, EarthPorn...):", "Tên Subreddit (wallpapers, EarthPorn...):") },
        { "UI_RedditClientId", ("Reddit Client ID (Recommended):", "Reddit Client ID (Nên có):") },
        { "UI_RedditClientIdHelp", ("Reddit often blocks anonymous requests. Create an \"installed app\" at reddit.com/prefs/apps and paste its client ID.", "Reddit thường chặn truy cập ẩn danh. Tạo một \"installed app\" tại reddit.com/prefs/apps rồi dán client ID vào đây.") },
        { "UI_ShowSecret", ("Show", "Hiện") },
        { "UI_HideSecret", ("Hide", "Ẩn") },

        { "UI_ConfigLocalTitle", ("Local Folder Configuration", "Cấu hình thư mục máy") },
        { "UI_LocalFolderPath", ("Folder Path:", "Đường dẫn thư mục:") },
        { "UI_BrowseBtn", ("Browse", "Chọn") },

        { "UI_ConfigUnsplashTitle", ("Unsplash Photos Configuration", "Cấu hình Unsplash Photos") },
        { "UI_UnsplashQuery", ("Search Keywords:", "Từ khóa tìm kiếm:") },
        { "UI_UnsplashApiKey", ("Access Key (Optional):", "Access Key (Tùy chọn):") },

        { "UI_BingNoConfigHint", ("Bing Daily automatically syncs 4K wallpapers daily. No setup required.", "Bing Daily tự động đồng bộ ảnh 4K mỗi ngày từ Microsoft. Không cần cài đặt thêm.") },
        { "UI_NasaNoConfigHint", ("NASA APOD fetches daily astronomical photos via NASA Open API.", "NASA APOD tự động lấy ảnh thiên văn hàng ngày từ NASA. Không cần cài đặt thêm.") },

        { "UI_TopicModeLabel", ("Topic Mode:", "Chế độ chủ đề:") },
        { "UI_TopicModeRandom", ("Random", "Ngẫu nhiên") },
        { "UI_TopicModeSequential", ("Sequential", "Lần lượt") },
        { "UI_TopicHelp", ("Enter multiple topics separated by commas (e.g. nature, cyberpunk, anime, space)", "Nhập nhiều chủ đề cách nhau bằng dấu phẩy (vd: nature, cyberpunk, anime, space)") },
        { "UI_ClearTopicsBtn", ("Clear", "Xóa") },
        { "UI_TestSampleBtn", ("Preview Sample", "Xem trước ảnh") },
        { "UI_QuickSampleTitle", ("Quick Sample Preview", "Xem trước ảnh mẫu") },
        { "UI_QuickSampleDesc", ("Fetch one sample image to preview without changing desktop wallpaper", "Tải một ảnh mẫu để xem trước mà không đổi hình nền Desktop") },
        { "UI_LoadingPreview", ("Fetching wallpaper...", "Đang tải hình nền...") },
        { "UI_TestSampleSuccess", ("Sample preview loaded.", "Đã tải ảnh mẫu xem trước.") },
        { "UI_FrequencySliderLabel", ("Switch Interval:", "Tần suất đổi ảnh:") },
        { "UI_NextCountdown", ("Next switch in:", "Đổi sau:") },

        // Provider Summary Descriptions
        { "UI_LocalDesc", ("Scan and set wallpapers directly from your local computer folder.", "Đổi hình nền trực tiếp từ thư mục trên máy tính của bạn.") },
        { "UI_PexelsDesc", ("High-resolution photography from Pexels API by keywords.", "Ảnh chất lượng cao từ Pexels API theo từ khóa.") },
        { "UI_BingDesc", ("Ultra HD wallpaper refreshed every day from Microsoft Bing.", "Hình nền Ultra HD mỗi ngày từ Microsoft Bing.") },
        { "UI_RedditDesc", ("High-resolution wallpapers from Reddit communities.", "Ảnh phân giải cao từ các cộng đồng Reddit.") },
        { "UI_WallhavenDesc", ("Artistic wallpaper collection by tags and categories.", "Kho hình nền nghệ thuật 2K/4K/8K từ Wallhaven.") },
        { "UI_NasaDesc", ("Astronomy Picture of the Day from NASA Hubble and James Webb.", "Ảnh thiên văn chính thức mỗi ngày của NASA.") },
        { "UI_UnsplashDesc", ("Artistic landscape and nature photography.", "Nhiếp ảnh nghệ thuật phong cảnh từ Unsplash.") },

        // Tab 1: Displays & Layout
        { "UI_ModeSection", ("Display Mode & Scaling", "Chế độ hiển thị & Căn chỉnh") },
        { "UI_ModeSynced", ("Synced (1 for all)", "Đồng bộ (1 ảnh chung)") },
        { "UI_ModePerMonitor", ("Per-Monitor", "Mỗi màn hình 1 ảnh") },
        { "UI_ModeSpan", ("Span across monitors", "Trải rộng các màn hình") },
        { "UI_ScaleLabel", ("Scale:", "Căn chỉnh:") },
        { "UI_ScaleFill", ("Fill — Crop to screen", "Fill — Cắt vừa khung") },
        { "UI_ScaleFit", ("Fit — Maintain ratio", "Fit — Giữ nguyên tỉ lệ") },
        { "UI_ScaleStretch", ("Stretch — Full screen", "Stretch — Kéo dãn khung") },
        { "UI_ScaleCenter", ("Center — Centered", "Center — Đặt ở chính giữa") },
        { "UI_ScaleTile", ("Tile — Repeat", "Tile — Lặp lại ô cờ") },
        { "UI_ScaleSpan", ("Span — Span monitors", "Span — Trải rộng") },
        { "UI_DetectedMonitorsTitle", ("Display Topology", "Sơ đồ màn hình") },
        { "UI_EmptyMonitorsTitle", ("No displays detected", "Không tìm thấy màn hình nào") },
        { "UI_EmptyMonitorsDesc", ("Reconnect a monitor or refresh the display topology.", "Kết nối lại màn hình hoặc làm mới danh sách hiển thị.") },
        { "UI_RefreshDisplaysBtn", ("Refresh Displays", "Làm mới màn hình") },
        { "UI_ConnectedStatus", ("Connected", "Đang kết nối") },
        { "UI_MonitorSourceLabel", ("Wallpaper Source:", "Nguồn hình nền:") },
        { "UI_SourceUseGlobal", ("Sync with Global Source", "Dùng chung với Nguồn chính") },
        { "UI_ChangeThisMonitorBtn", ("Change screen", "Đổi ảnh màn này") },
        { "UI_PrimaryBadge", ("Primary", "Màn chính") },
        { "UI_MonitorKeywordsLabel", ("Keywords:", "Từ khóa:") },
        { "UI_MonitorFolderLabel", ("Folder:", "Thư mục:") },
        { "UI_PerMonitorActiveBanner", ("Per-Monitor mode: Assign distinct sources and switch wallpapers independently.", "Chế độ riêng từng màn: Bạn có thể chọn nguồn riêng và đổi ảnh độc lập cho từng màn hình.") },
        { "UI_SyncedActiveBanner", ("Synced mode: All monitors display the same wallpaper from Global Source.", "Chế độ đồng bộ: Tất cả màn hình dùng chung 1 ảnh theo Nguồn chính.") },
        { "UI_CurrentWallpaperLabel", ("Current:", "Ảnh hiện tại:") },
        { "UI_NoWallpaperAssigned", ("(No wallpaper applied yet)", "(Chưa áp dụng hình nền)") },

        // Tab 2: Schedule & Settings
        { "UI_IntervalSectionTitle", ("Switch Interval", "Tần suất đổi hình nền") },
        { "UI_IntervalLabel", ("Change Interval (Minutes):", "Tần suất đổi (Phút):") },
        { "UI_MinutesUnit", ("minutes", "phút") },
        { "UI_QuickIntervalTitle", ("Quick Presets:", "Chọn nhanh:") },
        { "UI_Preset15Min", ("15m", "15 phút") },
        { "UI_Preset30Min", ("30m", "30 phút") },
        { "UI_Preset1Hour", ("1h", "1 giờ") },
        { "UI_Preset2Hour", ("2h", "2 giờ") },
        { "UI_Preset4Hour", ("4h", "4 giờ") },
        { "UI_Preset24Hour", ("24h", "24 giờ") },
        { "UI_AutoStart", ("Start with Windows", "Khởi động cùng Windows") },

        { "UI_MetadataSectionTitle", ("Photo Information Display", "Hiển thị thông tin ảnh") },
        { "UI_ShowWallpaperInfoOnDesktop", ("Show title & author on Desktop (Watermark)", "Hiện tên ảnh & tác giả trên Desktop (Watermark)") },
        { "UI_SpotlightHelpText", ("Shows a frosted glass badge at bottom corner of Desktop.", "Hiển thị thẻ chữ mờ nghệ thuật ở góc dưới màn hình Desktop.") },
        { "UI_ShowWallpaperInfoInApp", ("Show title & author in App & notifications", "Hiện tên ảnh & tác giả trong ứng dụng & thông báo") },
        { "UI_AppMetaHelpText", ("Shows photo info on Live Preview bar and toasts.", "Hiển thị tên tác phẩm và nguồn ảnh trên thanh xem trước và thông báo.") },

        { "UI_CacheSection", ("Cache & Storage", "Bộ nhớ đệm & Lưu trữ") },
        { "UI_MaxCachedImages", ("Max rolling cache images:", "Số lượng ảnh tạm tối đa:") },
        { "UI_CacheHelpText", ("Automatically purges oldest cache files (FIFO) to save disk space.", "Tự động xóa ảnh tạm cũ nhất (cuốn chiếu FIFO) để tiết kiệm ổ cứng.") },
        { "UI_ClearCacheOnExit", ("Clear cache automatically on exit", "Tự động dọn sạch cache khi đóng ứng dụng") },
        { "UI_CurrentCacheUsage", ("Current Cache:", "Dung lượng cache hiện tại:") },
        { "UI_ClearCacheNowBtn", ("Clear Cache", "Dọn Cache") },
        { "UI_OpenFavoritesFolderBtn", ("Open Favorites", "Mở yêu thích") },

        { "UI_BlacklistSectionTitle", ("Blacklisted Images", "Danh sách ảnh chặn") },
        { "UI_BlacklistInfo", ("Blocked Images:", "Số ảnh đã chặn:") },
        { "UI_BlacklistHelpText", ("Blocked wallpapers will never appear again.", "Những ảnh bị chặn sẽ không bao giờ xuất hiện lại.") },
        { "UI_ClearBlacklistBtn", ("Clear Blacklist", "Xóa mục chặn") },

        // Bottom Sticky Action Bar
        { "UI_TrayActiveHint", ("Running in Tray", "Đang chạy ngầm") },
        { "UI_TrayActionHint", ("Double-click tray icon to open window", "Nhấp đúp icon khay để mở lại cửa sổ") },
        { "UI_ChangeNowBtn", ("Change Now", "Đổi ảnh ngay") },
        { "UI_ChangingBtn", ("Changing...", "Đang đổi...") },
        { "UI_RetryBtn", ("Retry", "Thử lại") },
        { "UI_PausedStatus", ("Paused", "Đang tạm dừng") },
        { "UI_SwitchingSoon", ("Switching soon...", "Đang chuẩn bị đổi...") },
        { "UI_SaveBtn", ("Save & Apply", "Lưu & Áp dụng") },

        // Live Video Wallpaper
        { "UI_LiveVideoTitle", ("Live Video Wallpaper", "Hình nền Video động") },
        { "UI_LiveVideoDesc", ("Loop video behind desktop icons using native Windows WorkerW.", "Phát video lặp phía sau biểu tượng Desktop qua Windows WorkerW.") },
        { "UI_LiveVideoFileLabel", ("Source video (.mp4, .wmv, .mkv, .avi):", "Tệp video nguồn (.mp4, .wmv, .mkv, .avi):") },
        { "UI_LiveBrowseVideoBtn", ("Browse Video", "Chọn video") },
        { "UI_LivePerfTitle", ("Performance & Power", "Hiệu năng & Tiết kiệm pin") },
        { "UI_LivePauseFullscreen", ("Pause automatically when a fullscreen app is active", "Tự động tạm dừng khi có ứng dụng toàn màn hình") },
        { "UI_LivePauseBattery", ("Pause automatically while running on battery", "Tự động tạm dừng khi máy tính dùng pin") },
        { "UI_LiveVolumeLabel", ("Video volume:", "Âm lượng video:") },
        { "UI_LiveStartBtn", ("Start Live Wallpaper", "Bật hình nền động") },
        { "UI_LiveStopBtn", ("Stop Live Wallpaper", "Dừng hình nền động") },
        { "UI_LiveStatusRunning", ("Running", "Đang phát") },
        { "UI_LiveStatusStopped", ("Stopped", "Đã dừng") },

        // Messages
        { "Msg_SaveSuccess", ("Settings saved successfully.", "Đã lưu & áp dụng cài đặt thành công.") },
        { "Msg_FavoriteSaved", ("Added current wallpaper to Favorites.", "Đã thêm ảnh vào bộ sưu tập Yêu thích.") },
        { "Msg_CacheCleared", ("Temporary cache cleaned up successfully.", "Đã dọn dẹp sạch bộ nhớ đệm tạm.") },
        { "Msg_BlacklistSuccess", ("Image added to Blacklist.", "Đã thêm ảnh vào danh sách chặn.") },
        { "Msg_ClearBlacklistConfirm", ("Are you sure you want to clear all blacklisted images?", "Bạn có chắc chắn muốn xóa toàn bộ danh sách ảnh đã chặn không?") },
        { "Msg_ClearBlacklistDone", ("Blacklist cleared successfully.", "Đã xóa danh sách chặn thành công.") },
        { "Msg_FetchingSample", ("Fetching sample preview...", "Đang tải ảnh mẫu xem trước...") },
        { "Msg_SampleFailed", ("Could not fetch a sample image. Check keywords or network connection.", "Không thể tải ảnh mẫu từ nguồn này. Kiểm tra từ khóa hoặc kết nối mạng.") },
        { "Msg_ChangeFailed", ("Could not change wallpaper. Check keywords or network connection.", "Không thể đổi ảnh từ nguồn này. Kiểm tra từ khóa hoặc kết nối mạng.") },
        { "Msg_ChangeSuccess", ("Wallpaper updated.", "Đã đổi hình nền.") },
        { "Msg_TopicCleared", ("Topic list cleared.", "Đã xóa danh sách chủ đề.") },
        { "Msg_NoWallpaperToSave", ("No active wallpaper to save.", "Chưa có ảnh nền đang hoạt động để lưu.") },
        { "Msg_LiveSelectValidVideo", ("Select a valid video file before starting.", "Vui lòng chọn tệp video hợp lệ trước khi bắt đầu.") },
        { "Msg_LiveStarted", ("Live video wallpaper started on desktop.", "Đã bật hình nền video động trên Desktop.") },
        { "Msg_LiveStopped", ("Live video wallpaper stopped.", "Đã dừng hình nền video động.") },
        { "Msg_LiveAttachFailed", ("Could not attach video window to desktop WorkerW.", "Không thể gắn cửa sổ video vào Desktop WorkerW.") },
        { "Msg_BlacklistApplied", ("Image blocked and replaced with a new wallpaper.", "Đã chặn ảnh hiện tại và chuyển sang ảnh mới.") },
        { "Msg_PositiveIntervalRequired", ("Interval must be greater than zero minutes.", "Tần suất đổi ảnh phải là số phút lớn hơn 0.") },
        { "Msg_MonitorChanged", ("Updated wallpaper on display {0}.", "Đã đổi ảnh màn hình {0}.") },
        { "Msg_MonitorChangeFailed", ("Could not update wallpaper on display {0}.", "Không thể đổi ảnh màn hình {0}.") },
        { "Msg_SaveFailed", ("Could not save image: {0}", "Không thể lưu ảnh: {0}") },
        { "Msg_FavoriteFailed", ("Could not save image to Favorites.", "Không thể lưu ảnh vào mục Yêu thích.") },
        { "Msg_OpenFolderFailed", ("Could not open folder: {0}", "Không thể mở thư mục: {0}") },
        { "Msg_IntervalUpdated", ("Switch interval set to {0} min.", "Tần suất đổi ảnh: {0} phút.") },
        { "Msg_TopicUpdated", ("{0}: {1}", "{0}: {1}") },
        { "Msg_ImageSaved", ("Wallpaper saved.", "Đã lưu hình nền.") },

        // Shared UI chrome & preview details
        { "UI_CloseBtn", ("Close", "Đóng") },
        { "UI_NoWallpaperTitle", ("No wallpaper yet", "Chưa có hình nền") },
        { "UI_WaitingAutoSwitch", ("Waiting for automatic switch...", "Đang chờ đổi ảnh tự động...") },
        { "UI_DetailsFormat", ("Source: {0} | Size: {1:F1} KB | Updated: {2:HH:mm:ss}", "Nguồn: {0} | Kích thước: {1:F1} KB | Cập nhật: {2:HH:mm:ss}") },
        { "UI_DetailsSourceOnly", ("Source: {0}", "Nguồn: {0}") },
        { "UI_MonitorPrefix", ("Display", "Màn hình") },
    };

    public static string Get(string key)
    {
        if (!Strings.TryGetValue(key, out var pair))
        {
            return key;
        }

        return CurrentLanguage switch
        {
            AppLanguage.Vietnamese => pair.vi,
            AppLanguage.English => pair.en,
            _ => FormatBilingual(pair.en, pair.vi, key)
        };
    }

    private static string FormatBilingual(string en, string vi, string key = "")
    {
        if (string.IsNullOrWhiteSpace(en)) return vi ?? string.Empty;
        if (string.IsNullOrWhiteSpace(vi) || string.Equals(en.Trim(), vi.Trim(), StringComparison.OrdinalIgnoreCase))
            return en;

        // Đối với buttons, tabs, menu items, badges, hoặc chuỗi ngắn: Giữ nhãn tiếng Việt gọn gàng, không ghép ngoặc đơn làm vỡ giao diện
        if (key.EndsWith("Btn") || key.EndsWith("Button") || key.StartsWith("UI_Nav") ||
            key.StartsWith("Menu_") || key.Contains("Badge") || key.Contains("Preset") ||
            key.EndsWith("Title") || key.StartsWith("UI_Source") ||
            (key.EndsWith("Text") && !key.EndsWith("HelpText")) ||
            en.Length <= 25)
        {
            return vi;
        }

        return $"{vi} — {en}".Trim();
    }

    public static string GetEn(string key) => Strings.TryGetValue(key, out var pair) ? pair.en : key;
    public static string GetVi(string key) => Strings.TryGetValue(key, out var pair) ? pair.vi : key;
}
