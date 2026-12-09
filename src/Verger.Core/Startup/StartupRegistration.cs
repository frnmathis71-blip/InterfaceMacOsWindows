namespace Verger.Core.Startup;

/// <summary>Clé Run de l'utilisateur (HKCU\Software\Microsoft\Windows\CurrentVersion\Run), sans droits administrateur.</summary>
public interface IRunKey
{
    string? Get(string name);
    void Set(string name, string command);
    void Delete(string name);
}

/// <summary>RG-04 : lancement au démarrage de Windows, désactivable.</summary>
public sealed class StartupRegistration(IRunKey runKey)
{
    public const string ValueName = "Verger";
    public const string StartupArgument = "--demarrage";

    public static string Command(string executablePath) => $"\"{executablePath}\" {StartupArgument}";

    public bool IsEnabled(string executablePath) =>
        string.Equals(runKey.Get(ValueName), Command(executablePath), StringComparison.OrdinalIgnoreCase);

    public void Apply(bool enabled, string executablePath)
    {
        if (enabled)
        {
            if (!IsEnabled(executablePath)) runKey.Set(ValueName, Command(executablePath));
        }
        else if (runKey.Get(ValueName) is not null)
        {
            runKey.Delete(ValueName);
        }
    }
}
