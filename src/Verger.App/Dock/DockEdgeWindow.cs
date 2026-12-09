using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Verger.App.Interop;
using Verger.Core.Design;
using Verger.Core.Screens;
using Verger.Core.Settings;

namespace Verger.App.Dock;

/// <summary>DK-08 : bande quasi invisible au bord de l'écran ; le survol fait réapparaître le Dock (aucune scrutation de la souris).</summary>
internal sealed class DockEdgeWindow : Window
{
    private IntPtr _hwnd;
    private ScreenInfo _screen;
    private DockPosition _position;

    public DockEdgeWindow(ScreenInfo screen, DockPosition position, Action reveal)
    {
        _screen = screen;
        _position = position;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        // Opacité minimale pour recevoir la souris sans être visible.
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        ShowInTaskbar = false;
        Topmost = true;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        MouseEnter += (_, _) => reveal();
        Show();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        Native.MakeToolWindow(_hwnd, noActivate: true);
        Place(_screen, _position);
    }

    public void Place(ScreenInfo screen, DockPosition position)
    {
        _screen = screen;
        _position = position;
        if (_hwnd == IntPtr.Zero) return;
        var zone = (int)Math.Max(1, Math.Round(DesignTokens.Dimension("DockAutoHideRevealZone") * screen.Scale));
        var b = screen.Bounds;
        var (x, y, w, h) = position switch
        {
            DockPosition.Left => (b.Left, b.Top, zone, b.Height),
            DockPosition.Right => (b.Right - zone, b.Top, zone, b.Height),
            _ => (b.Left, b.Bottom - zone, b.Width, zone),
        };
        Native.SetWindowPos(_hwnd, IntPtr.Zero, x, y, w, h, Native.SWP_NOACTIVATE);
    }
}
