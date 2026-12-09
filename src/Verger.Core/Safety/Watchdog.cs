namespace Verger.Core.Safety;

/// <summary>
/// Gardien lancé à côté de Verger (« Verger.exe --gardien &lt;pid&gt; ») : quand le processus principal
/// disparaît, même tué brutalement, il rend le bureau si la session n'a pas été close (NF-04).
/// </summary>
public static class Watchdog
{
    public const string Argument = "--gardien";

    public static string[] Arguments(int parentProcessId) => [Argument, parentProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture)];

    /// <summary>Lit l'identifiant du processus à surveiller dans la ligne de commande, ou null.</summary>
    public static int? ParentFrom(IReadOnlyList<string> args)
    {
        for (var i = 0; i < args.Count - 1; i++)
            if (args[i] == Argument && int.TryParse(args[i + 1], out var pid) && pid > 0)
                return pid;
        return null;
    }

    /// <summary>Après la fin du processus surveillé : faut-il restaurer le bureau ?</summary>
    public static bool MustRestore(SessionState? state, int watchedProcessId) =>
        state is not null && (state.ProcessId == watchedProcessId || state.ProcessId == 0);
}
