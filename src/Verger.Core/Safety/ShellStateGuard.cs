using System.Text.Json;
using Verger.Core.Logging;

namespace Verger.Core.Safety;

/// <summary>Accès à la barre des tâches Windows (implémenté côté appli par la fenêtre Shell_TrayWnd).</summary>
public interface ITaskbarController
{
    bool IsVisible { get; }
    void Hide();
    void Show();
}

/// <summary>Accès aux bandes d'écran réservées (AppBar) par Verger.</summary>
public interface IWorkAreaController
{
    /// <summary>Retire toutes les réservations d'écran de Verger et rend la zone de travail à Windows.</summary>
    void ReleaseAll();
}

/// <summary>État persistant pendant que Verger modifie le bureau ; présent au démarrage = sortie non propre.</summary>
public sealed record SessionState(int ProcessId, bool TaskbarHiddenByVerger, bool WorkAreaReserved, DateTimeOffset StartedAt);

/// <summary>
/// Garant de la « Sortie sûre » (NF-04, DK-09, DK-11, RG-07) : toute modification du bureau est
/// notée sur disque avant d'être faite, et <see cref="RestoreDesktop"/> la défait, de façon idempotente,
/// à la fermeture, en cas de plantage, au raccourci d'urgence, ou au prochain lancement.
/// </summary>
public sealed class ShellStateGuard(string stateFile, ITaskbarController taskbar, IWorkAreaController workArea, ILog log)
{
    private readonly Lock _gate = new();
    private SessionState? _state;

    public string StateFile { get; } = stateFile;

    /// <summary>Vrai quand la barre des tâches est masquée par Verger.</summary>
    public bool TaskbarHidden => _state?.TaskbarHiddenByVerger ?? false;

    /// <summary>Au lancement : si une session précédente n'a pas été close proprement, rend le bureau.</summary>
    public bool RecoverPreviousSession()
    {
        var previous = ReadState(StateFile);
        if (previous is null) return false;
        log.Error($"Session précédente (processus {previous.ProcessId}) non fermée proprement : restauration du bureau.");
        Undo(previous);
        TryDelete();
        return true;
    }

    public void Begin(int processId, DateTimeOffset now)
    {
        lock (_gate)
        {
            _state = new SessionState(processId, false, false, now);
            WriteState();
        }
    }

    /// <summary>DK-09 / DK-11 : masque la barre des tâches, après avoir noté qu'il faudra la rendre.</summary>
    public void HideTaskbar()
    {
        lock (_gate)
        {
            EnsureStarted();
            _state = _state! with { TaskbarHiddenByVerger = true };
            WriteState();
            taskbar.Hide();
        }
    }

    /// <summary>DK-11 : réaffiche la barre des tâches.</summary>
    public void ShowTaskbar()
    {
        lock (_gate)
        {
            taskbar.Show();
            if (_state is null) return;
            _state = _state with { TaskbarHiddenByVerger = false };
            WriteState();
        }
    }

    /// <summary>DK-11 : bouton « Barre Windows ». Renvoie vrai si la barre est désormais visible.</summary>
    public bool ToggleTaskbar()
    {
        if (TaskbarHidden) ShowTaskbar();
        else HideTaskbar();
        return !TaskbarHidden;
    }

    /// <summary>À appeler avant de réserver une bande d'écran (BM-02).</summary>
    public void NoteWorkAreaReserved()
    {
        lock (_gate)
        {
            EnsureStarted();
            if (_state!.WorkAreaReserved) return;
            _state = _state with { WorkAreaReserved = true };
            WriteState();
        }
    }

    /// <summary>Rend le bureau Windows intact. Idempotent ; ne lève jamais d'exception.</summary>
    public void RestoreDesktop()
    {
        lock (_gate)
        {
            Undo(_state ?? new SessionState(0, true, true, DateTimeOffset.MinValue));
            _state = null;
            TryDelete();
        }
    }

    public static SessionState? ReadState(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<SessionState>(File.ReadAllText(path)) : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            // Fichier abîmé : on suppose le pire pour tout restaurer.
            return new SessionState(0, true, true, DateTimeOffset.MinValue);
        }
    }

    private void Undo(SessionState state)
    {
        if (state.WorkAreaReserved) Try("rendre la zone de travail", workArea.ReleaseAll);
        if (state.TaskbarHiddenByVerger || !taskbar.IsVisible) Try("réafficher la barre des tâches", taskbar.Show);
    }

    private void Try(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            log.Error($"Impossible de {what}.", ex);
        }
    }

    private void EnsureStarted()
    {
        if (_state is null) throw new InvalidOperationException("Begin doit être appelé avant de modifier le bureau.");
    }

    private void WriteState()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(StateFile))!);
        File.WriteAllText(StateFile, JsonSerializer.Serialize(_state));
    }

    private void TryDelete()
    {
        try
        {
            File.Delete(StateFile);
        }
        catch (IOException ex)
        {
            log.Error("Fichier de session impossible à supprimer.", ex);
        }
    }
}
