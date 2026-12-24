using Xunit;
using ZWall.Models;

namespace ZWall.Tests;

public class AppSettingsTests
{
    private static AppSettings CreateSettings() => new()
    {
        Monitors =
        [
            new MonitorConfig { FriendlyName = "empty" },
            new MonitorConfig { MonitorId = "id-1", DeviceName = "dev-1", FriendlyName = "first" },
            new MonitorConfig { MonitorId = "id-2", DeviceName = "dev-1", FriendlyName = "second" },
            new MonitorConfig { DeviceName = "dev-legacy", FriendlyName = "legacy" }
        ]
    };

    [Theory]
    [InlineData("id-2", null, "second")]
    [InlineData("id-2", "dev-1", "second")]
    [InlineData(null, "dev-1", "first")]
    [InlineData("id-3", "dev-legacy", "legacy")]
    public void FindMonitorConfig_PrefersIdAndFallsBackToDeviceName(string? monitorId, string? deviceName, string expected)
    {
        Assert.Equal(expected, CreateSettings().FindMonitorConfig(monitorId, deviceName)?.FriendlyName);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData(null, null)]
    [InlineData("id-9", "dev-9")]
    [InlineData("id-3", "dev-1")]
    public void FindMonitorConfig_NeverMatchesEmptyOrUnknownKeys(string? monitorId, string? deviceName)
    {
        Assert.Null(CreateSettings().FindMonitorConfig(monitorId, deviceName));
    }
}
