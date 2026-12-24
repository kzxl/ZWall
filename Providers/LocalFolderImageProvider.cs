using System.IO;
using ZWall.Services;

namespace ZWall.Providers;

public class LocalFolderImageProvider : IImageProvider
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".webp"
    };

    private readonly string _folderPath;

    public LocalFolderImageProvider(string folderPath)
    {
        _folderPath = folderPath ?? string.Empty;
    }

    public Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<string?>(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(_folderPath) || !Directory.Exists(_folderPath))
        {
            return Task.FromResult<string?>(null);
        }

        var files = Directory.EnumerateFiles(_folderPath)
            .Where(f => SupportedExtensions.Contains(Path.GetExtension(f)))
            .Where(f => !BlacklistManager.Instance.IsBlacklisted(f))
            .ToList();

        if (files.Count == 0)
        {
            return Task.FromResult<string?>(null);
        }

        var randomFile = files[Random.Shared.Next(files.Count)];
        return Task.FromResult<string?>(randomFile);
    }
}
