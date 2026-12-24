using Xunit;
using ZWall.Providers;

namespace ZWall.Tests;

public class WallhavenImageProviderTests
{
    [Fact]
    public void BuildSearchUrl_AcceptsAnyWidescreenSizeFromFullHd()
    {
        var url = WallhavenImageProvider.BuildSearchUrl("WLOP", string.Empty);

        Assert.Contains("q=WLOP&", url);
        Assert.Contains("atleast=1920x1080", url);
        Assert.Contains("ratios=16x9,16x10", url);
        Assert.Contains("purity=100", url);
        Assert.DoesNotContain("resolutions=", url);
        Assert.DoesNotContain("apikey=", url);
    }

    [Fact]
    public void BuildSearchUrl_EscapesTopicAndApiKey()
    {
        var url = WallhavenImageProvider.BuildSearchUrl("fantasy girl&purity=111", "a b");

        Assert.Contains("q=fantasy%20girl%26purity%3D111&", url);
        Assert.EndsWith("&apikey=a%20b", url);
    }
}
