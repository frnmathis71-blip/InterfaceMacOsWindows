using Verger.Core.Design;

namespace Verger.Core.Dock;

/// <summary>DK-03 : effet loupe progressif (charte § 6).</summary>
public static class Magnification
{
    public static double Range => DesignTokens.Dimension("DockMagnificationRange");

    /// <summary>Facteur d'une icône à <paramref name="distance"/> largeurs d'icône du pointeur : 1 + (M − 1)·cos²(π·d / 2R).</summary>
    public static double Scale(double distance, double maximum)
    {
        var d = Math.Abs(distance);
        if (maximum <= 1 || d >= Range) return 1;
        var c = Math.Cos(Math.PI * d / (2 * Range));
        return 1 + (maximum - 1) * c * c;
    }

    /// <summary>Facteurs de toutes les icônes ; <paramref name="pointer"/> est la position le long du Dock (null : hors du Dock).</summary>
    public static double[] Scales(int count, double? pointer, double iconSize, double spacing, double maximum)
    {
        var scales = new double[count];
        var pitch = iconSize + spacing;
        for (var i = 0; i < count; i++)
        {
            var center = DesignTokens.Dimension("DockPadding") + i * pitch + iconSize / 2;
            scales[i] = pointer is { } p ? Scale((p - center) / pitch, maximum) : 1;
        }
        return scales;
    }
}
