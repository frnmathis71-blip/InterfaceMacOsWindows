namespace Verger.App.Services;

/// <summary>Dossier de Verger dans AppData (réglages, journal, session) — seul endroit où l'appli écrit.</summary>
internal static class AppPaths
{
    public static string Folder { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Verger");
    public static string Settings => Path.Combine(Folder, "reglages.json");
    public static string Log => Path.Combine(Folder, "verger.log");
    public static string Session => Path.Combine(Folder, "session.json");
    public static string Executable => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "Verger.exe");
}
