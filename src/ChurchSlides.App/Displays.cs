using System.Runtime.InteropServices;

namespace ChurchSlides.App;

/// <summary>A rectangle in physical screen pixels.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height);

/// <summary>One connected display, in physical pixels (ARCH 7.5).</summary>
/// <param name="DeviceName">Stable name such as <c>\\.\DISPLAY1</c>, as stored in local settings.</param>
public sealed record DisplayInfo(string DeviceName, PixelRect Bounds, bool IsPrimary, int RefreshHz);

/// <summary>Lists displays with <c>EnumDisplayMonitors</c> (no WinForms <c>Screen</c>, ARCH 2). From the spike's <c>Monitors</c>.</summary>
public static class Displays
{
    public static IReadOnlyList<DisplayInfo> All()
    {
        var handles = new List<IntPtr>();
        Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr h, IntPtr _, ref Native.RECT _, IntPtr _) =>
        {
            handles.Add(h);
            return true;
        }, IntPtr.Zero);

        var result = new List<DisplayInfo>();
        foreach (var h in handles)
        {
            var info = new Native.MONITORINFOEX { cbSize = Marshal.SizeOf<Native.MONITORINFOEX>() };
            if (!Native.GetMonitorInfo(h, ref info))
                continue;
            var mode = new Native.DEVMODE { dmSize = (ushort)Marshal.SizeOf<Native.DEVMODE>() };
            var hz = Native.EnumDisplaySettings(info.szDevice, Native.ENUM_CURRENT_SETTINGS, ref mode) ? (int)mode.dmDisplayFrequency : 0;
            var r = info.rcMonitor;
            result.Add(new DisplayInfo(
                info.szDevice,
                new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top),
                (info.dwFlags & Native.MONITORINFOF_PRIMARY) != 0,
                hz));
        }
        return result;
    }
}
