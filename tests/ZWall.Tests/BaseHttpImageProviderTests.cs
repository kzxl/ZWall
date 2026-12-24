using Xunit;
using ZWall.Providers;

namespace ZWall.Tests;

public class BaseHttpImageProviderTests
{
    [Theory]
    [InlineData(1920, 1080, true)]
    [InlineData(3840, 2160, true)]
    [InlineData(1150, 1000, true)]
    [InlineData(1149, 1000, false)]
    [InlineData(1000, 1000, false)]
    [InlineData(1080, 1920, false)]
    [InlineData(0, 0, false)]
    public void IsLandscapeAspect_ValidatesRatioBoundaries(int width, int height, bool expected)
    {
        Assert.Equal(expected, BaseHttpImageProvider.IsLandscapeAspect(width, height));
    }
}
