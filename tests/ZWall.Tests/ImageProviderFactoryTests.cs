using Xunit;
using ZWall.Models;
using ZWall.Providers;

namespace ZWall.Tests;

public class ImageProviderFactoryTests
{
    [Theory]
    [InlineData("Pexels", typeof(PexelsImageProvider))]
    [InlineData("wallhaven", typeof(WallhavenImageProvider))]
    [InlineData("BingDaily", typeof(BingDailyImageProvider))]
    [InlineData("bing", typeof(BingDailyImageProvider))]
    [InlineData("Reddit", typeof(RedditImageProvider))]
    [InlineData("Nasa", typeof(NasaApodImageProvider))]
    [InlineData("apod", typeof(NasaApodImageProvider))]
    [InlineData("Unsplash", typeof(UnsplashImageProvider))]
    [InlineData("Local", typeof(LocalFolderImageProvider))]
    [InlineData("UnknownSource", typeof(LocalFolderImageProvider))]
    public void CreateProvider_MapsTypeToExpectedImplementation(string type, Type expectedType)
    {
        var config = new ProviderConfig { Type = type };

        var provider = ImageProviderFactory.Instance.CreateProvider(config);

        Assert.IsType(expectedType, provider);
    }
}
