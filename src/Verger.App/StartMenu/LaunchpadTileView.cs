using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Verger.App.Services;
using Verger.Core.Design;
using Verger.Core.StartMenu;

namespace Verger.App.StartMenu;

/// <summary>Case du menu Démarrer : icône 80 px et nom, ou dossier avec aperçu de quatre icônes (MD-06).</summary>
internal sealed class LaunchpadTileView : StackPanel
{
    public LaunchpadTileView(LaunchpadTile tile)
    {
        Tile = tile;
        var size = DesignTokens.Dimension("LaunchpadIconSize");
        Width = size + 2 * DesignTokens.Dimension("Space8");
        Margin = new Thickness(0, 0, 0, DesignTokens.Dimension("Space6"));
        Background = Brushes.Transparent;
        Cursor = System.Windows.Input.Cursors.Hand;
        Children.Add(tile.IsFolder ? FolderPreview(tile, size) : Icon(tile.App!.Id, size));
        Children.Add(new TextBlock
        {
            Text = tile.Name, Style = (Style)Application.Current.FindResource("Text"), FontSize = DesignTokens.FontSizes["FontLabel"],
            FontWeight = FontWeights.Medium, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, DesignTokens.Dimension("Space2"), 0, 0),
            MaxWidth = Width, TextTrimming = TextTrimming.CharacterEllipsis,
        });
    }

    public LaunchpadTile Tile { get; }

    internal static FrameworkElement Icon(string id, double size) =>
        AppLauncher.Icon(id) is { } image
            ? new Image { Source = image, Width = size, Height = size }
            : new Border { Width = size, Height = size, CornerRadius = new CornerRadius(DesignTokens.IconCornerRadius(size)), Background = (Brush)Application.Current.FindResource("TileSettingsBrush") };

    private static FrameworkElement FolderPreview(LaunchpadTile tile, double size)
    {
        var grid = new UniformGrid { Columns = 2, Rows = 2, Margin = new Thickness(size * 0.12) };
        foreach (var app in tile.FolderApps.Take(4)) grid.Children.Add(new Border { Margin = new Thickness(size * 0.04), Child = Icon(app.Id, size * 0.3) });
        return new Border
        {
            Width = size, Height = size, CornerRadius = new CornerRadius(DesignTokens.IconCornerRadius(size)),
            Background = (Brush)Application.Current.FindResource("TileBackgroundBrush"),
            BorderBrush = (Brush)Application.Current.FindResource("BorderBrush"), BorderThickness = new Thickness(DesignTokens.Radii["BorderThickness"]),
            Child = grid,
        };
    }
}
