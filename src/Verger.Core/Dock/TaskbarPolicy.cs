using Verger.Core.Settings;

namespace Verger.Core.Dock;

/// <summary>
/// DK-09 : la barre des tâches Windows n'est masquée que si le Dock est réellement affiché. Si le Dock
/// n'a pas pu démarrer, la barre reste : l'utilisateur n'est jamais privé des deux à la fois (NF-04).
/// </summary>
public static class TaskbarPolicy
{
    public static bool ShouldHide(VergerSettings settings, bool dockRunning, bool paused) =>
        !paused && dockRunning && settings.Dock.Enabled && settings.Dock.HideWindowsTaskbar;
}
