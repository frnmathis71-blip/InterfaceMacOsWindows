using System.Collections.Concurrent;
using Verger.App.Interop;
using Verger.Core.Safety;

namespace Verger.App.Services;

/// <summary>Bandes d'écran réservées par Verger via l'API AppBar (BM-02) ; toutes rendues par <see cref="ReleaseAll"/>.</summary>
internal sealed class AppBarRegistry : IWorkAreaController
{
    private readonly ConcurrentDictionary<IntPtr, byte> _registered = new();

    public void Track(IntPtr hwnd) => _registered[hwnd] = 0;

    public void Release(IntPtr hwnd)
    {
        if (!_registered.TryRemove(hwnd, out _)) return;
        var data = new Native.APPBARDATA { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<Native.APPBARDATA>(), hWnd = hwnd };
        Native.SHAppBarMessage(Native.ABM_REMOVE, ref data);
    }

    public void ReleaseAll()
    {
        foreach (var hwnd in _registered.Keys) Release(hwnd);
    }
}
