using System.Windows.Threading;
using Verger.App.Services;
using Verger.Core.Dock;
using Verger.Core.Localization;
using Verger.Core.Modules;
using Verger.Core.Screens;
using Verger.Core.Settings;
using Verger.Core.Windows;

namespace Verger.App.Dock;

/// <summary>Le Dock sur l'écran principal, ou sur chaque écran (DK-12) ; mis à jour quand les fenêtres changent.</summary>
internal sealed class DockModule(VergerController controller) : IVergerModule
{
    private readonly Dictionary<string, DockWindow> _docks = [];
    private readonly BadgeService _badges = new();
    private readonly DispatcherTimer _refresh = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(150) };
    private string _layoutKey = "";

    public string Name => Strings.Get("Tab.Dock");

    public bool IsEnabledIn(VergerSettings settings) => settings.Dock.Enabled;

    public void Start()
    {
        _refresh.Tick += OnRefreshTick;
        Rebuild();
        controller.Screens!.Changed += OnScreensChanged;
        controller.Windows.WindowsChanged += OnWindowsChanged;
        controller.Windows.ForegroundChanged += OnForegroundChanged;
        controller.SettingsChanged += OnSettingsChanged;
        controller.Theme.ThemeChanged += OnSettingsChanged;
        _badges.Changed += OnWindowsChanged;
        _ = StartBadgesAsync();
    }

    public void Stop()
    {
        _refresh.Stop();
        _refresh.Tick -= OnRefreshTick;
        controller.Screens!.Changed -= OnScreensChanged;
        controller.Windows.WindowsChanged -= OnWindowsChanged;
        controller.Windows.ForegroundChanged -= OnForegroundChanged;
        controller.SettingsChanged -= OnSettingsChanged;
        controller.Theme.ThemeChanged -= OnSettingsChanged;
        _badges.Changed -= OnWindowsChanged;
        foreach (var dock in _docks.Values) dock.Close();
        _docks.Clear();
    }

    private async Task StartBadgesAsync()
    {
        try
        {
            await _badges.StartAsync();
        }
        catch (Exception ex)
        {
            controller.Log.Info($"Pastilles de notification indisponibles : {ex.Message}");
        }
    }

    private void Rebuild()
    {
        var settings = controller.Settings.Dock;
        var wanted = DockLayout.Screens(controller.Screens!.Screens, settings.ShowOnAllScreens).ToDictionary(s => s.Id);
        foreach (var id in _docks.Keys.Where(id => !wanted.ContainsKey(id)).ToList())
        {
            _docks[id].Close();
            _docks.Remove(id);
        }
        foreach (var (id, screen) in wanted)
        {
            if (_docks.TryGetValue(id, out var dock))
            {
                dock.MoveTo(screen);
                continue;
            }
            dock = new DockWindow(controller, screen);
            _docks[id] = dock;
            dock.Show();
        }
        _layoutKey = LayoutKey(settings);
        Refresh();
    }

    private static string LayoutKey(DockSettings s) => $"{s.IconSize}|{s.Magnification}|{s.AutoHide}|{s.ShowOnAllScreens}|{s.Position}";

    private void Refresh()
    {
        var counts = _badges.CountsByName;
        var items = DockModel.Build(controller.Settings.Dock.PinnedApps, WindowTracker.Enumerate(), AppLauncher.DisplayName)
            .Select(i => counts.TryGetValue(i.Name, out var n) ? i with { Badge = n } : i)
            .ToList();
        foreach (var dock in _docks.Values) dock.Show(items);
    }

    private void OnRefreshTick(object? sender, EventArgs e)
    {
        _refresh.Stop();
        Refresh();
    }

    private void OnWindowsChanged(object? sender, EventArgs e)
    {
        _refresh.Stop();
        _refresh.Start();
    }

    private void OnScreensChanged(object? sender, ScreenChanges changes) => Rebuild();

    /// <summary>NF-09 : rien au-dessus d'une appli en plein écran.</summary>
    private void OnForegroundChanged(object? sender, WindowInfo? foreground)
    {
        var hidden = Fullscreen.ScreensToHide(foreground, controller.Screens!.Screens);
        foreach (var (id, dock) in _docks) dock.SetFullscreen(hidden.Contains(id));
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        if (LayoutKey(controller.Settings.Dock) != _layoutKey)
        {
            foreach (var dock in _docks.Values) dock.Place();
            Rebuild();
        }
        else
        {
            Refresh();
        }
    }
}
