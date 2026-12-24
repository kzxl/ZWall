using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Timers;
using ZWall.Models;
using ZWall.Providers;

namespace ZWall.Services;

public class Scheduler : IDisposable
{
    private const int BootDelayMilliseconds = 8000;
    private static readonly TimeSpan PerMonitorFetchTimeout = TimeSpan.FromSeconds(30);

    private System.Timers.Timer? _timer;
    private AppSettings _settings;
    private CancellationTokenSource? _cts;
    private CancellationTokenSource? _lifecycleCts;
    private readonly SemaphoreSlim _wallpaperLock = new(1, 1);
    private bool _disposed;
    private bool _isFirstRun = true;

    public bool IsPaused { get; private set; }
    public DateTime NextChangeTime { get; private set; } = DateTime.Now;
    public WallpaperHistoryManager History { get; } = new();
    public ConcurrentDictionary<string, string> CurrentWallpapers { get; } = new();

    public event Action<string>? OnError;
    public event Action? OnWallpaperChanged;
    public event Action<bool>? OnPauseStateChanged;

    private readonly IImageProviderFactory _providerFactory;

    public Scheduler(AppSettings settings, IImageProviderFactory? providerFactory = null)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _providerFactory = providerFactory ?? ImageProviderFactory.Instance;
    }

    public TimeSpan GetRemainingTime()
    {
        if (IsPaused || _timer == null) return TimeSpan.Zero;
        var remaining = NextChangeTime - DateTime.Now;
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    public async Task<string?> FetchSampleImageAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        var provider = ResolveProvider(config);
        return await provider.GetNextImagePathAsync(cancellationToken).ConfigureAwait(false);
    }

    public void UpdateSettings(AppSettings newSettings)
    {
        _settings = newSettings ?? throw new ArgumentNullException(nameof(newSettings));

        if (_timer != null)
        {
            _timer.Interval = Math.Max(1, _settings.IntervalMinutes) * 60 * 1000.0;
            NextChangeTime = DateTime.Now.AddMinutes(Math.Max(1, _settings.IntervalMinutes));
        }

        WallpaperManager.SetPosition(_settings.Scale);
    }

    public void TogglePause()
    {
        IsPaused = !IsPaused;
        if (IsPaused)
        {
            _timer?.Stop();
        }
        else
        {
            _timer?.Start();
            NextChangeTime = DateTime.Now.AddMinutes(Math.Max(1, _settings.IntervalMinutes));
        }
        OnPauseStateChanged?.Invoke(IsPaused);
    }

    public static IImageProvider CreateProvider(ProviderConfig config) => ImageProviderFactory.Instance.CreateProvider(config);
    public IImageProvider ResolveProvider(ProviderConfig config) => _providerFactory.CreateProvider(config);

    public void Start(bool isBootDelayed = false)
    {
        Stop();
        IsPaused = false;

        var lifecycleCts = new CancellationTokenSource();
        _lifecycleCts = lifecycleCts;
        var lifecycleToken = lifecycleCts.Token;

        WallpaperManager.SetPosition(_settings.Scale);

        bool applyBootDelay = isBootDelayed && _isFirstRun;
        if (applyBootDelay)
        {
            _isFirstRun = false;
        }
        _ = Task.Run(() => RunInitialChangeAsync(applyBootDelay, lifecycleToken));

        var intervalMs = Math.Max(1, _settings.IntervalMinutes) * 60 * 1000.0;
        NextChangeTime = DateTime.Now.AddMinutes(Math.Max(1, _settings.IntervalMinutes));
        _timer = new System.Timers.Timer(intervalMs);
        _timer.Elapsed += OnTimerElapsed;
        _timer.AutoReset = true;
        _timer.Start();
    }

    public void Stop()
    {
        var lifecycleCts = Interlocked.Exchange(ref _lifecycleCts, null);
        CancelAndDispose(lifecycleCts);

        var operationCts = Interlocked.Exchange(ref _cts, null);
        CancelAndDispose(operationCts);

        if (_timer != null)
        {
            _timer.Elapsed -= OnTimerElapsed;
            _timer.Stop();
            _timer.Dispose();
            _timer = null;
        }
    }

    public async Task<bool> ChangeWallpaperAsync(CancellationToken cancellationToken = default)
    {
        if (!await TryEnterLockAsync(cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        try
        {
            var operationCts = new CancellationTokenSource();
            CancelAndDispose(Interlocked.Exchange(ref _cts, operationCts));

            using var linkedCts = CreateLinkedSource(cancellationToken, operationCts.Token);
            var token = linkedCts.Token;

            WallpaperManager.SetPosition(_settings.Scale);

            bool anySuccess = _settings.Mode == WallpaperMode.PerMonitor
                ? await ApplyPerMonitorAsync(token).ConfigureAwait(false)
                : await ApplyGlobalAsync(token).ConfigureAwait(false);

            if (anySuccess)
            {
                NextChangeTime = DateTime.Now.AddMinutes(Math.Max(1, _settings.IntervalMinutes));
                OnWallpaperChanged?.Invoke();
            }

            return anySuccess;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Scheduler] Error during wallpaper change: {ex.Message}");
            OnError?.Invoke(ex.Message);
            return false;
        }
        finally
        {
            ReleaseLock();
        }
    }

    public Task PreviousWallpaperAsync()
    {
        var prevImage = History.GetPrevious();
        if (!string.IsNullOrEmpty(prevImage) && File.Exists(prevImage))
        {
            WallpaperManager.SetPosition(_settings.Scale);
            WallpaperManager.SetWallpaper(null, prevImage);
            CurrentWallpapers["global"] = prevImage;
            OnWallpaperChanged?.Invoke();
        }
        return Task.CompletedTask;
    }

    public async Task BlacklistCurrentAsync(CancellationToken cancellationToken = default)
    {
        var currentImg = GetCurrentActiveWallpaperPath();
        if (!string.IsNullOrEmpty(currentImg))
        {
            BlacklistManager.Instance.Add(currentImg);
            History.Remove(currentImg);
        }
        await ChangeWallpaperAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> ChangeWallpaperForMonitorAsync(string monitorId, CancellationToken cancellationToken = default)
    {
        if (!await TryEnterLockAsync(cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        try
        {
            var monitors = WallpaperManager.GetMonitors();
            var monitor = monitors.FirstOrDefault(m =>
                (!string.IsNullOrEmpty(m.MonitorId) && m.MonitorId == monitorId) ||
                (!string.IsNullOrEmpty(m.DeviceName) && m.DeviceName == monitorId));

            if (monitor == null) return false;

            WallpaperManager.SetPosition(_settings.Scale);

            using var linkedCts = CreateLinkedSource(cancellationToken, CancellationToken.None);
            linkedCts.CancelAfter(PerMonitorFetchTimeout);
            var token = linkedCts.Token;

            var provider = ResolveProvider(ResolveSourceConfig(monitor));
            var usedPaths = new HashSet<string>(CurrentWallpapers.Values.Where(p => !string.IsNullOrEmpty(p)), StringComparer.OrdinalIgnoreCase);

            var imgPath = await FetchDistinctImageAsync(provider, usedPaths, token).ConfigureAwait(false);
            if (string.IsNullOrEmpty(imgPath) || token.IsCancellationRequested)
            {
                return false;
            }

            if (!ApplyWallpaper(monitor.MonitorId, imgPath))
            {
                return false;
            }

            CurrentWallpapers[monitor.MonitorId] = imgPath;
            History.Push(imgPath);
            OnWallpaperChanged?.Invoke();
            return true;
        }
        finally
        {
            ReleaseLock();
        }
    }

    public async Task ChangeWallpaperForMonitorAsync(uint monitorIndex, CancellationToken cancellationToken = default)
    {
        var monitors = WallpaperManager.GetMonitors();
        if (monitorIndex < monitors.Count)
        {
            await ChangeWallpaperForMonitorAsync(monitors[(int)monitorIndex].MonitorId, cancellationToken).ConfigureAwait(false);
        }
    }

    public string? GetCurrentActiveWallpaperPath()
    {
        if (CurrentWallpapers.TryGetValue("global", out var globalPath) && !string.IsNullOrEmpty(globalPath))
        {
            return globalPath;
        }

        if (!CurrentWallpapers.IsEmpty)
        {
            return CurrentWallpapers.Values.FirstOrDefault(p => !string.IsNullOrEmpty(p));
        }

        return History.Current;
    }

    public void ClearWallpaper()
    {
        WallpaperManager.SetWallpaper(null, string.Empty);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        Stop();
        _wallpaperLock.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task<bool> ApplyPerMonitorAsync(CancellationToken token)
    {
        bool anySuccess = false;
        var usedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var monitor in WallpaperManager.GetMonitors())
        {
            if (token.IsCancellationRequested) break;

            var provider = ResolveProvider(ResolveSourceConfig(monitor));
            var imgPath = await FetchDistinctImageAsync(provider, usedPaths, token).ConfigureAwait(false);

            if (string.IsNullOrEmpty(imgPath) || token.IsCancellationRequested) continue;

            usedPaths.Add(imgPath);
            if (ApplyWallpaper(monitor.MonitorId, imgPath))
            {
                CurrentWallpapers[monitor.MonitorId] = imgPath;
                History.Push(imgPath);
                anySuccess = true;
            }
        }

        return anySuccess;
    }

    private async Task<bool> ApplyGlobalAsync(CancellationToken token)
    {
        var provider = ResolveProvider(_settings.GlobalSource);
        var imagePath = await provider.GetNextImagePathAsync(token).ConfigureAwait(false);

        if (string.IsNullOrEmpty(imagePath) || token.IsCancellationRequested)
        {
            if (!token.IsCancellationRequested)
            {
                OnError?.Invoke("Không thể tải ảnh từ nguồn đã chọn. Vui lòng kiểm tra lại cấu hình hoặc kết nối mạng.");
            }
            return false;
        }

        if (!ApplyWallpaper(null, imagePath))
        {
            return false;
        }

        CurrentWallpapers["global"] = imagePath;
        History.Push(imagePath);
        return true;
    }

    private static async Task<string?> FetchDistinctImageAsync(IImageProvider provider, HashSet<string> usedPaths, CancellationToken token)
    {
        string? imgPath = null;
        for (int retry = 0; retry < 3; retry++)
        {
            var candidate = await provider.GetNextImagePathAsync(token).ConfigureAwait(false);
            if (string.IsNullOrEmpty(candidate)) continue;

            imgPath = candidate;
            if (!usedPaths.Contains(candidate)) break;
        }
        return imgPath;
    }

    private bool ApplyWallpaper(string? monitorId, string imagePath)
    {
        string applied = imagePath;
        if (_settings.ShowWallpaperInfoOnDesktop)
        {
            var meta = WallpaperMetadataManager.Instance.GetMetadata(imagePath);
            if (meta != null)
            {
                applied = WallpaperWatermarkService.CreateWatermarkedWallpaper(imagePath, meta);
            }
        }
        return WallpaperManager.SetWallpaper(monitorId, applied);
    }

    private ProviderConfig ResolveSourceConfig(MonitorInfoItem monitor)
    {
        var monConfig = _settings.Monitors.FirstOrDefault(m =>
            (!string.IsNullOrEmpty(m.MonitorId) && m.MonitorId == monitor.MonitorId) ||
            (!string.IsNullOrEmpty(m.DeviceName) && m.DeviceName == monitor.DeviceName));

        return monConfig?.Source != null && !string.Equals(monConfig.Source.Type, "UseGlobal", StringComparison.OrdinalIgnoreCase)
            ? monConfig.Source
            : _settings.GlobalSource;
    }

    private async Task RunInitialChangeAsync(bool applyBootDelay, CancellationToken lifecycleToken)
    {
        try
        {
            if (applyBootDelay)
            {
                await Task.Delay(BootDelayMilliseconds, lifecycleToken).ConfigureAwait(false);
            }

            await ChangeWallpaperAsync(lifecycleToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            Debug.WriteLine("[Scheduler] Initial wallpaper change cancelled.");
        }
        catch (Exception ex)
        {
            ReportBackgroundError(ex);
        }
    }

    private void OnTimerElapsed(object? sender, ElapsedEventArgs e)
    {
        if (IsPaused) return;

        try
        {
            _ = FireAndForgetTimerTick();
        }
        catch (Exception ex)
        {
            ReportBackgroundError(ex);
        }
    }

    private async Task FireAndForgetTimerTick()
    {
        try
        {
            await ChangeWallpaperAsync(GetLifecycleToken()).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            Debug.WriteLine("[Scheduler] Timer tick cancelled.");
        }
        catch (Exception ex)
        {
            ReportBackgroundError(ex);
        }
    }

    private void ReportBackgroundError(Exception ex)
    {
        Debug.WriteLine($"[Scheduler] Background wallpaper change failed: {ex}");
        try
        {
            OnError?.Invoke(ex.Message);
        }
        catch (Exception handlerEx)
        {
            Debug.WriteLine($"[Scheduler] OnError handler threw: {handlerEx.Message}");
        }
    }

    private CancellationTokenSource CreateLinkedSource(CancellationToken external, CancellationToken operation)
    {
        return CancellationTokenSource.CreateLinkedTokenSource(external, GetLifecycleToken(), operation);
    }

    private CancellationToken GetLifecycleToken()
    {
        var lifecycleCts = _lifecycleCts;
        if (lifecycleCts == null) return CancellationToken.None;

        try
        {
            return lifecycleCts.Token;
        }
        catch (ObjectDisposedException)
        {
            return new CancellationToken(canceled: true);
        }
    }

    private async Task<bool> TryEnterLockAsync(CancellationToken cancellationToken)
    {
        if (_disposed) return false;

        try
        {
            return await _wallpaperLock.WaitAsync(0, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    private void ReleaseLock()
    {
        try
        {
            _wallpaperLock.Release();
        }
        catch (ObjectDisposedException)
        {
            Debug.WriteLine("[Scheduler] Wallpaper lock released after dispose.");
        }
    }

    private static void CancelAndDispose(CancellationTokenSource? cts)
    {
        if (cts == null) return;

        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            Debug.WriteLine("[Scheduler] CancellationTokenSource already disposed.");
        }
        cts.Dispose();
    }
}
