using System.Text.Json;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Providers;

public class UnsplashImageProvider : BaseHttpImageProvider
{
    private const string ProviderName = "Unsplash";
    private const string DefaultPhotographer = "Unsplash Photographer";

    // Unsplash open image endpoint used when no API key is configured (no key needed).
    private const string FallbackImageUrl = "https://images.unsplash.com/photo-1506744038136-46273834b3fb?auto=format&fit=crop&w=3840&q=85";

    private readonly string _apiKey;
    private readonly string _rawQuery;
    private readonly TopicSelectionMode _topicMode;

    public UnsplashImageProvider(string? apiKey, string? query, TopicSelectionMode topicMode = TopicSelectionMode.Random)
    {
        _apiKey = apiKey?.Trim() ?? string.Empty;
        _rawQuery = string.IsNullOrWhiteSpace(query) ? "landscape" : query.Trim();
        _topicMode = topicMode;
    }

    public override async Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrEmpty(_apiKey))
            {
                return await DownloadAndCacheImageAsync(FallbackImageUrl, ProviderName, cancellationToken).ConfigureAwait(false);
            }

            var currentTopic = TopicResolver.ResolveTopic(_rawQuery, _topicMode, ProviderName, "landscape");
            var url = $"https://api.unsplash.com/photos/random?query={Uri.EscapeDataString(currentTopic)}&orientation=landscape&client_id={Uri.EscapeDataString(_apiKey)}";

            using var doc = await FetchJsonAsync(url, cancellationToken).ConfigureAwait(false);
            if (doc is null || !doc.RootElement.TryGetProperty("urls", out var urls))
            {
                return null;
            }

            var root = doc.RootElement;
            var imgUrl = ReadString(urls, "full");
            if (string.IsNullOrEmpty(imgUrl))
            {
                return null;
            }

            string title = ReadString(root, "alt_description", ReadString(root, "description", currentTopic));
            string author = root.TryGetProperty("user", out var userEl) ? ReadString(userEl, "name", DefaultPhotographer) : DefaultPhotographer;
            string photoPage = root.TryGetProperty("links", out var linksEl) ? ReadString(linksEl, "html") : string.Empty;

            return await DownloadAndRegisterAsync(imgUrl, ProviderName, ProviderName, title, author, photoPage, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[UnsplashImageProvider] Error fetching from Unsplash ({_rawQuery}): {ex.Message}");
        }

        return null;
    }
}
