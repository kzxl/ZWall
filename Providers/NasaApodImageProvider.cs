using System.IO;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Providers;

public class NasaApodImageProvider : BaseHttpImageProvider
{
    private const string ProviderName = "NasaApod";

    private readonly string _apiKey;

    public NasaApodImageProvider(string? apiKey = "")
    {
        _apiKey = string.IsNullOrWhiteSpace(apiKey) ? "DEMO_KEY" : apiKey.Trim();
    }

    public override async Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ZWall", ProviderName);
            Directory.CreateDirectory(tempDir);

            var todayStr = DateTime.UtcNow.ToString("yyyyMMdd");
            var cachedTodayFile = Path.Combine(tempDir, $"apod_{todayStr}.jpg");

            if (File.Exists(cachedTodayFile) && new FileInfo(cachedTodayFile).Length > 10000
                && !BlacklistManager.Instance.IsBlacklisted(cachedTodayFile))
            {
                return cachedTodayFile;
            }

            string url = $"https://api.nasa.gov/planetary/apod?api_key={Uri.EscapeDataString(_apiKey)}";
            using var doc = await FetchJsonAsync(url, cancellationToken).ConfigureAwait(false);
            if (doc is null)
            {
                return null;
            }

            var root = doc.RootElement;
            if (ReadString(root, "media_type") != "image")
            {
                return null;
            }

            var imgUrl = ReadString(root, "hdurl");
            if (string.IsNullOrEmpty(imgUrl))
            {
                imgUrl = ReadString(root, "url");
            }

            if (string.IsNullOrEmpty(imgUrl) || BlacklistManager.Instance.IsBlacklisted(imgUrl))
            {
                return null;
            }

            var downloaded = await DownloadStreamToDiskAsync(imgUrl, cachedTodayFile, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrEmpty(downloaded))
            {
                return null;
            }

            WallpaperMetadataManager.Instance.Register(new WallpaperMetadata
            {
                FilePath = downloaded,
                Title = ReadString(root, "title", "NASA APOD"),
                Author = ReadString(root, "copyright", "NASA / JPL"),
                SourceUrl = imgUrl,
                Provider = ProviderName
            });
            return downloaded;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NasaApodImageProvider] Error fetching NASA APOD: {ex.Message}");
        }

        return null;
    }
}
