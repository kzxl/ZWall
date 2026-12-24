using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace ZWall.Services;

public class BlacklistManager
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Lazy<BlacklistManager> _instance = new(() => new BlacklistManager());
    public static BlacklistManager Instance => _instance.Value;

    private readonly HashSet<string> _blacklisted = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();
    private readonly object _saveLock = new();
    private readonly string _filePath;

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _blacklisted.Count;
            }
        }
    }

    public BlacklistManager() : this(GetBlacklistFilePath())
    {
    }

    internal BlacklistManager(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
        Load();
    }

    public bool IsBlacklisted(string? pathOrUrl)
    {
        if (string.IsNullOrWhiteSpace(pathOrUrl)) return false;

        lock (_lock)
        {
            return _blacklisted.Contains(pathOrUrl.Trim()) ||
                   _blacklisted.Contains(Path.GetFileName(pathOrUrl));
        }
    }

    public void Add(string pathOrUrl)
    {
        if (string.IsNullOrWhiteSpace(pathOrUrl)) return;

        lock (_lock)
        {
            _blacklisted.Add(pathOrUrl.Trim());
            _blacklisted.Add(Path.GetFileName(pathOrUrl));
        }
        Save();
    }

    public void Clear()
    {
        lock (_lock)
        {
            _blacklisted.Clear();
        }
        Save();
    }

    private void Load()
    {
        if (!File.Exists(_filePath)) return;

        try
        {
            var json = File.ReadAllText(_filePath);
            var list = JsonSerializer.Deserialize<List<string>>(json);
            if (list == null) return;

            lock (_lock)
            {
                _blacklisted.Clear();
                foreach (var item in list)
                {
                    _blacklisted.Add(item);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[BlacklistManager] Failed to load blacklist '{_filePath}': {ex.Message}");
        }
    }

    private void Save()
    {
        try
        {
            List<string> snapshot;
            lock (_lock)
            {
                snapshot = [.. _blacklisted];
            }

            var json = JsonSerializer.Serialize(snapshot, JsonOptions);

            lock (_saveLock)
            {
                var dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var tempPath = _filePath + ".tmp";
                File.WriteAllText(tempPath, json);
                File.Move(tempPath, _filePath, overwrite: true);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[BlacklistManager] Failed to save blacklist '{_filePath}': {ex.Message}");
        }
    }

    private static string GetBlacklistFilePath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZWall", "blacklist.json");
    }
}
