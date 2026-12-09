using System.Globalization;

namespace Verger.Core.MenuBar;

/// <summary>Pictogrammes de la police Segoe Fluent Icons (jeu Fluent de Windows 11, charte § 3).</summary>
public static class Glyphs
{
    public const string WifiOff = "";
    public static readonly string[] Wifi = ["", "", "", ""];
    public const string VolumeMute = "";
    public static readonly string[] Volume = ["", "", "", ""];
    public const string ControlCenter = "";
    public const string Bluetooth = "";
    public const string DoNotDisturb = "";
    public const string DarkMode = "";
    public const string Brightness = "";
    public const string Play = "";
    public const string Pause = "";
    public const string Previous = "";
    public const string Next = "";
    public const string Search = "";
    public const string Trash = "";
    public const string Apps = "";
    public const string Folder = "";
    public const string Settings = "";
    public const string Sleep = "";
    public const string Restart = "";
    public const string Power = "";
    public const string Cloud = "";
    public const string Sun = "";
    public const string Rain = "";
    public const string Snow = "";
    public const string Storm = "";
    public const string Fog = "";

    /// <summary>Batterie 0 à 10 dixièmes, en charge ou non (Battery0…Battery10, BatteryCharging0…10).</summary>
    public static string Battery(int percent, bool charging)
    {
        var tenth = Math.Clamp((int)Math.Round(percent / 10.0), 0, 10);
        if (tenth == 10) return charging ? "" : "";
        return ((char)((charging ? 0xE85A : 0xE850) + tenth)).ToString();
    }
}

/// <summary>Indicateurs de droite de la barre (BM-06).</summary>
public static class StatusFormat
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>« mer. 9 déc. 21:40 » avec le format par défaut ; format invalide : format par défaut.</summary>
    public static string Clock(DateTime now, string format, CultureInfo? culture = null)
    {
        culture ??= French;
        try
        {
            return now.ToString(format, culture);
        }
        catch (FormatException)
        {
            return now.ToString(new Settings.MenuBarSettings().ClockFormat, culture);
        }
    }

    /// <summary>Délai jusqu'au prochain changement de minute : l'horloge ne se réveille qu'une fois par minute (NF-01).</summary>
    public static TimeSpan UntilNextMinute(DateTime now) =>
        TimeSpan.FromMinutes(1) - TimeSpan.FromTicks(now.Ticks % TimeSpan.TicksPerMinute);

    /// <summary>« 86 % » (espace insécable, typographie française).</summary>
    public static string Percent(double value) => $"{Math.Round(Math.Clamp(value, 0, 100)).ToString(CultureInfo.InvariantCulture)} %";

    public static string WifiGlyph(bool connected, int signalBars) =>
        connected ? Glyphs.Wifi[Math.Clamp(signalBars, 0, 3)] : Glyphs.WifiOff;

    public static string VolumeGlyph(double level, bool muted) =>
        muted || level <= 0 ? Glyphs.VolumeMute : Glyphs.Volume[Math.Clamp((int)Math.Ceiling(level / 33.4), 0, 3)];
}
