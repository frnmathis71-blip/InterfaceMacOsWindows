using Verger.Core.Design;
using Verger.Core.Screens;
using Verger.Core.Settings;

namespace Verger.Core.Dock;

/// <summary>DK-01 / DK-12 : où et à quelle taille afficher le Dock.</summary>
public static class DockLayout
{
    /// <summary>Écrans qui reçoivent un Dock : l'écran principal, ou chacun si l'option est activée (DK-12).</summary>
    public static IReadOnlyList<ScreenInfo> Screens(IReadOnlyList<ScreenInfo> screens, bool everyScreen) =>
        everyScreen ? screens : [.. screens.Where(s => s.IsPrimary).DefaultIfEmpty(screens.FirstOrDefault()).OfType<ScreenInfo>()];

    /// <summary>Longueur du fond du Dock, en DIP, pour <paramref name="count"/> icônes dont <paramref name="separators"/> séparateurs.</summary>
    public static double Length(int count, int separators, double iconSize)
    {
        var padding = DesignTokens.Dimension("DockPadding");
        var spacing = DesignTokens.Dimension("DockItemSpacing");
        var icons = count - separators;
        return 2 * padding + icons * iconSize + separators * (1 + spacing) + Math.Max(0, count - 1) * spacing;
    }

    /// <summary>Épaisseur du fond du Dock (icône + marges + point).</summary>
    public static double Thickness(double iconSize) =>
        iconSize + 2 * DesignTokens.Dimension("DockPadding") + DesignTokens.Dimension("DockIndicatorSize");

    /// <summary>Épaisseur de la fenêtre : de quoi contenir les icônes agrandies et l'info-bulle.</summary>
    public static double WindowThickness(double iconSize, double magnification) =>
        Thickness(iconSize) + iconSize * (magnification - 1) + DesignTokens.Dimension("DockBottomMargin") + DesignTokens.Dimension("Space8");

    /// <summary>Bande d'écran réservée en pixels physiques quand le Dock n'est pas masqué automatiquement.</summary>
    public static PixelRect ReservedBand(ScreenInfo screen, DockPosition position, double iconSize)
    {
        var size = (int)Math.Round((Thickness(iconSize) + DesignTokens.Dimension("DockBottomMargin")) * screen.Scale);
        var b = screen.Bounds;
        return position switch
        {
            DockPosition.Left => new PixelRect(b.Left, b.Top, size, b.Height),
            DockPosition.Right => new PixelRect(b.Right - size, b.Top, size, b.Height),
            _ => new PixelRect(b.Left, b.Bottom - size, b.Width, size),
        };
    }
}

/// <summary>DK-08 : masquage automatique, réapparition au survol du bord.</summary>
public sealed class AutoHideState(TimeSpan hideDelay)
{
    private DateTime? _leftAt;

    public bool Visible { get; private set; } = true;

    /// <summary>Met à jour l'état ; renvoie vrai si la visibilité change.</summary>
    public bool Update(bool enabled, bool pointerAtEdge, bool pointerOverDock, bool menuOpen, DateTime now)
    {
        var before = Visible;
        if (!enabled || pointerAtEdge || pointerOverDock || menuOpen)
        {
            Visible = true;
            _leftAt = null;
        }
        else if (Visible)
        {
            _leftAt ??= now;
            if (now - _leftAt >= hideDelay) Visible = false;
        }
        return before != Visible;
    }
}
