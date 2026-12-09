using System.Globalization;
using Verger.Core.Localization;
using Verger.Core.MenuBar;

namespace Verger.Core.Widgets;

/// <summary>WG-02 : grande horloge avec la date.</summary>
public static class ClockText
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public static string Time(DateTime now) => now.ToString("HH:mm", French);

    /// <summary>« Mercredi 9 décembre ».</summary>
    public static string Date(DateTime now)
    {
        var text = now.ToString("dddd d MMMM", French);
        return char.ToUpper(text[0], French) + text[1..];
    }
}

/// <summary>WG-08 : calendrier du mois, semaines commençant le lundi, jour courant mis en avant.</summary>
public sealed record CalendarMonth(string Title, IReadOnlyList<string> DayHeaders, IReadOnlyList<IReadOnlyList<int?>> Weeks, int? Today)
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public static CalendarMonth Build(int year, int month, DateOnly today)
    {
        var first = new DateOnly(year, month, 1);
        var days = DateTime.DaysInMonth(year, month);
        var offset = ((int)first.DayOfWeek + 6) % 7; // lundi = 0
        var weeks = new List<IReadOnlyList<int?>>();
        var week = new List<int?>(Enumerable.Repeat<int?>(null, offset));
        for (var d = 1; d <= days; d++)
        {
            week.Add(d);
            if (week.Count == 7)
            {
                weeks.Add(week);
                week = [];
            }
        }
        if (week.Count > 0)
        {
            while (week.Count < 7) week.Add(null);
            weeks.Add(week);
        }
        var title = first.ToString("MMMM yyyy", French);
        title = char.ToUpper(title[0], French) + title[1..];
        return new CalendarMonth(title, ["L", "M", "M", "J", "V", "S", "D"], weeks,
            today.Year == year && today.Month == month ? today.Day : null);
    }
}

/// <summary>WG-09 / WG-10 : processeur, mémoire, batterie ; mesures toutes les 2 s.</summary>
public static class SystemMetrics
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>Utilisation du processeur entre deux relevés de GetSystemTimes (inactif, noyau, utilisateur).</summary>
    public static double CpuPercent((ulong Idle, ulong Kernel, ulong User) before, (ulong Idle, ulong Kernel, ulong User) after)
    {
        var idle = after.Idle - before.Idle;
        var total = after.Kernel - before.Kernel + (after.User - before.User); // le temps noyau inclut l'inactivité
        return total == 0 ? 0 : Math.Clamp(100.0 * (total - idle) / total, 0, 100);
    }

    /// <summary>« 6,6 / 16 Go ».</summary>
    public static string Memory(ulong usedBytes, ulong totalBytes)
    {
        const double Gb = 1024d * 1024 * 1024;
        return string.Format(French, "{0:0.0} / {1:0} Go", usedBytes / Gb, totalBytes / Gb);
    }

    public static double Fraction(double percent) => Math.Clamp(percent / 100, 0, 1);

    public static string BatteryState(bool hasBattery, bool charging) =>
        Strings.Get(!hasBattery ? "Widget.NoBattery" : charging ? "Widget.Charging" : "Widget.OnBattery");

    public static string Percent(double value) => StatusFormat.Percent(value);
}

/// <summary>WG-04 : une image ou un diaporama des images d'un dossier.</summary>
public sealed class Slideshow(IReadOnlyList<string> images)
{
    public static readonly string[] Extensions = [".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp"];

    private int _index;

    public IReadOnlyList<string> Images { get; } = images;

    public string? Current => Images.Count == 0 ? null : Images[_index];

    public static bool IsImage(string path) => Extensions.Contains(Path.GetExtension(path).ToLowerInvariant());

    /// <summary>Un fichier image seul, ou les images du dossier triées par nom.</summary>
    public static Slideshow From(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return new([]);
        if (File.Exists(path)) return new(IsImage(path) ? [path] : []);
        if (!Directory.Exists(path)) return new([]);
        return new([.. Directory.EnumerateFiles(path).Where(IsImage).Order(StringComparer.OrdinalIgnoreCase)]);
    }

    public string? Next()
    {
        if (Images.Count == 0) return null;
        _index = (_index + 1) % Images.Count;
        return Current;
    }
}

/// <summary>WG-11 : enregistrement automatique des notes, une seconde après la dernière frappe.</summary>
public sealed class NotesAutoSave(TimeSpan delay)
{
    private DateTime? _changedAt;
    private string _pending = "";

    public void Changed(string text, DateTime now)
    {
        _pending = text;
        _changedAt = now;
    }

    /// <summary>Texte à enregistrer maintenant, ou null.</summary>
    public string? Due(DateTime now)
    {
        if (_changedAt is not { } at || now - at < delay) return null;
        _changedAt = null;
        return _pending;
    }

    /// <summary>À la fermeture : ce qui reste à enregistrer.</summary>
    public string? Flush()
    {
        if (_changedAt is null) return null;
        _changedAt = null;
        return _pending;
    }
}
