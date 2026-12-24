using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ZWall.Models;
using Microsoft.Win32;

namespace ZWall.Services;

public class MonitorInfoItem
{
    public uint Index { get; set; }
    public string MonitorId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string FriendlyName { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
    public int Left { get; set; }
    public int Top { get; set; }
    public int Right { get; set; }
    public int Bottom { get; set; }
    public bool IsPrimary { get; set; }
    public string CurrentWallpaper { get; set; } = string.Empty;
}

public static class WallpaperManager
{
    private const int SPI_SETDESKWALLPAPER = 0x0014;
    private const int SPIF_UPDATEINIFILE = 0x01;
    private const int SPIF_SENDCHANGE = 0x02;

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [ComImport]
    [Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitorID, [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitorID);
        void GetMonitorDevicePathAt(uint monitorIndex, [MarshalAs(UnmanagedType.LPWStr)] out string monitorID);
        [return: MarshalAs(UnmanagedType.U4)]
        uint GetMonitorDevicePathCount();
        [return: MarshalAs(UnmanagedType.Struct)]
        RECT GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorID);
        void SetBackgroundColor([MarshalAs(UnmanagedType.U4)] uint color);
        [return: MarshalAs(UnmanagedType.U4)]
        uint GetBackgroundColor();
        void SetPosition([MarshalAs(UnmanagedType.I4)] int position);
        [return: MarshalAs(UnmanagedType.I4)]
        int GetPosition();
        void SetSlideshow([MarshalAs(UnmanagedType.Interface)] object items);
        [return: MarshalAs(UnmanagedType.Interface)]
        object GetSlideshow();
        void SetSlideshowOptions(int options, uint slideshowTick);
        void GetSlideshowOptions(out int options, out uint slideshowTick);
        void AdvanceSlideshow([MarshalAs(UnmanagedType.LPWStr)] string monitorID, int direction);
        [return: MarshalAs(UnmanagedType.I4)]
        int GetStatus();
        bool Enable();
    }

    [ComImport]
    [Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")]
    private class DesktopWallpaper
    {
    }

    private static T WithDesktopWallpaper<T>(Func<IDesktopWallpaper, T> action)
    {
        var desktopWallpaper = (IDesktopWallpaper)new DesktopWallpaper();
        try
        {
            return action(desktopWallpaper);
        }
        finally
        {
            Marshal.FinalReleaseComObject(desktopWallpaper);
        }
    }

    public static List<MonitorInfoItem> GetMonitors()
    {
        try
        {
            return WithDesktopWallpaper(EnumerateMonitors);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WallpaperManager] Error getting monitors via COM: {ex.Message}");
            return EnumerateScreensFallback();
        }
    }

    private static List<MonitorInfoItem> EnumerateMonitors(IDesktopWallpaper desktopWallpaper)
    {
        var list = new List<MonitorInfoItem>();
        uint count = desktopWallpaper.GetMonitorDevicePathCount();
        var allScreens = Screen.AllScreens;

        for (uint i = 0; i < count; i++)
        {
            desktopWallpaper.GetMonitorDevicePathAt(i, out var monitorId);
            var rect = desktopWallpaper.GetMonitorRECT(monitorId);
            int w = rect.Right - rect.Left;
            int h = rect.Bottom - rect.Top;

            // Match by position: identical monitors share a size, so size alone maps them all to one screen.
            var matchingScreen = allScreens.FirstOrDefault(s => s.Bounds.Left == rect.Left && s.Bounds.Top == rect.Top)
                                  ?? (i < allScreens.Length ? allScreens[i] : null);

            var deviceName = matchingScreen?.DeviceName ?? $"\\\\.\\DISPLAY{i + 1}";
            var isPrimary = matchingScreen?.Primary ?? (i == 0);

            string currentWp = string.Empty;
            try
            {
                currentWp = desktopWallpaper.GetWallpaper(monitorId) ?? string.Empty;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WallpaperManager] COM GetWallpaper error for monitor {i}: {ex.Message}");
            }

            list.Add(new MonitorInfoItem
            {
                Index = i,
                MonitorId = monitorId,
                DeviceName = deviceName,
                FriendlyName = $"Display {i + 1}",
                Width = w,
                Height = h,
                Left = rect.Left,
                Top = rect.Top,
                Right = rect.Right,
                Bottom = rect.Bottom,
                IsPrimary = isPrimary,
                CurrentWallpaper = currentWp
            });
        }

        return list;
    }

    private static List<MonitorInfoItem> EnumerateScreensFallback()
    {
        var list = new List<MonitorInfoItem>();
        var screens = Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++)
        {
            var bounds = screens[i].Bounds;
            list.Add(new MonitorInfoItem
            {
                Index = (uint)i,
                MonitorId = string.Empty,
                DeviceName = screens[i].DeviceName,
                FriendlyName = $"Display {i + 1}",
                Width = bounds.Width,
                Height = bounds.Height,
                Left = bounds.Left,
                Top = bounds.Top,
                Right = bounds.Right,
                Bottom = bounds.Bottom,
                IsPrimary = screens[i].Primary,
                CurrentWallpaper = string.Empty
            });
        }
        return list;
    }

    public static string GetWallpaper(string? monitorId)
    {
        try
        {
            return WithDesktopWallpaper(desktopWallpaper =>
            {
                if (!string.IsNullOrWhiteSpace(monitorId))
                {
                    return desktopWallpaper.GetWallpaper(monitorId) ?? string.Empty;
                }

                if (desktopWallpaper.GetMonitorDevicePathCount() == 0)
                {
                    return string.Empty;
                }

                desktopWallpaper.GetMonitorDevicePathAt(0, out var firstId);
                return desktopWallpaper.GetWallpaper(firstId) ?? string.Empty;
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WallpaperManager] COM GetWallpaper error: {ex.Message}");
            return string.Empty;
        }
    }

    public static bool SetWallpaper(string? monitorId, string? imagePath)
    {
        if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath))
        {
            Debug.WriteLine($"[WallpaperManager] Image file not found: {imagePath}");
            return false;
        }

        try
        {
            return WithDesktopWallpaper(desktopWallpaper =>
            {
                if (!string.IsNullOrWhiteSpace(monitorId))
                {
                    // CRITICAL: Per-monitor mode must ONLY call COM SetWallpaper.
                    // SystemParametersInfo broadcasts and would overwrite ALL monitors.
                    desktopWallpaper.SetWallpaper(monitorId, imagePath);
                    return true;
                }

                uint count = desktopWallpaper.GetMonitorDevicePathCount();
                if (count == 0)
                {
                    desktopWallpaper.SetWallpaper(null, imagePath);
                    return true;
                }

                for (uint i = 0; i < count; i++)
                {
                    desktopWallpaper.GetMonitorDevicePathAt(i, out var mId);
                    if (!string.IsNullOrEmpty(mId))
                    {
                        desktopWallpaper.SetWallpaper(mId, imagePath);
                    }
                }
                return true;
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WallpaperManager] COM SetWallpaper error: {ex.Message}");
        }

        // Win32 fallback is only safe in Synced mode (no monitorId).
        if (!string.IsNullOrWhiteSpace(monitorId))
        {
            return false;
        }

        try
        {
            int result = SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, imagePath, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
            return result != 0;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WallpaperManager] SystemParametersInfo error: {ex.Message}");
            return false;
        }
    }

    public static void SetPosition(WallpaperScale scale, bool refreshImmediately = false)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true);
            if (key != null)
            {
                var (style, tile) = scale switch
                {
                    WallpaperScale.Center => ("0", "0"),
                    WallpaperScale.Tile => ("0", "1"),
                    WallpaperScale.Stretch => ("2", "0"),
                    WallpaperScale.Fit => ("6", "0"),
                    WallpaperScale.Span => ("22", "0"),
                    _ => ("10", "0")
                };
                key.SetValue("WallpaperStyle", style);
                key.SetValue("TileWallpaper", tile);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WallpaperManager] Registry scale error: {ex.Message}");
        }

        try
        {
            WithDesktopWallpaper(desktopWallpaper =>
            {
                desktopWallpaper.SetPosition((int)scale);
                return true;
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WallpaperManager] COM SetPosition error: {ex.Message}");
            return;
        }

        if (refreshImmediately)
        {
            RefreshCurrentWallpapers();
        }
    }

    public static void RefreshCurrentWallpapers()
    {
        try
        {
            WithDesktopWallpaper(desktopWallpaper =>
            {
                uint count = desktopWallpaper.GetMonitorDevicePathCount();
                if (count == 0)
                {
                    ReapplyWallpaper(desktopWallpaper, null);
                    return true;
                }

                for (uint i = 0; i < count; i++)
                {
                    desktopWallpaper.GetMonitorDevicePathAt(i, out var mId);
                    if (!string.IsNullOrEmpty(mId))
                    {
                        ReapplyWallpaper(desktopWallpaper, mId);
                    }
                }
                return true;
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WallpaperManager] Error refreshing wallpapers: {ex.Message}");
        }
    }

    private static void ReapplyWallpaper(IDesktopWallpaper desktopWallpaper, string? monitorId)
    {
        string current = desktopWallpaper.GetWallpaper(monitorId);
        if (!string.IsNullOrEmpty(current) && File.Exists(current))
        {
            desktopWallpaper.SetWallpaper(monitorId, current);
        }
    }
}
