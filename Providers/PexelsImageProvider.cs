using System.Text.Json;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Providers;

public class PexelsImageProvider : BaseHttpImageProvider
{
    private const string ProviderName = "Pexels";

    private readonly string _apiKey;
    private readonly string _rawQuery;
    private readonly TopicSelectionMode _topicMode;

    public PexelsImageProvider(string? apiKey, string? query, TopicSelectionMode topicMode = TopicSelectionMode.Random)
    {
        _apiKey = apiKey?.Trim() ?? string.Empty;
        _rawQuery = string.IsNullOrWhiteSpace(query) ? "nature" : query.Trim();
        _topicMode = topicMode;
    }

    public override async Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_apiKey))
        {
            System.Diagnostics.Debug.WriteLine("[PexelsImageProvider] No API key configured.");
            return null;
        }

        try
        {
            string currentTopic = TopicResolver.ResolveTopic(_rawQuery, _topicMode, ProviderName, "nature");

            for (int attempt = 0; attempt < 3; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var localPath = await TryFetchOnceAsync(currentTopic, cancellationToken).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(localPath))
                {
                    return localPath;
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PexelsImageProvider] Error fetching image ({_rawQuery}): {ex.Message}");
        }

        return null;
    }

    private async Task<string?> TryFetchOnceAsync(string topic, CancellationToken cancellationToken)
    {
        int randomPage = Random.Shared.Next(1, 10);
        string url = $"https://api.pexels.com/v1/search?query={Uri.EscapeDataString(topic)}&orientation=landscape&per_page=15&page={randomPage}";

        using var document = await FetchJsonAsync(url, cancellationToken, r => r.Headers.Add("Authorization", _apiKey)).ConfigureAwait(false);
        if (document is null || !document.RootElement.TryGetProperty("photos", out var photos) || photos.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var candidates = CollectCandidates(photos, topic);
        if (candidates.Count == 0)
        {
            return null;
        }

        var chosen = candidates[Random.Shared.Next(candidates.Count)];
        return await DownloadAndRegisterAsync(chosen.Url, ProviderName, ProviderName, chosen.Title, chosen.Author, chosen.PhotoUrl, cancellationToken).ConfigureAwait(false);
    }

    private static List<(string Url, string Title, string Author, string PhotoUrl)> CollectCandidates(JsonElement photos, string topic)
    {
        var candidates = new List<(string Url, string Title, string Author, string PhotoUrl)>();
        foreach (var photo in photos.EnumerateArray())
        {
            if (photo.TryGetProperty("width", out var wEl) && photo.TryGetProperty("height", out var hEl)
                && !IsLandscapeAspect(wEl.GetInt32(), hEl.GetInt32()))
            {
                continue;
            }

            if (!photo.TryGetProperty("src", out var src))
            {
                continue;
            }

            var imgUrl = ReadString(src, "original");
            if (string.IsNullOrEmpty(imgUrl) || BlacklistManager.Instance.IsBlacklisted(imgUrl))
            {
                continue;
            }

            candidates.Add((imgUrl, ReadString(photo, "alt", topic), ReadString(photo, "photographer"), ReadString(photo, "url")));
        }

        return candidates;
    }
}
