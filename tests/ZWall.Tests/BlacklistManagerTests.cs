using System.IO;
using Xunit;
using ZWall.Services;

namespace ZWall.Tests;

public class BlacklistManagerTests : IDisposable
{
    private readonly string _tempFile;

    public BlacklistManagerTests()
    {
        _tempFile = Path.Combine(Path.GetTempPath(), $"zwall_bl_{Guid.NewGuid():N}.json");
    }

    [Fact]
    public void Add_MatchesFullPathAndFilename_AndPersistsAcrossReload()
    {
        var manager = new BlacklistManager(_tempFile);
        manager.Add(@"C:\Pictures\sunset_4k.jpg");

        Assert.True(manager.IsBlacklisted(@"C:\Pictures\sunset_4k.jpg"));
        Assert.True(manager.IsBlacklisted(@"D:\Other\SUNSET_4K.JPG"));
        Assert.False(manager.IsBlacklisted(@"C:\Pictures\ocean.jpg"));

        var reloaded = new BlacklistManager(_tempFile);
        Assert.True(reloaded.IsBlacklisted(@"C:\Pictures\sunset_4k.jpg"));

        reloaded.Clear();
        Assert.Equal(0, reloaded.Count);
        Assert.False(new BlacklistManager(_tempFile).IsBlacklisted(@"C:\Pictures\sunset_4k.jpg"));
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_tempFile))
            {
                File.Delete(_tempFile);
            }
            var tmp = _tempFile + ".tmp";
            if (File.Exists(tmp))
            {
                File.Delete(tmp);
            }
        }
        catch { }
    }
}
