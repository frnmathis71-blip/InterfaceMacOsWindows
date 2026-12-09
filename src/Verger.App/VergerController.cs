using System.Windows.Threading;
using System.Diagnostics;
using System.Windows;
using Verger.App.Services;
using Verger.App.SettingsUi;
using Verger.Core.Input;
using Verger.Core.Logging;
using Verger.Core.Modules;
using Verger.Core.Safety;
using Verger.Core.Dock;
using Verger.Core.Settings;
using Verger.Core.Startup;
using Verger.Core.Tray;

namespace Verger.App;

/// <summary>
/// Racine de composition : réglages, sortie sûre, thème, écrans, raccourcis, icône de notification et
/// modules visibles. Chaque élément visible ne parle à Windows qu'à travers un service (architecture 3 couches).
/// </summary>
internal sealed class VergerController : IDisposable
{
    private readonly SettingsStore _store;
    private readonly StartupRegistration _startup = new(new RegistryRunKey());
    private readonly List<IVergerModule> _modules = [];
    private ThemeManager? _theme;
    private HotkeyService? _hotkeys;
    private TrayIconService? _tray;
    private SettingsWindow? _settingsWindow;
    private WindowTracker? _windows;
    private SystemStatusService? _status;
    private ResourceWatch? _resources;
    private bool _quitting;

    public VergerController(ILog log)
    {
        Log = log;
        _store = new SettingsStore(AppPaths.Settings, log);
        Settings = _store.Load();
        AppBars = new AppBarRegistry();
        Guard = new ShellStateGuard(AppPaths.Session, new Win32Taskbar(), AppBars, log);
        Modules = new ModuleHost(_modules, log);
    }

    public ILog Log { get; }
    public VergerSettings Settings { get; private set; }
    public ShellStateGuard Guard { get; }
    public AppBarRegistry AppBars { get; }
    public ModuleHost Modules { get; }
    public ScreenService? Screens { get; private set; }
    public WindowTracker Windows => _windows ?? throw new InvalidOperationException("Verger n'est pas démarré.");
    public SystemStatusService Status => _status ?? throw new InvalidOperationException("Verger n'est pas démarré.");
    public MediaService Media { get; } = new();
    public ThemeManager Theme => _theme ?? throw new InvalidOperationException("Verger n'est pas démarré.");
    public bool TaskbarHidden => Guard.TaskbarHidden;
    public bool IsPaused => Modules.IsPaused;

    public event EventHandler? SettingsChanged;
    public event EventHandler? SettingsReplaced;

    /// <summary>Ouverture du menu Démarrer demandée (icône du Dock MD-10, touche Windows MD-01) ; null = écran de la souris.</summary>
    public event EventHandler<Core.Screens.ScreenInfo?>? StartMenuRequested;

    public void RequestStartMenu(Core.Screens.ScreenInfo? screen = null) => StartMenuRequested?.Invoke(this, screen);

    /// <summary>Ajoute un élément visible (barre, Dock, widgets, menu Démarrer) avant <see cref="Start"/>.</summary>
    public void AddModule(IVergerModule module) => _modules.Add(module);

    public void Start()
    {
        Guard.RecoverPreviousSession();
        Guard.Begin(Environment.ProcessId, DateTimeOffset.Now);
        StartWatchdog();

        _theme = new ThemeManager(Settings.Appearance.Theme);
        Screens = new ScreenService();
        _windows = new WindowTracker();
        _status = new SystemStatusService();
        _ = StartMediaAsync();
        _startup.Apply(Settings.General.LaunchAtStartup, AppPaths.Executable);

        _hotkeys = new HotkeyService();
        if (!KeyGesture.TryParse(Settings.General.EmergencyHotkey, out var emergency) || !_hotkeys.Register(emergency, Quit))
            Log.Error($"Raccourci d'urgence « {Settings.General.EmergencyHotkey} » indisponible.");

        Modules.Apply(Settings);
        ApplyTaskbarPolicy(); // après le démarrage des modules : seulement si le Dock est bien là
        _tray = new TrayIconService(this);
        Log.Info("Verger démarré.");
        _resources = new ResourceWatch(Log);
        // NF-03 : mesuré quand le répartiteur n'a plus rien à afficher, donc barre et Dock rendus.
        Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () => _resources?.ReportStartup());
    }

    /// <summary>Enregistre les réglages modifiés et les applique aussitôt.</summary>
    public void Commit()
    {
        _store.Save(Settings);
        _theme?.SetPreference(Settings.Appearance.Theme);
        _startup.Apply(Settings.General.LaunchAtStartup, AppPaths.Executable);
        Modules.Apply(Settings);
        KeepTaskbarWithoutDock();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ExportSettings(string path) => _store.Export(Settings, path);

    public bool ImportSettings(string path)
    {
        try
        {
            Settings = _store.Import(path);
        }
        catch (InvalidDataException ex)
        {
            Log.Error($"Import refusé : {path}", ex);
            return false;
        }
        SettingsReplaced?.Invoke(this, EventArgs.Empty);
        Commit();
        return true;
    }

    public void Execute(TrayCommand command)
    {
        switch (command)
        {
            case TrayCommand.OpenSettings: OpenSettings(); break;
            case TrayCommand.ToggleTaskbar: ToggleTaskbar(); break;
            case TrayCommand.TogglePause: TogglePause(); break;
            case TrayCommand.Quit: Quit(); break;
        }
    }

    public void OpenSettings(string tab = "General")
    {
        _settingsWindow ??= new SettingsWindow(this);
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show(tab);
    }

    /// <summary>DK-11 : réaffiche ou masque la barre des tâches Windows à la demande.</summary>
    public void ToggleTaskbar() => Guard.ToggleTaskbar();

    /// <summary>RG-06 : la pause retire les éléments de Verger et rend la barre des tâches.</summary>
    public void TogglePause()
    {
        if (Modules.IsPaused)
        {
            Modules.Resume(Settings);
            ApplyTaskbarPolicy();
        }
        else
        {
            Modules.Pause(Settings);
            Guard.ShowTaskbar();
        }
    }

    /// <summary>Quitter (ou raccourci d'urgence RG-07) : arrêt des modules puis bureau Windows rendu intact (NF-04).</summary>
    public void Quit()
    {
        if (_quitting) return;
        _quitting = true;
        Modules.StopAll();
        Guard.RestoreDesktop();
        Log.Info("Verger fermé, bureau Windows restauré.");
        Dispose();
        Application.Current.Shutdown();
    }

    /// <summary>DK-09 : barre des tâches masquée par défaut tant que le Dock est affiché.</summary>
    private void ApplyTaskbarPolicy()
    {
        if (TaskbarPolicy.ShouldHide(Settings, DockRunning, Modules.IsPaused)) Guard.HideTaskbar();
        else KeepTaskbarWithoutDock();
    }

    private bool DockRunning => Modules.IsRunning(m => m is Dock.DockModule);

    /// <summary>Sans Dock (désactivé, en panne ou en pause), la barre des tâches Windows revient toujours.</summary>
    private void KeepTaskbarWithoutDock()
    {
        if (!Guard.TaskbarHidden || DockRunning) return;
        Log.Info("Dock absent : barre des tâches Windows réaffichée.");
        Guard.ShowTaskbar();
    }

    private async Task StartMediaAsync()
    {
        try
        {
            await Media.StartAsync();
        }
        catch (Exception ex)
        {
            Log.Error("Contrôles média de Windows indisponibles.", ex);
        }
    }

    private void StartWatchdog()
    {
        try
        {
            var info = new ProcessStartInfo(AppPaths.Executable) { UseShellExecute = false };
            foreach (var arg in Watchdog.Arguments(Environment.ProcessId)) info.ArgumentList.Add(arg);
            Process.Start(info);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log.Error("Gardien de sortie sûre non lancé.", ex);
        }
    }

    public void Dispose()
    {
        _resources?.Dispose();
        _resources = null;
        _tray?.Dispose();
        _hotkeys?.Dispose();
        _windows?.Dispose();
        _status?.Dispose();
        _windows = null;
        _status = null;
        Screens?.Dispose();
        _theme?.Dispose();
        _tray = null;
        _hotkeys = null;
        Screens = null;
        _theme = null;
    }
}
