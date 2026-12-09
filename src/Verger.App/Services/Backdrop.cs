using System.Windows;
using System.Windows.Interop;
using Verger.App.Interop;

namespace Verger.App.Services;

/// <summary>Fond translucide flouté Acrylic de Windows 11 (charte § 1, BM-01, DK-01, WG).</summary>
internal static class Backdrop
{
    public static void Apply(Window window, bool dark, bool highContrast)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero || highContrast) return; // NF-11 : pas de translucidité en contraste élevé
        var darkValue = dark ? 1 : 0;
        Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkValue, sizeof(int));
        var backdrop = Native.DWMSBT_TRANSIENTWINDOW;
        Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
        var margins = new Native.MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        Native.DwmExtendFrameIntoClientArea(hwnd, ref margins);
    }
}
