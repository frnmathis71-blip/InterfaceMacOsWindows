using System.Diagnostics;
using Verger.App.Interop;
using Verger.Core.SystemActions;

namespace Verger.App.Services;

/// <summary>BM-03 / MD-07 : exécute une action système avec les commandes standard de Windows.</summary>
internal static class SystemActionRunner
{
    public static void Run(SystemAction action)
    {
        if (action == SystemAction.Sleep)
        {
            Native.SetSuspendState(hibernate: false, force: false, disableWakeEvent: false);
            return;
        }
        var command = SystemActions.Command(action)!;
        Process.Start(new ProcessStartInfo(command.FileName, command.Arguments) { UseShellExecute = true, CreateNoWindow = true });
    }
}
