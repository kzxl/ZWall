using System.Text.Json;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Providers;

public class RedditImageProvider : BaseHttpImageProvider
{
    private const string UserAgent = "ZWall/1.0 (Windows NT 10.0; Win64; x64)";

    private readonly string _rawSubreddit;
    private readonly TopicSelectionMode _topicMode;

    public RedditImageProvider(string? subreddit, TopicSelectionMode topicMode = TopicSelectionMode.Random)
    {
        _rawSubreddit = string.IsNullOrWhiteSpace(subreddit) ? "wallpapers" : subreddit.Trim();
        _topicMode = topicMode;
    }

    public override async Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var activeSub = TopicResolver.ResolveTopic(_rawSubreddit, _topicMode, "Reddit", "wallpapers").TrimStart('r', '/');
            string url = $"https://www.reddit.com/r/{Uri.EscapeDataString(activeSub)}/hot.json?limit=50";

            using var doc = await FetchJsonAsync(url, cancellationToken, r => r.Headers.Add("User-Agent", UserAgent)).ConfigureAwait(false);
            if (doc is null
                || !doc.RootElement.TryGetProperty("data", out var data)
                || !data.TryGetProperty("children", out var children)
                || children.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var candidates = CollectCandidates(children, activeSub);
            if (candidates.Count == 0)
            {
                return null;
            }

            var selected = candidates[Random.Shared.Next(candidates.Count)];
            return await DownloadAndRegisterAsync(
                selected.Url, "Reddit", $"Reddit (r/{activeSub})",
                selected.Title, selected.Author, selected.Permalink, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[RedditImageProvider] Error fetching from r/{_rawSubreddit}: {ex.Message}");
        }

        return null;
    }

    private static List<(string Url, string Title, string Author, string Permalink)> CollectCandidates(JsonElement children, string activeSub)
    {
        var candidates = new List<(string Url, string Title, string Author, string Permalink)>();
        foreach (var child in children.EnumerateArray())
        {
            if (!child.TryGetProperty("data", out var postData) || IsPortraitPost(postData))
            {
                continue;
            }

            var imgUrl = ReadString(postData, "url_overridden_by_dest");
            if (string.IsNullOrEmpty(imgUrl))
            {
                imgUrl = ReadString(postData, "url");
            }

            if (string.IsNullOrEmpty(imgUrl) || !IsDirectImageUrl(imgUrl) || BlacklistManager.Instance.IsBlacklisted(imgUrl))
            {
                continue;
            }

            string title = ReadString(postData, "title", $"r/{activeSub}");
            string author = postData.TryGetProperty("author", out var aProp) ? $"u/{aProp.GetString()?.Trim()}" : string.Empty;
            string permalink = postData.TryGetProperty("permalink", out var pProp) ? $"https://reddit.com{pProp.GetString()}" : string.Empty;

            candidates.Add((imgUrl, title, author, permalink));
        }

        return candidates;
    }

    private static bool IsPortraitPost(JsonElement postData)
    {
        if (!postData.TryGetProperty("preview", out var prevEl)
            || !prevEl.TryGetProperty("images", out var imgArr)
            || imgArr.GetArrayLength() == 0
            || !imgArr[0].TryGetProperty("source", out var srcEl)
            || !srcEl.TryGetProperty("width", out var wEl)
            || !srcEl.TryGetProperty("height", out var hEl))
        {
            return false;
        }

        return !IsLandscapeAspect(wEl.GetInt32(), hEl.GetInt32());
    }

    private static bool IsDirectImageUrl(string url)
    {
        var clean = url.Split('?')[0];
        return clean.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
            || clean.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
            || clean.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            || clean.EndsWith(".webp", StringComparison.OrdinalIgnoreCase);
    }
}
