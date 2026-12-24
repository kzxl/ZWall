using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Providers;

public class RedditImageProvider : BaseHttpImageProvider
{
    private const string UserAgent = "windows:ZWall:2.0 (by /u/kzxl)";
    private const string TokenUrl = "https://www.reddit.com/api/v1/access_token";
    private const string InstalledClientGrant = "https://oauth.reddit.com/grants/installed_client";

    private static readonly SemaphoreSlim TokenLock = new(1, 1);
    private static readonly Dictionary<string, (string Token, DateTimeOffset ExpiresAt)> TokenCache = new();

    private readonly string _rawSubreddit;
    private readonly string _clientId;
    private readonly TopicSelectionMode _topicMode;

    public RedditImageProvider(string? subreddit, string? clientId = null, TopicSelectionMode topicMode = TopicSelectionMode.Random)
    {
        _rawSubreddit = string.IsNullOrWhiteSpace(subreddit) ? "wallpapers" : subreddit.Trim();
        _clientId = clientId?.Trim() ?? string.Empty;
        _topicMode = topicMode;
    }

    public override async Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var activeSub = NormalizeSubreddit(TopicResolver.ResolveTopic(_rawSubreddit, _topicMode, "Reddit", "wallpapers"));
            var token = string.IsNullOrEmpty(_clientId) ? null : await GetAccessTokenAsync(_clientId, cancellationToken).ConfigureAwait(false);
            string url = BuildListingUrl(activeSub, authenticated: token != null);

            using var doc = await FetchJsonAsync(url, cancellationToken, r =>
            {
                r.Headers.Add("User-Agent", UserAgent);
                if (token != null)
                {
                    r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }
            }).ConfigureAwait(false);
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

    /// <summary>Anonymous requests to www.reddit.com are often blocked (403); OAuth requests go to oauth.reddit.com.</summary>
    internal static string BuildListingUrl(string subreddit, bool authenticated)
    {
        var host = authenticated ? "https://oauth.reddit.com" : "https://www.reddit.com";
        var suffix = authenticated ? string.Empty : ".json";
        return $"{host}/r/{Uri.EscapeDataString(subreddit)}/hot{suffix}?limit=50&raw_json=1";
    }

    /// <summary>Gets an application-only token for an "installed app" client ID, cached until shortly before it expires.</summary>
    private static async Task<string?> GetAccessTokenAsync(string clientId, CancellationToken cancellationToken)
    {
        await TokenLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (TokenCache.TryGetValue(clientId, out var cached) && cached.ExpiresAt > DateTimeOffset.UtcNow)
            {
                return cached.Token;
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, TokenUrl)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = InstalledClientGrant,
                    ["device_id"] = "DO_NOT_TRACK_THIS_DEVICE"
                })
            };
            request.Headers.Add("User-Agent", UserAgent);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.ASCII.GetBytes($"{clientId}:")));

            using var response = await SharedHttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                System.Diagnostics.Debug.WriteLine($"[RedditImageProvider] Token request failed: {(int)response.StatusCode}");
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            var token = ReadString(doc.RootElement, "access_token");
            if (string.IsNullOrEmpty(token))
            {
                return null;
            }

            var lifetime = doc.RootElement.TryGetProperty("expires_in", out var exp) && exp.TryGetInt32(out var seconds) ? seconds : 3600;
            TokenCache[clientId] = (token, DateTimeOffset.UtcNow.AddSeconds(Math.Max(60, lifetime - 60)));
            return token;
        }
        finally
        {
            TokenLock.Release();
        }
    }

    /// <summary>Strips an optional "/r/" or "r/" prefix without touching names that start with 'r'.</summary>
    internal static string NormalizeSubreddit(string subreddit)
    {
        var name = subreddit.Trim().TrimStart('/');
        if (name.StartsWith("r/", StringComparison.OrdinalIgnoreCase))
        {
            name = name[2..];
        }
        return name.Trim('/');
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
