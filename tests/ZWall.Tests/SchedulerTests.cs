using Xunit;
using ZWall.Models;
using ZWall.Providers;
using ZWall.Services;

namespace ZWall.Tests;

public class SchedulerTests
{
    private sealed class FakeProviderFactory(IImageProvider provider) : IImageProviderFactory
    {
        public IImageProvider CreateProvider(ProviderConfig config) => provider;
    }

    private sealed class StubProvider(Func<CancellationToken, Task<string?>> handler) : IImageProvider
    {
        public Task<string?> GetNextImagePathAsync(CancellationToken cancellationToken = default) => handler(cancellationToken);
    }

    [Fact]
    public void TogglePause_RaisesEventAndClearsRemainingTime()
    {
        var settings = new AppSettings { IntervalMinutes = 10 };
        using var scheduler = new Scheduler(settings, new FakeProviderFactory(new StubProvider(_ => Task.FromResult<string?>(null))));

        bool? observed = null;
        scheduler.OnPauseStateChanged += state => observed = state;

        scheduler.TogglePause();

        Assert.True(scheduler.IsPaused);
        Assert.True(observed);
        Assert.Equal(TimeSpan.Zero, scheduler.GetRemainingTime());

        scheduler.TogglePause();
        Assert.False(scheduler.IsPaused);
        Assert.False(observed);
    }

    [Fact]
    public async Task FetchSampleImageAsync_PropagatesCancellationToken()
    {
        var provider = new StubProvider(ct =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult<string?>("sample.jpg");
        });
        using var scheduler = new Scheduler(new AppSettings(), new FakeProviderFactory(provider));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            scheduler.FetchSampleImageAsync(new ProviderConfig(), cts.Token));
    }

    [Fact]
    public async Task ChangeWallpaperAsync_WithCancelledToken_ReturnsFalseCleanly()
    {
        var provider = new StubProvider(ct =>
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult<string?>("sample.jpg");
        });
        using var scheduler = new Scheduler(new AppSettings(), new FakeProviderFactory(provider));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await scheduler.ChangeWallpaperAsync(cts.Token);

        Assert.False(result);
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        var scheduler = new Scheduler(new AppSettings(), new FakeProviderFactory(new StubProvider(_ => Task.FromResult<string?>(null))));

        scheduler.Dispose();
        scheduler.Dispose();
    }
}
