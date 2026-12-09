using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Verger.App.Services;
using Verger.Core.Localization;
using Verger.Core.Logging;
using Verger.Core.Safety;

namespace Verger.App;

/// <summary>Point d'entrée de Verger : appli principale, ou gardien de sortie sûre (« --gardien &lt;pid&gt; »).</summary>
public partial class App : Application
{
    private readonly FileLog _log = new(AppPaths.Log);
    private VergerController? _controller;
    private Mutex? _instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (Watchdog.ParentFrom(e.Args) is int parent)
        {
            RunWatchdog(parent);
            return;
        }

        _instance = new Mutex(initiallyOwned: true, @"Local\Verger.Instance", out var first);
        if (!first)
        {
            MessageBox.Show(Strings.Get("Error.AlreadyRunning"), Strings.Get("App.Name"));
            Shutdown();
            return;
        }

        // NF-04 / NF-10 : toute erreur est consignée ; un plantage rend toujours le bureau.
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            _log.Error("Erreur fatale.", args.ExceptionObject as Exception);
            _controller?.Guard.RestoreDesktop();
        };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => _controller?.Guard.RestoreDesktop();
        SessionEnding += (_, _) => _controller?.Guard.RestoreDesktop();

        _controller = new VergerController(_log);
        Modules.ModuleCatalog.Register(_controller);
        _controller.Start();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Une erreur d'interface (un widget, par exemple) ne doit arrêter ni la barre ni le Dock (NF-10).
        _log.Error("Erreur d'interface interceptée.", e.Exception);
        e.Handled = true;
    }

    /// <summary>Gardien : attend la fin de Verger, même tué, puis rend le bureau si la session n'a pas été close.</summary>
    private void RunWatchdog(int parent)
    {
        var thread = new Thread(() =>
        {
            try
            {
                using var process = Process.GetProcessById(parent);
                process.WaitForExit();
            }
            catch (ArgumentException)
            {
                // Processus déjà terminé.
            }
            if (Watchdog.MustRestore(ShellStateGuard.ReadState(AppPaths.Session), parent))
                new ShellStateGuard(AppPaths.Session, new Win32Taskbar(), new AppBarRegistry(), _log).RecoverPreviousSession();
            Dispatcher.BeginInvoke(Shutdown);
        }) { IsBackground = true, Name = "Gardien Verger" };
        thread.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        base.OnExit(e);
    }
}
