using System.Windows.Threading;
using Verger.Core.Localization;
using Verger.Core.Modules;
using Verger.Core.Screens;
using Verger.Core.Settings;
using Verger.Core.Widgets;

namespace Verger.App.Widgets;

/// <summary>WG-01 à WG-11 : une fenêtre par widget, mises à jour isolées les unes des autres (NF-10).</summary>
internal sealed class WidgetsModule(VergerController controller) : IVergerModule
{
    private readonly Dictionary<string, WidgetWindow> _windows = [];
    private readonly WidgetGuard _guard = new(controller.Log);
    private readonly DispatcherTimer _second = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _measure = new(DispatcherPriority.Background) { Interval = SystemMetrics.RefreshInterval };
    private readonly DispatcherTimer _weather = new(DispatcherPriority.Background) { Interval = WeatherClient.RefreshInterval };
    private string _weatherKey = "";

    public string Name => Strings.Get("Tab.Widgets");

    public bool IsEnabledIn(VergerSettings settings) => settings.Widgets.Enabled;

    public void Start()
    {
        var settings = controller.Settings.Widgets;
        if (settings.Instances is null)
        {
            settings.Instances = WidgetLayout.Default(Primary());
            controller.Commit();
        }
        _second.Tick += OnSecond;
        _measure.Tick += OnMeasure;
        _weather.Tick += OnWeather;
        controller.Screens!.Changed += OnScreensChanged;
        controller.SettingsChanged += OnSettingsChanged;
        controller.SettingsReplaced += OnSettingsChanged;
        Sync();
        _second.Start();
        _measure.Start();
        _weather.Start();
    }

    public void Stop()
    {
        _second.Stop();
        _measure.Stop();
        _weather.Stop();
        _second.Tick -= OnSecond;
        _measure.Tick -= OnMeasure;
        _weather.Tick -= OnWeather;
        controller.Screens!.Changed -= OnScreensChanged;
        controller.SettingsChanged -= OnSettingsChanged;
        controller.SettingsReplaced -= OnSettingsChanged;
        foreach (var window in _windows.Values.ToList()) Close(window);
        _windows.Clear();
    }

    private ScreenInfo Primary() => controller.Screens!.Screens.First(s => s.IsPrimary);

    /// <summary>Ouvre, ferme ou recrée les fenêtres d'après les réglages (WG-07 : ajout et retrait depuis les réglages).</summary>
    private void Sync()
    {
        var instances = controller.Settings.Widgets.Instances ?? [];
        var wanted = instances.ToDictionary(w => w.Id);
        foreach (var (id, window) in _windows.ToList())
        {
            if (wanted.TryGetValue(id, out var instance) && ReferenceEquals(instance, window.Widget) && window.IsSized(instance.Size))
                continue;
            Close(window);
            _windows.Remove(id);
        }
        foreach (var instance in instances.Where(i => !_windows.ContainsKey(i.Id))) Open(instance);
        var weatherKey = $"{controller.Settings.Widgets.WeatherCity}|{controller.Settings.Widgets.WeatherLatitude}|{controller.Settings.Widgets.WeatherLongitude}";
        if (weatherKey != _weatherKey)
        {
            _weatherKey = weatherKey;
            OnWeather(null, EventArgs.Empty);
        }
    }

    private void Open(WidgetInstance instance)
    {
        WidgetWindow? window = null;
        var ok = _guard.Run(instance, () =>
        {
            var (screen, x, y) = WidgetLayout.Place(instance, controller.Screens!.Screens);
            window = new WidgetWindow(controller, instance, screen, x, y) { ScreenProvider = () => controller.Screens!.Screens };
            window.Moved += OnMoved;
            window.SizeRequested += OnSizeRequested;
            window.RemoveRequested += OnRemoveRequested;
            window.Show();
        });
        if (ok && window is not null)
        {
            _windows[instance.Id] = window;
            if (instance.Kind == WidgetKind.Weather) _ = LoadAsync(window);
        }
    }

    private void Close(WidgetWindow window)
    {
        window.Moved -= OnMoved;
        window.SizeRequested -= OnSizeRequested;
        window.RemoveRequested -= OnRemoveRequested;
        _guard.Run(window.Widget, window.View.Detach);
        window.Close();
    }

    private void OnMoved(WidgetWindow window, ScreenInfo screen, double x, double y)
    {
        WidgetLayout.Move(window.Widget, screen.Id, x, y);
        controller.Commit();
    }

    private void OnSizeRequested(WidgetWindow window, WidgetSize size)
    {
        window.Widget.Size = size;
        controller.Commit();
    }

    private void OnRemoveRequested(WidgetWindow window)
    {
        controller.Settings.Widgets.Instances?.Remove(window.Widget);
        controller.Commit();
    }

    private void OnSettingsChanged(object? sender, EventArgs e) => Sync();

    /// <summary>NF-08 : écran débranché ou résolution changée → widgets ramenés dans un écran visible.</summary>
    private void OnScreensChanged(object? sender, ScreenChanges changes)
    {
        foreach (var window in _windows.Values)
        {
            var (screen, x, y) = WidgetLayout.Place(window.Widget, controller.Screens!.Screens);
            window.MoveTo(screen, x, y);
        }
    }

    private void OnSecond(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        foreach (var window in _windows.Values) Report(window, _guard.Run(window.Widget, () => window.View.Tick(now)));
    }

    private void OnMeasure(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        foreach (var window in _windows.Values) Report(window, _guard.Run(window.Widget, () => window.View.Measure(now)));
    }

    private void OnWeather(object? sender, EventArgs e)
    {
        foreach (var window in _windows.Values.Where(w => w.Widget.Kind == WidgetKind.Weather)) _ = LoadAsync(window);
    }

    private async Task LoadAsync(WidgetWindow window) => Report(window, await _guard.RunAsync(window.Widget, window.View.LoadAsync));

    private void Report(WidgetWindow window, bool ok) => window.ShowError(ok ? null : _guard.Error(window.Widget.Id));
}
