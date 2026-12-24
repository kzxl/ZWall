using System.IO;
using System.Text.Json;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Providers;

public class BingDailyImageProvider : BaseHttpImageProvider
{
    private const string ProviderName = "BingDaily";
    private const string ArchiveApiUrl = "https://www.bing.com/HPImageArchive.aspx?format=js&idx=0&n=8&mkt=en-US";

    public override async Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ZWall", ProviderName);
            Directory.CreateDirectory(tempDir);

            var todayStr = DateTime.UtcNow.ToString("yyyyMMdd");
            var cachedTodayFile = Path.Combine(tempDir, $"bing_{todayStr}.jpg");
            bool cachedIsBlacklisted = BlacklistManager.Instance.IsBlacklisted(cachedTodayFile);

            if (!cachedIsBlacklisted && File.Exists(cachedTodayFile) && new FileInfo(cachedTodayFile).Length > 10000)
            {
                return cachedTodayFile;
            }

            using var doc = await FetchJsonAsync(ArchiveApiUrl, cancellationToken).ConfigureAwait(false);
            if (doc is null || !doc.RootElement.TryGetProperty("images", out var images) || images.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            // A blacklisted daily file must not be overwritten in place, or it would be returned again.
            var targetFile = cachedIsBlacklisted
                ? Path.Combine(tempDir, $"bing_{Guid.NewGuid():N}.jpg")
                : cachedTodayFile;

            foreach (var imgObj in images.EnumerateArray())
            {
                var fullImageUrl = ResolveImageUrl(imgObj);
                if (string.IsNullOrEmpty(fullImageUrl) || BlacklistManager.Instance.IsBlacklisted(fullImageUrl))
                {
                    continue;
                }

                var downloadedPath = await DownloadStreamToDiskAsync(fullImageUrl, targetFile, cancellationToken).ConfigureAwait(false);
                if (string.IsNullOrEmpty(downloadedPath))
                {
                    continue;
                }

                CacheManager.EnforceRollingLimit(tempDir, MaxCachedCount, [downloadedPath]);
                WallpaperMetadataManager.Instance.Register(new WallpaperMetadata
                {
                    FilePath = downloadedPath,
                    Title = ReadString(imgObj, "title", "Bing Daily Wallpaper"),
                    Author = ReadString(imgObj, "copyright"),
                    SourceUrl = ReadString(imgObj, "copyrightlink"),
                    Provider = ProviderName
                });
                return downloadedPath;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[BingDailyImageProvider] Error fetching Bing Daily wallpaper: {ex.Message}");
        }

        return null;
    }

    private static string? ResolveImageUrl(JsonElement imgObj)
    {
        var urlSuffix = ReadString(imgObj, "url");
        if (string.IsNullOrEmpty(urlSuffix))
        {
            var urlBase = ReadString(imgObj, "urlbase");
            urlSuffix = string.IsNullOrEmpty(urlBase) ? string.Empty : urlBase + "_1920x1080.jpg";
        }

        if (string.IsNullOrEmpty(urlSuffix))
        {
            return null;
        }

        return urlSuffix.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? urlSuffix : $"https://www.bing.com{urlSuffix}";
    }
}
