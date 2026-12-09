using Verger.Core.Localization;
using Verger.Core.Modules;
using Verger.Core.Screens;
using Verger.Core.Settings;
using Verger.Core.Windows;

namespace Verger.App.MenuBar;

/// <summary>Une barre de menu par écran (BM-01, NF-08), recréée aux branchements, retraits et changements de résolution.</summary>
internal sealed class MenuBarModule(VergerController controller) : IVergerModule
{
    private readonly Dictionary<string, MenuBarWindow> _bars = [];

    public string Name => Strings.Get("Tab.MenuBar");

    public bool IsEnabledIn(VergerSettings settings) => settings.MenuBar.Enabled;

    public void Start()
    {
        foreach (var screen in controller.Screens!.Screens) Open(screen);
        controller.Screens.Changed += OnScreensChanged;
        controller.Windows.ForegroundChanged += OnForegroundChanged;
        controller.Status.Changed += OnStatusChanged;
        controller.SettingsChanged += OnSettingsChanged;
    }

    public void Stop()
    {
        controller.Screens!.Changed -= OnScreensChanged;
        controller.Windows.ForegroundChanged -= OnForegroundChanged;
        controller.Status.Changed -= OnStatusChanged;
        controller.SettingsChanged -= OnSettingsChanged;
        foreach (var bar in _bars.Values) bar.Close();
        _bars.Clear();
    }

    private void Open(ScreenInfo screen)
    {
        var bar = new MenuBarWindow(controller, screen);
        _bars[screen.Id] = bar;
        bar.Show();
    }

    private void OnScreensChanged(object? sender, ScreenChanges changes)
    {
        foreach (var removed in changes.Removed)
            if (_bars.Remove(removed.Id, out var bar)) bar.Close();
        foreach (var changed in changes.Changed)
            if (_bars.TryGetValue(changed.Id, out var bar)) bar.MoveTo(changed);
        foreach (var added in changes.Added) Open(added);
    }

    private void OnForegroundChanged(object? sender, WindowInfo? foreground)
    {
        var hidden = Fullscreen.ScreensToHide(foreground, controller.Screens!.Screens);
        foreach (var (id, bar) in _bars)
        {
            bar.UpdateAppName(foreground);
            bar.SetFullscreen(hidden.Contains(id));
        }
    }

    private void OnStatusChanged(object? sender, EventArgs e)
    {
        foreach (var bar in _bars.Values) bar.UpdateStatus();
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        foreach (var bar in _bars.Values)
        {
            bar.UpdateStatus();
            bar.UpdateClock();
        }
    }
}
