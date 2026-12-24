using Xunit;
using ZWall.Services;

namespace ZWall.Tests;

public class WallpaperHistoryManagerTests
{
    [Fact]
    public void Push_DeduplicatesConsecutiveAndTracksNavigation()
    {
        var history = new WallpaperHistoryManager();

        history.Push("a.jpg");
        history.Push("A.JPG");
        history.Push("b.jpg");

        Assert.Equal("b.jpg", history.Current);
        Assert.True(history.CanGoBack);
        Assert.False(history.CanGoForward);

        Assert.Equal("a.jpg", history.GetPrevious());
        Assert.False(history.CanGoBack);
        Assert.True(history.CanGoForward);
        Assert.Equal("b.jpg", history.GetForward());
    }

    [Fact]
    public void Push_Over30Items_CapsHistoryLength()
    {
        var history = new WallpaperHistoryManager();
        for (int i = 0; i < 35; i++)
        {
            history.Push($"img_{i}.jpg");
        }

        int backSteps = 0;
        while (history.GetPrevious() != null)
        {
            backSteps++;
        }

        Assert.Equal(29, backSteps);
        Assert.Equal("img_5.jpg", history.Current);
    }

    [Fact]
    public void Remove_CurrentEntry_ClampsIndexSafely()
    {
        var history = new WallpaperHistoryManager();
        history.Push("one.jpg");
        history.Push("two.jpg");

        history.Remove("two.jpg");

        Assert.Equal("one.jpg", history.Current);
        Assert.False(history.CanGoBack);
    }
}
