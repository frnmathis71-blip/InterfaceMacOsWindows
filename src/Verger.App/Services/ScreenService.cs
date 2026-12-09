using Microsoft.Win32;
using Verger.App.Interop;
using Verger.Core.Screens;

namespace Verger.App.Services;

/// <summary>Écrans branchés, avec notification des branchements, retraits et changements de résolution (NF-08).</summary>
internal sealed class ScreenService : IDisposable
{
    private IReadOnlyList<ScreenInfo> _screens;

    public ScreenService()
    {
        _screens = Enumerate();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    public IReadOnlyList<ScreenInfo> Screens => _screens;

    public event EventHandler<ScreenChanges>? Changed;

    public static IReadOnlyList<ScreenInfo> Enumerate()
    {
        var list = new List<ScreenInfo>();
        Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr monitor, IntPtr _, ref Native.RECT _, IntPtr _) =>
        {
            var info = new Native.MONITORINFOEX { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<Native.MONITORINFOEX>() };
            if (Native.GetMonitorInfo(monitor, ref info))
            {
                var scale = Native.GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0 ? dpi / 96.0 : 1.0;
                list.Add(new ScreenInfo(info.szDevice, ToRect(info.rcMonitor), ToRect(info.rcWork), scale, (info.dwFlags & 1) != 0));
            }
            return true;
        }, IntPtr.Zero);
        return list;
    }

    private static PixelRect ToRect(Native.RECT r) => new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        var now = Enumerate();
        var changes = ScreenChanges.Between(_screens, now);
        _screens = now;
        if (!changes.IsEmpty) Changed?.Invoke(this, changes);
    }

    public void Dispose() => SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
}
