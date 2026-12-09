using Verger.Core.Localization;

namespace Verger.Core.Tray;

public enum TrayCommand
{
    OpenSettings,
    ToggleTaskbar,
    TogglePause,
    Quit,
}

public sealed record TrayMenuItem(TrayCommand Command, string Label);

/// <summary>Menu de l'icône de zone de notification (RG-06, DK-11) : Réglages, Barre Windows, Pause, Quitter.</summary>
public static class TrayMenu
{
    public static IReadOnlyList<TrayMenuItem> Build(bool taskbarVisible, bool paused) =>
    [
        new(TrayCommand.OpenSettings, Strings.Get("Tray.Settings")),
        new(TrayCommand.ToggleTaskbar, Strings.Get(taskbarVisible ? "Tray.HideTaskbar" : "Tray.ShowTaskbar")),
        new(TrayCommand.TogglePause, Strings.Get(paused ? "Tray.Resume" : "Tray.Pause")),
        new(TrayCommand.Quit, Strings.Get("Tray.Quit")),
    ];
}
