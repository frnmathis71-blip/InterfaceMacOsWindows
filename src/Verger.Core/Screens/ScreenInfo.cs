namespace Verger.Core.Screens;

/// <summary>Rectangle en pixels physiques.</summary>
public readonly record struct PixelRect(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;
    public int Bottom => Top + Height;
    public bool Contains(int x, int y) => x >= Left && x < Right && y >= Top && y < Bottom;
}

/// <summary>Un écran : identifiant stable (nom du périphérique), limites, zone de travail, échelle (1 = 100 %).</summary>
public sealed record ScreenInfo(string Id, PixelRect Bounds, PixelRect WorkArea, double Scale, bool IsPrimary);

/// <summary>Différence entre deux relevés d'écrans (NF-08).</summary>
public sealed record ScreenChanges(IReadOnlyList<ScreenInfo> Added, IReadOnlyList<ScreenInfo> Removed, IReadOnlyList<ScreenInfo> Changed)
{
    public bool IsEmpty => Added.Count == 0 && Removed.Count == 0 && Changed.Count == 0;

    /// <summary>Compare deux relevés : écrans branchés, retirés, ou dont la résolution, la position ou l'échelle a changé.</summary>
    public static ScreenChanges Between(IEnumerable<ScreenInfo> before, IEnumerable<ScreenInfo> after)
    {
        var old = before.ToDictionary(s => s.Id);
        var now = after.ToDictionary(s => s.Id);
        return new ScreenChanges(
            [.. now.Values.Where(s => !old.ContainsKey(s.Id))],
            [.. old.Values.Where(s => !now.ContainsKey(s.Id))],
            [.. now.Values.Where(s => old.TryGetValue(s.Id, out var o) && (o.Bounds != s.Bounds || o.Scale != s.Scale || o.IsPrimary != s.IsPrimary))]);
    }

    /// <summary>Écran qui contient un point (MD-09), à défaut l'écran principal.</summary>
    public static ScreenInfo At(IReadOnlyList<ScreenInfo> screens, int x, int y) =>
        screens.FirstOrDefault(s => s.Bounds.Contains(x, y)) ?? screens.First(s => s.IsPrimary);
}
