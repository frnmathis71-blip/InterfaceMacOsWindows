using Verger.App.Interop;
using Verger.App.Services;
using Verger.Core.Localization;
using Verger.Core.Modules;
using Verger.Core.Screens;
using Verger.Core.Settings;

namespace Verger.App.StartMenu;

/// <summary>Menu Démarrer perso : touche Windows (MD-01, MD-11), icône du Dock (MD-10), écran de la souris (MD-09).</summary>
internal sealed class StartMenuModule(VergerController controller) : IVergerModule
{
    private readonly AppCatalogService _catalog = new(controller.Log);
    private KeyboardHook? _hook;
    private StartMenuWindow? _window;

    public string Name => Strings.Get("Tab.StartMenu");

    public bool IsEnabledIn(VergerSettings settings) => true;

    public void Start()
    {
        _ = _catalog.RefreshAsync(force: true);
        controller.StartMenuRequested += OnRequested;
        controller.SettingsChanged += OnSettingsChanged;
        ApplyHook();
    }

    public void Stop()
    {
        controller.StartMenuRequested -= OnRequested;
        controller.SettingsChanged -= OnSettingsChanged;
        _hook?.Dispose();
        _hook = null;
        _window?.CloseMenu();
    }

    /// <summary>MD-11 : sans interception, aucun hook n'est posé et la touche Windows garde son comportement d'origine.</summary>
    private void ApplyHook()
    {
        var wanted = controller.Settings.StartMenu.InterceptWindowsKey && !controller.IsPaused;
        if (wanted && _hook is null)
        {
            _hook = new KeyboardHook(() => OnRequested(this, null));
            if (!_hook.Installed) controller.Log.Error("Hook clavier non installé : la touche Windows garde son effet d'origine.");
        }
        else if (!wanted && _hook is not null)
        {
            _hook.Dispose();
            _hook = null;
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs e) => ApplyHook();

    private void OnRequested(object? sender, ScreenInfo? screen)
    {
        if (_window is not null)
        {
            _window.CloseMenu(); // une seconde pression referme le menu
            return;
        }
        Native.GetCursorPos(out var cursor);
        screen ??= ScreenChanges.At(controller.Screens!.Screens, cursor.X, cursor.Y);
        _ = _catalog.RefreshAsync();
        _window = new StartMenuWindow(controller, _catalog, screen);
        _window.Closed += (_, _) => _window = null;
        _window.Show();
    }
}
