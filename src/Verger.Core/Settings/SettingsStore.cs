using System.Text.Encodings.Web;
using System.Text.Json;
using Verger.Core.Design;
using Verger.Core.Logging;

namespace Verger.Core.Settings;

/// <summary>Lecture, écriture, export et import du fichier de réglages JSON (RG-05).</summary>
public sealed class SettingsStore(string path, ILog log)
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // accents lisibles dans le fichier
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public string FilePath { get; } = path;

    /// <summary>Charge les réglages ; fichier absent ou illisible : réglages par défaut (l'illisible est mis de côté).</summary>
    public VergerSettings Load()
    {
        if (!File.Exists(FilePath)) return new VergerSettings();
        try
        {
            return Parse(File.ReadAllText(FilePath));
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException)
        {
            var backup = FilePath + ".illisible";
            File.Copy(FilePath, backup, overwrite: true);
            log.Error($"Réglages illisibles, copie dans {backup} et retour aux valeurs par défaut.", ex);
            return new VergerSettings();
        }
    }

    /// <summary>Écriture atomique : fichier temporaire puis remplacement.</summary>
    public void Save(VergerSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);
        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, Serialize(settings));
        File.Move(temp, FilePath, overwrite: true);
    }

    public void Export(VergerSettings settings, string destination) => File.WriteAllText(destination, Serialize(settings));

    /// <summary>Importe un fichier ; lève <see cref="InvalidDataException"/> s'il n'est pas un fichier de réglages Verger valide.</summary>
    public VergerSettings Import(string source)
    {
        VergerSettings settings;
        try
        {
            settings = Parse(File.ReadAllText(source));
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Ce fichier n'est pas un fichier de réglages Verger.", ex);
        }
        Save(settings);
        return settings;
    }

    public static string Serialize(VergerSettings settings) => JsonSerializer.Serialize(Normalize(settings), JsonOptions);

    public static VergerSettings Parse(string json)
    {
        var settings = JsonSerializer.Deserialize<VergerSettings>(json, JsonOptions)
            ?? throw new InvalidDataException("Fichier de réglages vide.");
        if (settings.Version > VergerSettings.CurrentVersion)
            throw new InvalidDataException($"Version de réglages {settings.Version} plus récente que Verger.");
        return Normalize(settings);
    }

    /// <summary>Ramène chaque valeur dans les bornes de la charte et complète les sections manquantes.</summary>
    public static VergerSettings Normalize(VergerSettings s)
    {
        s.General ??= new();
        s.Appearance ??= new();
        s.MenuBar ??= new();
        s.Dock ??= new();
        s.StartMenu ??= new();
        s.Widgets ??= new();
        s.Dock.PinnedApps ??= [];
        s.StartMenu.PinnedApps ??= [];
        s.StartMenu.Folders ??= [];
        s.Dock.IconSize = Math.Clamp(s.Dock.IconSize, DesignTokens.Dimension("DockIconSizeMin"), DesignTokens.Dimension("DockIconSizeMax"));
        s.Dock.Magnification = Math.Clamp(s.Dock.Magnification, 1.0, DesignTokens.Dimension("DockMagnificationMax"));
        s.Widgets.PhotoIntervalSeconds = Math.Clamp(s.Widgets.PhotoIntervalSeconds, 5, 3600);
        s.Widgets.WeatherCity ??= "";
        s.Widgets.PhotoPath ??= "";
        s.Widgets.NotesText ??= "";
        if (string.IsNullOrWhiteSpace(s.MenuBar.ClockFormat)) s.MenuBar.ClockFormat = new MenuBarSettings().ClockFormat;
        if (string.IsNullOrWhiteSpace(s.General.EmergencyHotkey)) s.General.EmergencyHotkey = new GeneralSettings().EmergencyHotkey;
        s.Version = VergerSettings.CurrentVersion;
        return s;
    }
}
