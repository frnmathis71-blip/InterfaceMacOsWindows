using Verger.Core.Logging;
using Verger.Core.Safety;
using Verger.Tests.Support;

namespace Verger.Tests.Socle;

internal sealed class FakeTaskbar(Func<bool>? onHide = null) : ITaskbarController
{
    public bool IsVisible { get; set; } = true;
    public int Shows { get; private set; }
    public bool FailOnShow { get; set; }

    public void Hide()
    {
        Assert.True(onHide?.Invoke() ?? true, "L'état doit être noté sur disque avant de masquer la barre.");
        IsVisible = false;
    }

    public void Show()
    {
        Shows++;
        if (FailOnShow) throw new InvalidOperationException("Explorateur indisponible");
        IsVisible = true;
    }
}

internal sealed class FakeWorkArea : IWorkAreaController
{
    public int Releases { get; private set; }
    public void ReleaseAll() => Releases++;
}

/// <summary>Jalon « Sortie sûre » : NF-04, DK-09, DK-11, RG-07.</summary>
public class ShellStateGuardTests : IDisposable
{
    private readonly TempDir _dir = new();
    private readonly MemoryLog _log = new();
    private string StateFile => _dir.File("session.json");

    public void Dispose() => _dir.Dispose();

    private (ShellStateGuard Guard, FakeTaskbar Taskbar, FakeWorkArea WorkArea) Create()
    {
        var taskbar = new FakeTaskbar(() => ShellStateGuard.ReadState(StateFile)?.TaskbarHiddenByVerger == true);
        var work = new FakeWorkArea();
        return (new ShellStateGuard(StateFile, taskbar, work, _log), taskbar, work);
    }

    [Fact]
    public void Masquer_la_barre_note_l_etat_avant_d_agir()
    {
        var (guard, taskbar, _) = Create();
        guard.Begin(42, DateTimeOffset.Now);
        guard.HideTaskbar();
        Assert.False(taskbar.IsVisible);
        Assert.True(guard.TaskbarHidden);
        Assert.Equal(42, ShellStateGuard.ReadState(StateFile)!.ProcessId);
    }

    [Fact]
    public void Quitter_rend_la_barre_et_la_zone_de_travail()
    {
        var (guard, taskbar, work) = Create();
        guard.Begin(1, DateTimeOffset.Now);
        guard.NoteWorkAreaReserved();
        guard.HideTaskbar();
        guard.RestoreDesktop();
        Assert.True(taskbar.IsVisible);
        Assert.Equal(1, work.Releases);
        Assert.False(File.Exists(StateFile));
    }

    [Fact]
    public void Restaurer_est_idempotent()
    {
        var (guard, taskbar, _) = Create();
        guard.Begin(1, DateTimeOffset.Now);
        guard.HideTaskbar();
        guard.RestoreDesktop();
        guard.RestoreDesktop();
        Assert.True(taskbar.IsVisible);
        Assert.False(File.Exists(StateFile));
    }

    [Fact]
    public void Apres_un_plantage_le_lancement_suivant_restaure_le_bureau()
    {
        var (crashed, taskbar, _) = Create();
        crashed.Begin(7, DateTimeOffset.Now);
        crashed.NoteWorkAreaReserved();
        crashed.HideTaskbar();
        // Le processus disparaît sans rien restaurer ; un nouveau lancement démarre.
        var work = new FakeWorkArea();
        var next = new ShellStateGuard(StateFile, taskbar, work, _log);
        Assert.True(next.RecoverPreviousSession());
        Assert.True(taskbar.IsVisible);
        Assert.Equal(1, work.Releases);
        Assert.False(File.Exists(StateFile));
        Assert.Contains(_log.Entries, e => e.Contains("non fermée proprement"));
    }

    [Fact]
    public void Lancement_normal_sans_session_precedente_ne_touche_a_rien()
    {
        var (guard, taskbar, work) = Create();
        Assert.False(guard.RecoverPreviousSession());
        Assert.Equal(0, taskbar.Shows);
        Assert.Equal(0, work.Releases);
    }

    [Fact]
    public void Fichier_de_session_abime_on_restaure_tout()
    {
        File.WriteAllText(StateFile, "{abîmé");
        var (guard, taskbar, work) = Create();
        taskbar.IsVisible = false;
        Assert.True(guard.RecoverPreviousSession());
        Assert.True(taskbar.IsVisible);
        Assert.Equal(1, work.Releases);
    }

    [Fact]
    public void Bouton_barre_Windows_alterne_affichage_et_masquage()
    {
        var (guard, taskbar, _) = Create();
        guard.Begin(1, DateTimeOffset.Now);
        Assert.False(guard.ToggleTaskbar()); // masquée
        Assert.False(taskbar.IsVisible);
        Assert.True(guard.ToggleTaskbar());  // réaffichée
        Assert.True(taskbar.IsVisible);
        Assert.False(ShellStateGuard.ReadState(StateFile)!.TaskbarHiddenByVerger);
    }

    [Fact]
    public void Une_erreur_pendant_la_restauration_est_consignee_sans_lever()
    {
        var (guard, taskbar, _) = Create();
        guard.Begin(1, DateTimeOffset.Now);
        guard.HideTaskbar();
        taskbar.FailOnShow = true;
        guard.RestoreDesktop();
        Assert.Contains(_log.Entries, e => e.Contains("réafficher la barre des tâches"));
    }

    [Fact]
    public void Rien_n_est_modifie_avant_Begin()
    {
        var (guard, taskbar, _) = Create();
        Assert.Throws<InvalidOperationException>(guard.HideTaskbar);
        Assert.True(taskbar.IsVisible);
    }

    [Fact]
    public void Le_gardien_restaure_seulement_si_la_session_n_a_pas_ete_close()
    {
        Assert.Equal(1234, Watchdog.ParentFrom(Watchdog.Arguments(1234)));
        Assert.Null(Watchdog.ParentFrom(["--demarrage"]));
        Assert.Null(Watchdog.ParentFrom([Watchdog.Argument, "abc"]));
        var state = new SessionState(1234, true, true, DateTimeOffset.Now);
        Assert.True(Watchdog.MustRestore(state, 1234));
        Assert.False(Watchdog.MustRestore(state, 99));   // autre session, relancée depuis
        Assert.False(Watchdog.MustRestore(null, 1234));  // sortie propre : fichier supprimé
        Assert.True(Watchdog.MustRestore(new SessionState(0, true, true, default), 1234)); // fichier abîmé
    }
}
