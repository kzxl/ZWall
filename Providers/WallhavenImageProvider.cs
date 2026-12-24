using System.Text.Json;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Providers;

public class WallhavenImageProvider : BaseHttpImageProvider
{
    private const string ProviderName = "Wallhaven";

    private readonly string _rawQuery;
    private readonly string _apiKey;
    private readonly TopicSelectionMode _topicMode;

    public WallhavenImageProvider(string? query, string? apiKey = "", TopicSelectionMode topicMode = TopicSelectionMode.Random)
    {
        _rawQuery = string.IsNullOrWhiteSpace(query) ? "nature" : query.Trim();
        _apiKey = apiKey?.Trim() ?? string.Empty;
        _topicMode = topicMode;
    }

    public override async Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var currentTopic = TopicResolver.ResolveTopic(_rawQuery, _topicMode, ProviderName, "nature");
            var url = $"https://wallhaven.cc/api/v1/search?q={Uri.EscapeDataString(currentTopic)}&sorting=random&resolutions=1920x1080,2560x1440,3840x2160&purity=100";
            if (!string.IsNullOrEmpty(_apiKey))
            {
                url += $"&apikey={Uri.EscapeDataString(_apiKey)}";
            }

            using var doc = await FetchJsonAsync(url, cancellationToken).ConfigureAwait(false);
            if (doc is null || !doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var candidates = CollectCandidates(data, currentTopic);
            if (candidates.Count == 0)
            {
                return null;
            }

            var selected = candidates[Random.Shared.Next(candidates.Count)];
            return await DownloadAndRegisterAsync(selected.Url, ProviderName, ProviderName, selected.Title, selected.Author, selected.SourceUrl, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[WallhavenImageProvider] Error fetching from Wallhaven ({_rawQuery}): {ex.Message}");
        }

        return null;
    }

    private static List<(string Url, string Title, string Author, string SourceUrl)> CollectCandidates(JsonElement data, string topic)
    {
        var candidates = new List<(string Url, string Title, string Author, string SourceUrl)>();
        foreach (var item in data.EnumerateArray())
        {
            var imgUrl = ReadString(item, "path");
            if (string.IsNullOrEmpty(imgUrl) || BlacklistManager.Instance.IsBlacklisted(imgUrl))
            {
                continue;
            }

            string id = ReadString(item, "id");
            string uploader = item.TryGetProperty("uploader", out var upEl) && upEl.ValueKind == JsonValueKind.Object
                ? ReadString(upEl, "username", "Wallhaven Community")
                : "Wallhaven Community";
            string pageUrl = ReadString(item, "url", $"https://wallhaven.cc/w/{id}");
            string title = !string.IsNullOrEmpty(topic) ? $"Wallhaven #{id} ({topic})" : $"Wallhaven #{id}";

            candidates.Add((imgUrl, title, uploader, pageUrl));
        }

        return candidates;
    }
}
