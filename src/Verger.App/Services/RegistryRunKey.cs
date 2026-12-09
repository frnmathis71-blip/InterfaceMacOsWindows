using Microsoft.Win32;
using Verger.Core.Startup;

namespace Verger.App.Services;

/// <summary>Entrée Run de l'utilisateur courant (RG-04) : seule clé de registre que Verger écrit.</summary>
internal sealed class RegistryRunKey : IRunKey
{
    private const string Path = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public string? Get(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(Path);
        return key?.GetValue(name) as string;
    }

    public void Set(string name, string command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Path);
        key.SetValue(name, command);
    }

    public void Delete(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(Path, writable: true);
        key?.DeleteValue(name, throwOnMissingValue: false);
    }
}
