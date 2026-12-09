using Verger.Core.Localization;
using Verger.Core.Windows;

namespace Verger.Core.Dock;

public enum DockItemKind
{
    App,
    Separator,
    StartMenu,
    Trash,
}

/// <summary>Icône du Dock : appli épinglée et/ou ouverte (DK-02), ou élément fixe (menu Démarrer MD-10, Corbeille DK-07).</summary>
public sealed record DockItem(DockItemKind Kind, string Id, string Name, bool IsPinned, IReadOnlyList<WindowInfo> Windows, int Badge = 0)
{
    public bool IsRunning => Windows.Count > 0;

    /// <summary>Point sous l'icône d'une appli ouverte (DK-02).</summary>
    public bool ShowIndicator => Kind == DockItemKind.App && IsRunning;

    public bool Owns(nint handle) => Windows.Any(w => w.Handle == handle);
}

public static class DockModel
{
    public const string StartMenuId = "verger:demarrer";
    public const string TrashId = "verger:corbeille";

    /// <summary>Identifiant d'appli d'une fenêtre : chemin de l'exécutable (insensible à la casse), sinon nom du processus.</summary>
    public static string AppId(WindowInfo window) => (window.ExecutablePath ?? window.ProcessName).ToLowerInvariant();

    /// <summary>Fenêtres qui ont leur place dans le Dock, comme dans Alt+Tab.</summary>
    public static bool IsDockWindow(WindowInfo w) =>
        w.IsVisible && !w.IsToolWindow && w.Owner == 0 && !string.IsNullOrWhiteSpace(w.Title) && !AppNames.IsDesktop(w);

    /// <summary>
    /// DK-02 : applis épinglées dans l'ordre, puis applis ouvertes non épinglées ; ensuite un séparateur,
    /// l'icône du menu Démarrer (MD-10) et la Corbeille (DK-07).
    /// </summary>
    public static IReadOnlyList<DockItem> Build(IEnumerable<string> pinned, IEnumerable<WindowInfo> windows,
        Func<string, string?> displayName, IReadOnlyDictionary<string, int>? badges = null)
    {
        var groups = windows.Where(IsDockWindow).GroupBy(AppId).ToDictionary(g => g.Key, g => (IReadOnlyList<WindowInfo>)[.. g]);
        var items = new List<DockItem>();
        var seen = new HashSet<string>();
        foreach (var id in pinned.Select(p => p.ToLowerInvariant()))
        {
            if (!seen.Add(id)) continue;
            var open = groups.GetValueOrDefault(id) ?? [];
            items.Add(new DockItem(DockItemKind.App, id, Name(id, open, displayName), true, open, Badge(id, badges)));
        }
        foreach (var (id, open) in groups)
        {
            if (!seen.Add(id)) continue;
            items.Add(new DockItem(DockItemKind.App, id, Name(id, open, displayName), false, open, Badge(id, badges)));
        }
        items.Add(new DockItem(DockItemKind.Separator, "", "", false, []));
        items.Add(new DockItem(DockItemKind.StartMenu, StartMenuId, Strings.Get("Dock.StartMenu"), true, []));
        items.Add(new DockItem(DockItemKind.Trash, TrashId, Strings.Get("Dock.Trash"), true, []));
        return items;
    }

    private static int Badge(string id, IReadOnlyDictionary<string, int>? badges) => badges?.GetValueOrDefault(id) ?? 0;

    private static string Name(string id, IReadOnlyList<WindowInfo> open, Func<string, string?> displayName) =>
        displayName(id) ?? (open.Count > 0 ? AppNames.Resolve(open[0]) : Path.GetFileNameWithoutExtension(id));

    /// <summary>DK-10 : texte d'une pastille (vide sans notification, « 99+ » au-delà).</summary>
    public static string BadgeText(int count) => count <= 0 ? "" : count > 99 ? "99+" : count.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
