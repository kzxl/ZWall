using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ZWall.Services;

namespace ZWall.Models;

public enum WallpaperMode
{
    Synced = 0,     // Tất cả màn hình dùng chung 1 hình nền
    PerMonitor = 1, // Mỗi màn hình có hình nền và nguồn riêng
    Span = 2        // 1 hình nền trải rộng qua toàn bộ các màn hình
}

public enum WallpaperScale
{
    Center = 0,
    Tile = 1,
    Stretch = 2,
    Fit = 3,
    Fill = 4,
    Span = 5
}

public enum TopicSelectionMode
{
    Random = 0,     // Ngẫu nhiên các topic trong danh sách
    Sequential = 1  // Lần lượt theo thứ tự vòng tròn (Round-Robin)
}

public class ProviderConfig
{
    public const string DefaultSourceType = "BingDaily";

    public string Type { get; set; } = DefaultSourceType; // "Pexels", "BingDaily", "Reddit", "Wallhaven", "Nasa", "Local", "Unsplash"
    public string LocalFolderPath { get; set; } = string.Empty;
    [JsonConverter(typeof(ProtectedStringConverter))]
    public string PexelsApiKey { get; set; } = string.Empty;
    public string PexelsQuery { get; set; } = "nature";
    public TopicSelectionMode TopicMode { get; set; } = TopicSelectionMode.Random;

    // New Providers Config
    public string RedditSubreddit { get; set; } = "wallpapers"; // "wallpapers", "EarthPorn", "spaceporn", "AnimeWallpaper"
    [JsonConverter(typeof(ProtectedStringConverter))]
    public string RedditClientId { get; set; } = string.Empty;
    public string WallhavenQuery { get; set; } = "nature";      // "nature", "anime", "cyberpunk", "landscape"
    [JsonConverter(typeof(ProtectedStringConverter))]
    public string WallhavenApiKey { get; set; } = string.Empty;
    [JsonConverter(typeof(ProtectedStringConverter))]
    public string NasaApiKey { get; set; } = "DEMO_KEY";
    [JsonConverter(typeof(ProtectedStringConverter))]
    public string UnsplashApiKey { get; set; } = string.Empty;
    public string UnsplashQuery { get; set; } = "nature";
}

public class MonitorConfig
{
    public string MonitorId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string FriendlyName { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
    public ProviderConfig Source { get; set; } = new();
}

public class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public WallpaperMode Mode { get; set; } = WallpaperMode.Synced;
    public WallpaperScale Scale { get; set; } = WallpaperScale.Fill;
    public int IntervalMinutes { get; set; } = 15;
    public bool AutoStart { get; set; } = true;
    public string Language { get; set; } = "vi"; // "vi", "en", "bilingual"
    public string Theme { get; set; } = "obsidian_dark"; // "obsidian_dark", "clean_light"
    public bool ShowWallpaperInfoOnDesktop { get; set; } = false; // Hiển thị tên ảnh và tác giả ở góc desktop
    public bool ShowWallpaperInfoInApp { get; set; } = true;      // Hiển thị tên ảnh và tác giả trong app & toast
    public int MaxCachedImages { get; set; } = 5;                 // Giới hạn số lượng ảnh tạm cuốn chiếu (FIFO)
    public bool ClearCacheOnExit { get; set; } = false;           // Tự động xóa sạch cache khi thoát app
    public string FavoritesFolderPath { get; set; } = string.Empty; // Thư mục lưu ảnh yêu thích

    public string GetEffectiveFavoritesFolder()
    {
        if (!string.IsNullOrWhiteSpace(FavoritesFolderPath) && Directory.Exists(FavoritesFolderPath))
        {
            return FavoritesFolderPath;
        }
        var defaultFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ZWall Wallpapers");
        if (!Directory.Exists(defaultFolder))
        {
            try
            {
                Directory.CreateDirectory(defaultFolder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[AppSettings] Failed to create favorites folder '{defaultFolder}': {ex.Message}");
            }
        }
        return defaultFolder;
    }

    // Nguồn ảnh chung khi ở chế độ Synced hoặc Span
    public ProviderConfig GlobalSource { get; set; } = new();

    // Cấu hình riêng cho từng màn hình khi ở chế độ PerMonitor
    public List<MonitorConfig> Monitors { get; set; } = new();

    /// <summary>Returns the saved config for a monitor, preferring the stable monitor ID over the device name.</summary>
    public MonitorConfig? FindMonitorConfig(string? monitorId, string? deviceName)
    {
        if (!string.IsNullOrEmpty(monitorId))
        {
            var byId = Monitors.FirstOrDefault(m => m.MonitorId == monitorId);
            if (byId != null) return byId;
        }

        // Device names can repeat or shift between sessions, so they only identify entries saved without an ID.
        if (string.IsNullOrEmpty(deviceName)) return null;
        return Monitors.FirstOrDefault(m => m.DeviceName == deviceName &&
            (string.IsNullOrEmpty(m.MonitorId) || string.IsNullOrEmpty(monitorId)));
    }

    // Thuộc tính tương thích ngược với bản cũ: chỉ đọc từ file cũ, không bao giờ ghi lại.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SourceType
    {
        get => null;
        set { if (value != null) GlobalSource.Type = value; }
    }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LocalFolderPath
    {
        get => null;
        set { if (value != null) GlobalSource.LocalFolderPath = value; }
    }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PexelsApiKey
    {
        get => null;
        set { if (value != null) GlobalSource.PexelsApiKey = value; }
    }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PexelsQuery
    {
        get => null;
        set { if (value != null) GlobalSource.PexelsQuery = value; }
    }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TopicSelectionMode? TopicMode
    {
        get => null;
        set { if (value.HasValue) GlobalSource.TopicMode = value.Value; }
    }

    // SHA-256 of the Pexels key that used to ship in source and was published; it is revoked.
    private const string RevokedPexelsKeySha256 = "7646A3F25CA90C4A6195FECE603559BE54A7026F411B8344655401C0A5580B1E";

    private static readonly Regex PlainSecretPattern = new(
        "\"(PexelsApiKey|RedditClientId|WallhavenApiKey|NasaApiKey|UnsplashApiKey)\"\\s*:\\s*\"(?!" + SecretProtector.Prefix + ")[^\"]+\"",
        RegexOptions.Compiled);

    public static AppSettings Load()
    {
        var path = GetSettingsPath();
        if (File.Exists(path))
        {
            try
            {
                var json = File.ReadAllText(path);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings != null)
                {
                    settings.ClearRevokedKeys();
                    if (PlainSecretPattern.IsMatch(json))
                    {
                        settings.TrySaveEncrypted();
                    }
                    return settings;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AppSettings] Failed to load settings '{path}': {ex.Message}");
            }
        }
        return new AppSettings();
    }

    private void TrySaveEncrypted()
    {
        try
        {
            Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"[AppSettings] Failed to re-save settings with encrypted keys: {ex.Message}");
        }
    }

    internal void ClearRevokedKeys()
    {
        foreach (var source in (Monitors ?? []).Select(m => m.Source).Append(GlobalSource))
        {
            if (source != null && IsRevokedPexelsKey(source.PexelsApiKey))
            {
                source.PexelsApiKey = string.Empty;
            }
        }
    }

    internal static bool IsRevokedPexelsKey(string? key) =>
        !string.IsNullOrEmpty(key) &&
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key.Trim()))) == RevokedPexelsKeySha256;

    public void Save()
    {
        var path = GetSettingsPath();
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(this, JsonOptions);
        var tempPath = path + ".tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, path, overwrite: true);
    }

    private static string GetSettingsPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZWall", "settings.json");
    }
}
