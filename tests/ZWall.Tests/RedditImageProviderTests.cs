using Xunit;
using ZWall.Providers;

namespace ZWall.Tests;

public class RedditImageProviderTests
{
    [Theory]
    [InlineData("roomporn", "roomporn")]
    [InlineData("r/roomporn", "roomporn")]
    [InlineData("/r/RetroGaming/", "RetroGaming")]
    [InlineData("R/wallpapers", "wallpapers")]
    [InlineData(" EarthPorn ", "EarthPorn")]
    public void NormalizeSubreddit_StripsOnlyThePrefix(string input, string expected)
    {
        Assert.Equal(expected, RedditImageProvider.NormalizeSubreddit(input));
    }

    [Theory]
    [InlineData(false, "https://www.reddit.com/r/Earth%20Porn/hot.json?limit=50&raw_json=1")]
    [InlineData(true, "https://oauth.reddit.com/r/Earth%20Porn/hot?limit=50&raw_json=1")]
    public void BuildListingUrl_UsesOAuthHostOnlyWhenAuthenticated(bool authenticated, string expected)
    {
        Assert.Equal(expected, RedditImageProvider.BuildListingUrl("Earth Porn", authenticated));
    }
}
