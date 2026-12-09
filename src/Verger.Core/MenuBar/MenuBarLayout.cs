using Verger.Core.Design;
using Verger.Core.Screens;

namespace Verger.Core.MenuBar;

/// <summary>BM-01 / BM-02 : bande réservée en haut de chaque écran, en pixels physiques.</summary>
public static class MenuBarLayout
{
    public static int HeightPixels(double scale) => (int)Math.Round(DesignTokens.Dimension("MenuBarHeight") * scale);

    public static PixelRect Band(ScreenInfo screen) =>
        new(screen.Bounds.Left, screen.Bounds.Top, screen.Bounds.Width, HeightPixels(screen.Scale));
}
