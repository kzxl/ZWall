using System.Text.Json;
using Xunit;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Tests;

public class SecretProtectorTests
{
    [Fact]
    public void Protect_RoundTripsAndHidesPlainText()
    {
        var stored = SecretProtector.Protect("my-secret-key");

        Assert.StartsWith(SecretProtector.Prefix, stored);
        Assert.DoesNotContain("my-secret-key", stored);
        Assert.Equal("my-secret-key", SecretProtector.Unprotect(stored));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("legacy-plain-key", "legacy-plain-key")]
    [InlineData("dpapi:not-base64!", "")]
    [InlineData("dpapi:AAAA", "")]
    public void Unprotect_HandlesEmptyLegacyAndCorruptValues(string? stored, string expected)
    {
        Assert.Equal(expected, SecretProtector.Unprotect(stored));
    }

    [Fact]
    public void ProviderConfig_SerializesKeysEncryptedAndReadsLegacyPlainKeys()
    {
        var config = new ProviderConfig { PexelsApiKey = "pexels-123", RedditClientId = "reddit-456", UnsplashApiKey = "" };

        var json = JsonSerializer.Serialize(config);
        Assert.DoesNotContain("pexels-123", json);
        Assert.DoesNotContain("reddit-456", json);

        var restored = JsonSerializer.Deserialize<ProviderConfig>(json)!;
        Assert.Equal("pexels-123", restored.PexelsApiKey);
        Assert.Equal("reddit-456", restored.RedditClientId);
        Assert.Equal(string.Empty, restored.UnsplashApiKey);

        var legacy = JsonSerializer.Deserialize<ProviderConfig>("{\"PexelsApiKey\":\"plain-key\"}")!;
        Assert.Equal("plain-key", legacy.PexelsApiKey);
    }

    [Fact]
    public void AppSettings_DoesNotWriteLegacyTopLevelKey()
    {
        var settings = new AppSettings();
        settings.GlobalSource.PexelsApiKey = "pexels-123";

        var json = JsonSerializer.Serialize(settings);

        Assert.DoesNotContain("pexels-123", json);
        using var doc = JsonDocument.Parse(json);
        Assert.False(doc.RootElement.TryGetProperty("PexelsApiKey", out _));
    }

    [Fact]
    public void IsRevokedPexelsKey_IgnoresOtherKeys()
    {
        Assert.False(AppSettings.IsRevokedPexelsKey("some-user-key"));
        Assert.False(AppSettings.IsRevokedPexelsKey(""));
        Assert.False(AppSettings.IsRevokedPexelsKey(null));
    }
}
