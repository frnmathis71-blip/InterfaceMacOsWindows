using Verger.App.Interop;
using Verger.Core.Safety;

namespace Verger.App.Services;

/// <summary>Barre des tâches Windows (écran principal et secondaires) : simple masquage de ses fenêtres, rien n'est modifié.</summary>
internal sealed class Win32Taskbar : ITaskbarController
{
    private static IEnumerable<IntPtr> Windows()
    {
        var primary = Native.FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero) yield return primary;
        var secondary = IntPtr.Zero;
        while ((secondary = Native.FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            yield return secondary;
    }

    public bool IsVisible => Windows().All(Native.IsWindowVisible);

    public void Hide()
    {
        foreach (var hwnd in Windows()) Native.ShowWindow(hwnd, Native.SW_HIDE);
    }

    public void Show()
    {
        foreach (var hwnd in Windows()) Native.ShowWindow(hwnd, Native.SW_SHOWNA);
    }
}
