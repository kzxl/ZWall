using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Providers;

public abstract class BaseHttpImageProvider : IImageProvider
{
    protected static readonly HttpClient SharedHttpClient = new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(15),
        AutomaticDecompression = DecompressionMethods.All
    })
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    public static int MaxCachedCount { get; set; } = 5;

    public abstract Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default);

    internal static bool IsLandscapeAspect(int width, int height) => width > height && (double)width / height >= 1.15;

    protected static string ReadString(JsonElement element, string propertyName, string fallback = "")
    {
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            return fallback;
        }

        var value = prop.GetString()?.Trim();
        return string.IsNullOrEmpty(value) ? fallback : value;
    }

    protected static async Task<JsonDocument?> FetchJsonAsync(string url, CancellationToken cancellationToken, Action<HttpRequestMessage>? configureRequest = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        configureRequest?.Invoke(request);

        using var response = await SharedHttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    protected static async Task<string?> DownloadAndRegisterAsync(
        string imageUrl,
        string subFolder,
        string providerName,
        string title,
        string author,
        string sourceUrl,
        CancellationToken cancellationToken)
    {
        var localPath = await DownloadAndCacheImageAsync(imageUrl, subFolder, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrEmpty(localPath))
        {
            return null;
        }

        WallpaperMetadataManager.Instance.Register(new WallpaperMetadata
        {
            FilePath = localPath,
            Title = title,
            Author = author,
            SourceUrl = sourceUrl,
            Provider = providerName
        });
        return localPath;
    }

    protected static async Task<string?> DownloadAndCacheImageAsync(string imageUrl, string subFolder, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || BlacklistManager.Instance.IsBlacklisted(imageUrl))
        {
            return null;
        }

        var tempDir = Path.Combine(Path.GetTempPath(), "ZWall", subFolder);
        Directory.CreateDirectory(tempDir);

        var targetFile = Path.Combine(tempDir, $"wallpaper_{Guid.NewGuid():N}.jpg");
        var downloaded = await DownloadStreamToDiskAsync(imageUrl, targetFile, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrEmpty(downloaded))
        {
            return null;
        }

        CacheManager.EnforceRollingLimit(tempDir, MaxCachedCount, [downloaded]);
        return downloaded;
    }

    protected static async Task<string?> DownloadStreamToDiskAsync(string url, string targetPath, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await SharedHttpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var tempDir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(tempDir))
            {
                Directory.CreateDirectory(tempDir);
            }

            var tempDownloading = $"{targetPath}.tmp";

            await using (var httpStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
            await using (var fileStream = new FileStream(tempDownloading, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
            {
                await httpStream.CopyToAsync(fileStream, cancellationToken).ConfigureAwait(false);
            }

            if (File.Exists(targetPath))
            {
                try { File.Delete(targetPath); } catch { }
            }

            File.Move(tempDownloading, targetPath, true);
            return targetPath;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[BaseHttpImageProvider] Download error for '{url}': {ex.Message}");
            return null;
        }
    }
}
