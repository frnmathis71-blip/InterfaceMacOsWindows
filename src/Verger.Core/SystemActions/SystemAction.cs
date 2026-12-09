using Verger.Core.Localization;

namespace Verger.Core.SystemActions;

/// <summary>Actions système du logo de la barre (BM-03) et de l'accès rapide du menu Démarrer (MD-07).</summary>
public enum SystemAction
{
    AboutPc,
    Settings,
    Explorer,
    Sleep,
    Restart,
    ShutDown,
}

/// <summary>Commande Windows standard d'une action, exécutable sans droits administrateur.</summary>
public sealed record SystemCommand(string FileName, string Arguments);

public static class SystemActions
{
    /// <summary>BM-03 : menu du logo (null = séparateur).</summary>
    public static IReadOnlyList<SystemAction?> LogoMenu { get; } =
        [SystemAction.AboutPc, null, SystemAction.Settings, null, SystemAction.Sleep, SystemAction.Restart, SystemAction.ShutDown];

    /// <summary>MD-07 : barre d'accès rapide du menu Démarrer.</summary>
    public static IReadOnlyList<SystemAction> QuickAccess { get; } =
        [SystemAction.Settings, SystemAction.Explorer, SystemAction.Sleep, SystemAction.Restart, SystemAction.ShutDown];

    public static string Label(SystemAction action) => Strings.Get("Action." + action);

    /// <summary>La veille passe par l'API d'alimentation (SetSuspendState) et n'a pas de commande.</summary>
    public static SystemCommand? Command(SystemAction action) => action switch
    {
        SystemAction.AboutPc => new("ms-settings:about", ""),
        SystemAction.Settings => new("ms-settings:", ""),
        SystemAction.Explorer => new("explorer.exe", ""),
        SystemAction.Restart => new("shutdown.exe", "/r /t 0"),
        SystemAction.ShutDown => new("shutdown.exe", "/s /t 0"),
        _ => null,
    };
}
