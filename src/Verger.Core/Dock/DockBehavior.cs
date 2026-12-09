using Verger.Core.Localization;
using Verger.Core.Windows;

namespace Verger.Core.Dock;

public enum DockClickAction
{
    Launch,
    Activate,
    Minimize,
    OpenStartMenu,
    OpenTrash,
    None,
}

/// <summary>DK-04 : clic sur une icône.</summary>
public static class DockClick
{
    /// <summary>Fenêtre à remettre au premier plan : la plus récente non réduite, sinon la première.</summary>
    public static WindowInfo? Target(DockItem item) => item.Windows.FirstOrDefault(w => !w.IsMinimized) ?? item.Windows.FirstOrDefault();

    public static DockClickAction Decide(DockItem item, nint foreground) => item.Kind switch
    {
        DockItemKind.StartMenu => DockClickAction.OpenStartMenu,
        DockItemKind.Trash => DockClickAction.OpenTrash,
        DockItemKind.Separator => DockClickAction.None,
        _ when !item.IsRunning => DockClickAction.Launch,
        _ when item.Owns(foreground) && item.Windows.Any(w => w.Handle == foreground && !w.IsMinimized) => DockClickAction.Minimize,
        _ => DockClickAction.Activate,
    };
}

public enum DockMenuCommand
{
    KeepInDock,
    RemoveFromDock,
    ShowInExplorer,
    FocusWindow,
    Quit,
    EmptyTrash,
}

/// <summary>Entrée du menu contextuel ; null dans une liste = séparateur.</summary>
public sealed record DockMenuEntry(DockMenuCommand Command, string Label, WindowInfo? Window = null);

/// <summary>DK-05 : clic droit — liste des fenêtres, Garder dans le Dock, Afficher dans l'Explorateur, Quitter.</summary>
public static class DockContextMenu
{
    public static IReadOnlyList<DockMenuEntry?> Build(DockItem item)
    {
        if (item.Kind == DockItemKind.Trash) return [new(DockMenuCommand.EmptyTrash, Strings.Get("Dock.EmptyTrash"))];
        if (item.Kind != DockItemKind.App) return [];
        var entries = new List<DockMenuEntry?>();
        foreach (var window in item.Windows) entries.Add(new(DockMenuCommand.FocusWindow, window.Title, window));
        if (entries.Count > 0) entries.Add(null);
        entries.Add(item.IsPinned
            ? new(DockMenuCommand.RemoveFromDock, Strings.Get("Dock.RemoveFromDock"))
            : new(DockMenuCommand.KeepInDock, Strings.Get("Dock.KeepInDock")));
        if (Path.IsPathRooted(item.Id)) entries.Add(new(DockMenuCommand.ShowInExplorer, Strings.Get("Dock.ShowInExplorer")));
        if (item.IsRunning)
        {
            entries.Add(null);
            entries.Add(new(DockMenuCommand.Quit, Strings.Get("Dock.Quit")));
        }
        return entries;
    }
}

/// <summary>DK-05 / DK-06 : épingler, retirer et réordonner les applis du Dock (liste des réglages).</summary>
public static class PinnedApps
{
    public static void Pin(List<string> pinned, string id, int? index = null)
    {
        if (pinned.Contains(id, StringComparer.OrdinalIgnoreCase)) return;
        pinned.Insert(Math.Clamp(index ?? pinned.Count, 0, pinned.Count), id);
    }

    public static void Unpin(List<string> pinned, string id) => pinned.RemoveAll(p => string.Equals(p, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>Déplace une appli épinglée ; une appli non épinglée déposée dans le Dock y est épinglée.</summary>
    public static void Move(List<string> pinned, string id, int index)
    {
        Unpin(pinned, id);
        pinned.Insert(Math.Clamp(index, 0, pinned.Count), id);
    }

    /// <summary>Fichiers qu'on peut épingler par glisser-déposer : programmes et raccourcis.</summary>
    public static bool CanPin(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".exe" or ".lnk" or ".appref-ms" or ".url";
}

/// <summary>DK-07 : fichiers acceptés par la Corbeille (jamais un dossier système ni une racine de disque).</summary>
public static class Trash
{
    public static bool Accepts(IReadOnlyCollection<string> paths) =>
        paths.Count > 0 && paths.All(p => Path.IsPathRooted(p) && Path.GetPathRoot(p) != Path.GetFullPath(p) && !IsProtected(p));

    private static bool IsProtected(string path)
    {
        var full = Path.GetFullPath(path).TrimEnd('\\', '/');
        string[] roots = [Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)];
        return roots.Where(r => !string.IsNullOrEmpty(r)).Any(r => full.StartsWith(r.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
            || full.Contains(@"\Windows\", StringComparison.OrdinalIgnoreCase) || full.EndsWith(@"\Windows", StringComparison.OrdinalIgnoreCase);
    }
}
