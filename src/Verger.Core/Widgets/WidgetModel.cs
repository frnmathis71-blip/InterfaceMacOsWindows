using System.Text.Json.Serialization;
using Verger.Core.Design;
using Verger.Core.Localization;
using Verger.Core.Logging;
using Verger.Core.Screens;

namespace Verger.Core.Widgets;

[JsonConverter(typeof(JsonStringEnumConverter<WidgetKind>))]
public enum WidgetKind
{
    Clock,
    Weather,
    Photo,
    Music,
    Calendar,
    Battery,
    System,
    Notes,
}

[JsonConverter(typeof(JsonStringEnumConverter<WidgetSize>))]
public enum WidgetSize
{
    Small,
    Large,
}

/// <summary>Un widget posé sur le bureau : position en DIP dans l'écran <see cref="ScreenId"/> (WG-06).</summary>
public sealed class WidgetInstance
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public WidgetKind Kind { get; set; }
    public WidgetSize Size { get; set; } = WidgetSize.Small;
    public string ScreenId { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
}

/// <summary>WG-06 / WG-07 : catalogue, tailles, disposition par défaut et positions par écran.</summary>
public static class WidgetLayout
{
    public static IReadOnlyList<WidgetKind> Catalog { get; } = Enum.GetValues<WidgetKind>();

    public static string Title(WidgetKind kind) => Strings.Get("Widget." + kind);

    public static double Width(WidgetSize size) =>
        DesignTokens.Dimension(size == WidgetSize.Small ? "WidgetWidthSmall" : "WidgetWidthLarge");

    /// <summary>Hauteur indicative d'un widget, pour la disposition par défaut.</summary>
    public static double Height(WidgetKind kind, WidgetSize size)
    {
        var small = kind switch
        {
            WidgetKind.Clock => 136, WidgetKind.Weather => 152, WidgetKind.Calendar => 228, WidgetKind.Music => 116,
            WidgetKind.System => 176, WidgetKind.Notes => 128, WidgetKind.Photo => 188, WidgetKind.Battery => 116, _ => 120,
        };
        return size == WidgetSize.Small ? small : Math.Round(small * Width(WidgetSize.Large) / Width(WidgetSize.Small));
    }

    /// <summary>Les sept widgets de la maquette : horloge, météo, calendrier à gauche ; musique, système, notes, photo à droite.</summary>
    public static List<WidgetInstance> Default(ScreenInfo screen)
    {
        var list = new List<WidgetInstance>();
        Column(list, screen, left: true, [WidgetKind.Clock, WidgetKind.Weather, WidgetKind.Calendar]);
        Column(list, screen, left: false, [WidgetKind.Music, WidgetKind.System, WidgetKind.Notes, WidgetKind.Photo]);
        return list;
    }

    private static void Column(List<WidgetInstance> list, ScreenInfo screen, bool left, WidgetKind[] kinds)
    {
        var margin = DesignTokens.Dimension("WidgetMargin");
        var gap = DesignTokens.Dimension("WidgetGap");
        var widthDip = screen.Bounds.Width / screen.Scale;
        var y = DesignTokens.Dimension("MenuBarHeight") + margin;
        foreach (var kind in kinds)
        {
            var w = Width(WidgetSize.Small);
            list.Add(new WidgetInstance { Kind = kind, ScreenId = screen.Id, X = left ? margin : widthDip - margin - w, Y = y });
            y += Height(kind, WidgetSize.Small) + gap;
        }
    }

    /// <summary>Nouveau widget (WG-07) : sous les autres widgets de l'écran, à gauche.</summary>
    public static WidgetInstance Add(List<WidgetInstance> widgets, WidgetKind kind, ScreenInfo screen)
    {
        var margin = DesignTokens.Dimension("WidgetMargin");
        var y = widgets.Where(w => w.ScreenId == screen.Id && w.X < screen.Bounds.Width / screen.Scale / 2)
            .Select(w => w.Y + Height(w.Kind, w.Size) + DesignTokens.Dimension("WidgetGap"))
            .DefaultIfEmpty(DesignTokens.Dimension("MenuBarHeight") + margin).Max();
        var widget = new WidgetInstance { Kind = kind, ScreenId = screen.Id, X = margin, Y = y };
        widgets.Add(widget);
        return widget;
    }

    /// <summary>
    /// Écran où afficher un widget : le sien s'il est branché, sinon l'écran principal ; et position ramenée
    /// dans l'écran (après un changement de résolution), sans modifier la position mémorisée (WG-06, NF-08).
    /// </summary>
    public static (ScreenInfo Screen, double X, double Y) Place(WidgetInstance widget, IReadOnlyList<ScreenInfo> screens)
    {
        var screen = screens.FirstOrDefault(s => s.Id == widget.ScreenId) ?? screens.First(s => s.IsPrimary);
        var maxX = Math.Max(0, screen.Bounds.Width / screen.Scale - Width(widget.Size));
        var maxY = Math.Max(0, screen.Bounds.Height / screen.Scale - Height(widget.Kind, widget.Size));
        return (screen, Math.Clamp(widget.X, 0, maxX), Math.Clamp(widget.Y, 0, maxY));
    }

    /// <summary>Après un déplacement à la souris : position mémorisée pour l'écran où le widget a été posé.</summary>
    public static void Move(WidgetInstance widget, string screenId, double x, double y)
    {
        widget.ScreenId = screenId;
        widget.X = Math.Round(Math.Max(0, x));
        widget.Y = Math.Round(Math.Max(0, y));
    }
}

/// <summary>NF-10 : une erreur dans un widget est consignée et n'arrête ni les autres widgets, ni la barre, ni le Dock.</summary>
public sealed class WidgetGuard(ILog log)
{
    private readonly Dictionary<string, string> _errors = [];

    public bool HasError(string widgetId) => _errors.ContainsKey(widgetId);

    public string? Error(string widgetId) => _errors.GetValueOrDefault(widgetId);

    public bool Run(WidgetInstance widget, Action action)
    {
        try
        {
            action();
            _errors.Remove(widget.Id);
            return true;
        }
        catch (Exception ex)
        {
            _errors[widget.Id] = Strings.Get("Widget.Error");
            log.Error($"Widget {widget.Kind} ({widget.Id}) en erreur.", ex);
            return false;
        }
    }

    public async Task<bool> RunAsync(WidgetInstance widget, Func<Task> action)
    {
        try
        {
            await action();
            _errors.Remove(widget.Id);
            return true;
        }
        catch (Exception ex)
        {
            _errors[widget.Id] = Strings.Get("Widget.Error");
            log.Error($"Widget {widget.Kind} ({widget.Id}) en erreur.", ex);
            return false;
        }
    }
}
