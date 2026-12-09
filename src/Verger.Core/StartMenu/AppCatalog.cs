using System.Globalization;
using System.Text;
using Verger.Core.Settings;

namespace Verger.Core.StartMenu;

/// <summary>Une appli installée : chemin d'un raccourci ou d'un exécutable, ou AUMID d'une appli du Store.</summary>
public sealed record AppEntry(string Id, string Name);

/// <summary>MD-03 : toutes les applis installées, triées à la française, sans désinstalleurs ni documents d'aide.</summary>
public static class AppCatalog
{
    private static readonly StringComparer French = StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);
    private static readonly string[] Noise = ["uninstall", "désinstaller", "desinstaller", "readme", "lisez-moi", "aide de", "help", "documentation", "release notes", "notes de version"];

    public static IReadOnlyList<AppEntry> Build(IEnumerable<AppEntry> sources) =>
        [.. sources
            .Where(a => !string.IsNullOrWhiteSpace(a.Name) && !Noise.Any(n => a.Name.Contains(n, StringComparison.OrdinalIgnoreCase)))
            .GroupBy(a => a.Name.Trim(), French)
            .Select(g => g.First() with { Name = g.Key })
            .OrderBy(a => a.Name, French)];

    /// <summary>Texte sans accents ni majuscules, pour la recherche.</summary>
    public static string Fold(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}

/// <summary>MD-04 : filtre à la frappe ; les noms qui commencent par la saisie d'abord, puis un mot, puis le reste.</summary>
public static class AppSearch
{
    public static IReadOnlyList<AppEntry> Filter(IReadOnlyList<AppEntry> apps, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return apps;
        var q = AppCatalog.Fold(query.Trim());
        return [.. apps
            .Select(a => (App: a, Rank: Rank(AppCatalog.Fold(a.Name), q)))
            .Where(x => x.Rank >= 0)
            .OrderBy(x => x.Rank)
            .Select(x => x.App)];
    }

    /// <summary>Entrée lance la première appli de la liste filtrée.</summary>
    public static AppEntry? First(IReadOnlyList<AppEntry> apps, string? query) => Filter(apps, query).FirstOrDefault();

    private static int Rank(string name, string query)
    {
        if (name.StartsWith(query, StringComparison.Ordinal)) return 0;
        if (name.Split([' ', '-', '.', '_'], StringSplitOptions.RemoveEmptyEntries).Any(w => w.StartsWith(query, StringComparison.Ordinal))) return 1;
        if (name.Contains(query, StringComparison.Ordinal)) return 2;
        var initials = new string([.. name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => w[0])]);
        return initials.StartsWith(query, StringComparison.Ordinal) ? 3 : -1;
    }
}

/// <summary>Une case de la grille : une appli ou un dossier (MD-06).</summary>
public sealed record LaunchpadTile(AppEntry? App, AppFolder? Folder, IReadOnlyList<AppEntry> FolderApps)
{
    public bool IsFolder => Folder is not null;
    public string Name => App?.Name ?? Folder!.Name;
}

public sealed record LaunchpadContent(IReadOnlyList<AppEntry> Pinned, IReadOnlyList<LaunchpadTile> All);

/// <summary>MD-03, MD-05, MD-06 : épinglées en tête, puis dossiers et applis ; les applis rangées dans un dossier n'apparaissent qu'à l'intérieur.</summary>
public static class Launchpad
{
    public static LaunchpadContent Build(IReadOnlyList<AppEntry> catalog, StartMenuSettings settings)
    {
        var byId = catalog.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase);
        var pinned = settings.PinnedApps.Select(id => byId.GetValueOrDefault(id)).OfType<AppEntry>().ToList();
        var inFolders = new HashSet<string>(settings.Folders.SelectMany(f => f.Apps), StringComparer.OrdinalIgnoreCase);
        var tiles = settings.Folders
            .Select(f => new LaunchpadTile(null, f, [.. f.Apps.Select(id => byId.GetValueOrDefault(id)).OfType<AppEntry>()]))
            .Concat(catalog.Where(a => !inFolders.Contains(a.Id)).Select(a => new LaunchpadTile(a, null, [])))
            .ToList();
        return new LaunchpadContent(pinned, tiles);
    }

    /// <summary>Découpe en pages de colonnes × lignes.</summary>
    public static IReadOnlyList<IReadOnlyList<T>> Pages<T>(IReadOnlyList<T> items, int columns, int rows)
    {
        var size = Math.Max(1, columns * rows);
        var pages = new List<IReadOnlyList<T>>();
        for (var i = 0; i < items.Count; i += size) pages.Add([.. items.Skip(i).Take(size)]);
        if (pages.Count == 0) pages.Add([]);
        return pages;
    }
}

/// <summary>MD-05 / MD-06 : épingler, dossiers créés à la main.</summary>
public static class StartMenuEdits
{
    public static void TogglePin(StartMenuSettings s, string id)
    {
        if (s.PinnedApps.Contains(id, StringComparer.OrdinalIgnoreCase)) Dock.PinnedApps.Unpin(s.PinnedApps, id);
        else Dock.PinnedApps.Pin(s.PinnedApps, id);
    }

    public static AppFolder CreateFolder(StartMenuSettings s, string name, string firstApp)
    {
        RemoveFromFolders(s, firstApp);
        var folder = new AppFolder { Name = UniqueName(s, name), Apps = [firstApp] };
        s.Folders.Add(folder);
        return folder;
    }

    public static void AddToFolder(StartMenuSettings s, string folderName, string id)
    {
        var folder = s.Folders.First(f => f.Name == folderName);
        RemoveFromFolders(s, id);
        folder.Apps.Add(id);
    }

    /// <summary>Retire une appli de son dossier ; un dossier vidé disparaît.</summary>
    public static void RemoveFromFolders(StartMenuSettings s, string id)
    {
        foreach (var folder in s.Folders) folder.Apps.RemoveAll(a => string.Equals(a, id, StringComparison.OrdinalIgnoreCase));
        s.Folders.RemoveAll(f => f.Apps.Count == 0);
    }

    public static void Rename(StartMenuSettings s, AppFolder folder, string name)
    {
        if (!string.IsNullOrWhiteSpace(name) && name.Trim() != folder.Name) folder.Name = UniqueName(s, name.Trim());
    }

    private static string UniqueName(StartMenuSettings s, string name)
    {
        var candidate = name;
        for (var n = 2; s.Folders.Any(f => f.Name == candidate); n++) candidate = $"{name} {n}";
        return candidate;
    }
}
