using System.Text.Json.Serialization;

namespace Verger.Core.Settings;

/// <summary>Préférence de thème (RG-03).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ThemePreference>))]
public enum ThemePreference
{
    Auto,
    Light,
    Dark,
}

/// <summary>Position du Dock (maquette Réglages).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DockPosition>))]
public enum DockPosition
{
    Bottom,
    Left,
    Right,
}

/// <summary>
/// Ensemble des réglages de Verger, enregistré dans un fichier JSON lisible (RG-05).
/// Chaque section correspond à un onglet de la fenêtre de réglages (RG-01).
/// </summary>
public sealed class VergerSettings
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public GeneralSettings General { get; set; } = new();
    public AppearanceSettings Appearance { get; set; } = new();
    public MenuBarSettings MenuBar { get; set; } = new();
    public DockSettings Dock { get; set; } = new();
    public StartMenuSettings StartMenu { get; set; } = new();
    public WidgetsSettings Widgets { get; set; } = new();
}

public sealed class GeneralSettings
{
    /// <summary>RG-04 : lancement au démarrage de Windows, activé par défaut.</summary>
    public bool LaunchAtStartup { get; set; } = true;

    /// <summary>RG-07 : raccourci d'urgence qui quitte et restaure le bureau Windows.</summary>
    public string EmergencyHotkey { get; set; } = "Ctrl+Alt+Shift+Q";

    /// <summary>NF-12 : langue de l'interface.</summary>
    public string Language { get; set; } = "fr-FR";
}

public sealed class AppearanceSettings
{
    public ThemePreference Theme { get; set; } = ThemePreference.Auto;
}

public sealed class MenuBarSettings
{
    /// <summary>RG-02.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>BM-06 : format .NET de la date et de l'heure (« mer. 9 déc. 21:40 »).</summary>
    public string ClockFormat { get; set; } = "ddd d MMM HH:mm";

    public bool ShowBattery { get; set; } = true;
    public bool ShowWifi { get; set; } = true;
    public bool ShowVolume { get; set; } = true;

    /// <summary>BM-08.</summary>
    public bool HideInFullscreen { get; set; } = true;
}

public sealed class DockSettings
{
    /// <summary>RG-02.</summary>
    public bool Enabled { get; set; } = true;

    public double IconSize { get; set; } = 48;

    /// <summary>DK-03 : facteur de grossissement ; 1 = loupe désactivée.</summary>
    public double Magnification { get; set; } = 1.5;

    /// <summary>DK-08.</summary>
    public bool AutoHide { get; set; }

    /// <summary>DK-12.</summary>
    public bool ShowOnAllScreens { get; set; }

    public bool AnimateLaunch { get; set; } = true;
    public DockPosition Position { get; set; } = DockPosition.Bottom;

    /// <summary>DK-09 : barre des tâches Windows masquée tant que Verger tourne.</summary>
    public bool HideWindowsTaskbar { get; set; } = true;

    /// <summary>DK-02 : applis épinglées, dans l'ordre (identifiants d'appli).</summary>
    public List<string> PinnedApps { get; set; } = [];
}

public sealed class StartMenuSettings
{
    /// <summary>MD-01 / MD-11 : la touche Windows ouvre le menu Démarrer perso.</summary>
    public bool InterceptWindowsKey { get; set; } = true;

    /// <summary>MD-05.</summary>
    public List<string> PinnedApps { get; set; } = [];

    /// <summary>MD-06 : dossiers créés à la main.</summary>
    public List<AppFolder> Folders { get; set; } = [];
}

public sealed class AppFolder
{
    public string Name { get; set; } = "";
    public List<string> Apps { get; set; } = [];
}

public sealed class WidgetsSettings
{
    /// <summary>RG-02.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>WG-07 : widgets posés sur le bureau ; null = disposition de la maquette au premier lancement.</summary>
    public List<Widgets.WidgetInstance>? Instances { get; set; }

    /// <summary>WG-03 : ville de la météo et ses coordonnées (trouvées par le géocodage d'Open-Meteo).</summary>
    public string WeatherCity { get; set; } = "Paris";
    public double? WeatherLatitude { get; set; } = 48.8534;
    public double? WeatherLongitude { get; set; } = 2.3488;

    /// <summary>WG-04 : une image ou un dossier pour le diaporama.</summary>
    public string PhotoPath { get; set; } = "";
    public int PhotoIntervalSeconds { get; set; } = 30;

    /// <summary>WG-11 : texte des notes, enregistré automatiquement.</summary>
    public string NotesText { get; set; } = "";
}
