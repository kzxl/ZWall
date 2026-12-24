using Xunit;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Tests;

public class TopicResolverTests
{
    [Fact]
    public void ParseTopics_SplitsDeduplicatesAndTrims()
    {
        var result = TopicResolver.ParseTopics(" nature ; cyberpunk | NATURE , , space ");

        Assert.Equal(["nature", "cyberpunk", "space"], result);
    }

    [Fact]
    public void ResolveTopic_EmptyInput_ReturnsFallback()
    {
        var result = TopicResolver.ResolveTopic("  ", TopicSelectionMode.Random, "test-empty", "ocean");

        Assert.Equal("ocean", result);
    }

    [Fact]
    public void ResolveTopic_Sequential_WrapsAroundDeterministically()
    {
        var scope = $"seq-{Guid.NewGuid():N}";
        var first = TopicResolver.ResolveTopic("a, b, c", TopicSelectionMode.Sequential, scope);
        var second = TopicResolver.ResolveTopic("a, b, c", TopicSelectionMode.Sequential, scope);
        var third = TopicResolver.ResolveTopic("a, b, c", TopicSelectionMode.Sequential, scope);
        var fourth = TopicResolver.ResolveTopic("a, b, c", TopicSelectionMode.Sequential, scope);

        Assert.Equal("a", first);
        Assert.Equal("b", second);
        Assert.Equal("c", third);
        Assert.Equal("a", fourth);
    }

    [Fact]
    public void ToggleTopic_AddsAndRemovesCaseInsensitively()
    {
        var added = TopicResolver.ToggleTopic("nature, space", "Cyberpunk");
        Assert.Equal("nature, space, Cyberpunk", added);

        var removed = TopicResolver.ToggleTopic(added, "SPACE");
        Assert.Equal("nature, Cyberpunk", removed);
    }
}
