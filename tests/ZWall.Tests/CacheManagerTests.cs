using System.IO;
using Xunit;
using ZWall.Models;
using ZWall.Services;

namespace ZWall.Tests;

public class CacheManagerTests : IDisposable
{
    private readonly string _tempDir;

    public CacheManagerTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"ZWallTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void EnforceRollingLimit_DeletesOldestAndPreservesExcluded()
    {
        var oldest = CreateTempImage("oldest.jpg", DateTime.UtcNow.AddMinutes(-30));
        var middle = CreateTempImage("middle.jpg", DateTime.UtcNow.AddMinutes(-20));
        var newest = CreateTempImage("newest.jpg", DateTime.UtcNow.AddMinutes(-10));

        CacheManager.EnforceRollingLimit(_tempDir, maxFiles: 2, excludeFiles: [oldest]);

        Assert.True(File.Exists(oldest));
        Assert.False(File.Exists(middle));
        Assert.True(File.Exists(newest));
    }

    [Fact]
    public void SaveToFavorites_SanitizesInvalidFilenameCharacters()
    {
        var source = CreateTempImage("src.jpg", DateTime.UtcNow);
        var favDir = Path.Combine(_tempDir, "Favorites");
        var meta = new WallpaperMetadata
        {
            Title = "Sunset: Over/Lake?*",
            Author = "Jane|Doe",
            Provider = "Pexels"
        };

        var savedPath = CacheManager.SaveToFavorites(source, meta, favDir);

        Assert.NotNull(savedPath);
        Assert.True(File.Exists(savedPath));
        Assert.DoesNotContain(":", Path.GetFileName(savedPath));
        Assert.DoesNotContain("?", Path.GetFileName(savedPath));
        Assert.DoesNotContain("|", Path.GetFileName(savedPath));
    }

    [Fact]
    public void GetCacheStats_DoesNotThrow()
    {
        var stats = CacheManager.GetCacheStats();

        Assert.True(stats.FileCount >= 0);
        Assert.True(stats.TotalBytes >= 0);
    }

    private string CreateTempImage(string name, DateTime lastWriteUtc)
    {
        var path = Path.Combine(_tempDir, name);
        File.WriteAllBytes(path, [0xFF, 0xD8, 0xFF, 0xD9]);
        File.SetLastWriteTimeUtc(path, lastWriteUtc);
        return path;
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch { }
    }
}
