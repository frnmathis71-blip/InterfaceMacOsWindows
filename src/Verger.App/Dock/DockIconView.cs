using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Verger.App.Services;
using Verger.Core.Design;
using Verger.Core.Dock;
using Verger.Core.MenuBar;

namespace Verger.App.Dock;

/// <summary>Une icône du Dock : tuile 256 px réduite, point d'appli ouverte (DK-02), pastille (DK-10), rebond au lancement.</summary>
internal sealed class DockIconView : Grid
{
    private readonly ScaleTransform _scale = new(1, 1);
    private readonly TranslateTransform _bounce = new();
    private readonly double _iconSize;
    private readonly bool _vertical;

    public DockIconView(DockItem item, double iconSize, bool vertical, ThemeKind theme)
    {
        Item = item;
        _iconSize = iconSize;
        _vertical = vertical;
        Background = Brushes.Transparent;
        if (item.Kind == DockItemKind.Separator)
        {
            var line = new Border { Background = Brush("SeparatorBrush") };
            if (vertical) { line.Height = 1; Width = iconSize; } else { line.Width = 1; Height = iconSize; }
            Children.Add(line);
            return;
        }
        Width = iconSize;
        Height = iconSize;
        ToolTip = new ToolTip { Content = item.Name, Placement = vertical ? System.Windows.Controls.Primitives.PlacementMode.Right : System.Windows.Controls.Primitives.PlacementMode.Top };
        var tile = BuildTile(item, iconSize, theme);
        tile.RenderTransformOrigin = vertical ? new Point(0, 0.5) : new Point(0.5, 1);
        tile.RenderTransform = new TransformGroup { Children = { _scale, _bounce } };
        Children.Add(tile);

        if (item.ShowIndicator)
        {
            var dot = DesignTokens.Dimension("DockIndicatorSize");
            Children.Add(new Ellipse
            {
                Width = dot, Height = dot, Fill = Brush("TextPrimaryBrush"),
                HorizontalAlignment = vertical ? HorizontalAlignment.Left : HorizontalAlignment.Center,
                VerticalAlignment = vertical ? VerticalAlignment.Center : VerticalAlignment.Bottom,
                Margin = vertical ? new Thickness(-dot - 2, 0, 0, 0) : new Thickness(0, 0, 0, -dot - 2),
            });
        }
        if (DockModel.BadgeText(item.Badge) is { Length: > 0 } badge)
        {
            Children.Add(new Border
            {
                Background = Brush("DangerBrush"), CornerRadius = new CornerRadius(9), MinWidth = 18, Height = 18, Padding = new Thickness(5, 0, 5, 0),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -4, -4, 0),
                Child = new TextBlock { Text = badge, Foreground = Brush("TextOnAccentBrush"), FontSize = DesignTokens.FontSizes["FontCaption"], FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            });
        }
    }

    public DockItem Item { get; }

    private static Brush Brush(string key) => (Brush)Application.Current.FindResource(key);

    private static FrameworkElement BuildTile(DockItem item, double size, ThemeKind theme)
    {
        var radius = DesignTokens.IconCornerRadius(size);
        if (item.Kind == DockItemKind.App && AppLauncher.Icon(item.Id) is { } icon)
            return new Image { Source = icon, Width = size, Height = size };
        var (brush, glyph) = item.Kind switch
        {
            DockItemKind.StartMenu => ("TileLaunchpadBrush", Glyphs.Apps),
            DockItemKind.Trash => (theme == ThemeKind.Dark ? "TileTrashDarkBrush" : "TileTrashLightBrush", Glyphs.Trash),
            _ => ("TileSettingsBrush", Glyphs.Apps),
        };
        return new Border
        {
            Width = size, Height = size, CornerRadius = new CornerRadius(radius), Background = Brush(brush),
            Child = new TextBlock
            {
                Text = glyph, FontFamily = (FontFamily)Application.Current.FindResource("IconFontFamily"), FontSize = size * 0.45,
                Foreground = Brush("TextOnAccentBrush"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        };
    }

    /// <summary>DK-03 : grossissement ; la place occupée suit pour écarter les voisines.</summary>
    public void SetScale(double scale, TimeSpan duration)
    {
        if (Item.Kind == DockItemKind.Separator) return;
        var size = _iconSize * scale;
        Animate(this, _vertical ? HeightProperty : WidthProperty, size, duration);
        Animate(_scale, ScaleTransform.ScaleXProperty, scale, duration);
        Animate(_scale, ScaleTransform.ScaleYProperty, scale, duration);
    }

    private static void Animate(IAnimatable target, DependencyProperty property, double value, TimeSpan duration)
    {
        if (duration == TimeSpan.Zero)
        {
            target.BeginAnimation(property, null);
            ((DependencyObject)target).SetValue(property, value);
            return;
        }
        target.BeginAnimation(property, new DoubleAnimation(value, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
    }

    /// <summary>Rebond au lancement d'une appli (charte § 6) : deux rebonds de 24 px.</summary>
    public void Bounce()
    {
        var height = DesignTokens.Animations["DockBounceHeight"];
        var duration = TimeSpan.FromMilliseconds(DesignTokens.Animations["DockBounceDuration"]);
        var animation = new DoubleAnimationUsingKeyFrames { RepeatBehavior = new RepeatBehavior(2) };
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(_vertical ? height : -height, KeyTime.FromTimeSpan(duration / 2), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(duration), new BounceEase { Bounces = 1, Bounciness = 3, EasingMode = EasingMode.EaseOut }));
        _bounce.BeginAnimation(_vertical ? TranslateTransform.XProperty : TranslateTransform.YProperty, animation);
    }
}
