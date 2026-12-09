using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Verger.App.Interop;
using Verger.App.MenuBar;
using Verger.Core.Localization;
using Verger.Core.MenuBar;
using Verger.Core.Widgets;

namespace Verger.App.Widgets;

/// <summary>Contenu d'un widget ; ses mises à jour passent par <see cref="WidgetGuard"/> (NF-10).</summary>
internal abstract class WidgetView : StackPanel
{
    protected WidgetView(VergerController controller, WidgetInstance widget)
    {
        Controller = controller;
        Widget = widget;
    }

    protected VergerController Controller { get; }

    public WidgetInstance Widget { get; }

    /// <summary>Chaque seconde.</summary>
    public virtual void Tick(DateTime now) { }

    /// <summary>Toutes les 2 s (WG-09, WG-10).</summary>
    public virtual void Measure(DateTime now) { }

    /// <summary>Données lentes (météo) : au démarrage puis toutes les 30 min.</summary>
    public virtual Task LoadAsync() => Task.CompletedTask;

    public virtual void Detach() { }

    protected static TextBlock Text(string style, string text = "")
    {
        var block = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis };
        block.SetResourceReference(StyleProperty, style);
        return block;
    }

    protected static TextBlock Title(string key, string? brush = null)
    {
        var block = Text("WidgetTitle", Strings.Get(key));
        if (brush is not null) block.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return block;
    }

    protected static TextBlock Icon(string glyph, string sizeKey = "FontIcon")
    {
        var block = new TextBlock { Text = glyph };
        block.SetResourceReference(StyleProperty, "Icon");
        block.SetResourceReference(TextBlock.FontSizeProperty, sizeKey);
        return block;
    }

    protected static ProgressBar Gauge(string brush)
    {
        var bar = new ProgressBar { Margin = new Thickness(0, 4, 0, 12) };
        bar.SetResourceReference(StyleProperty, "WidgetGauge");
        bar.SetResourceReference(Control.ForegroundProperty, brush);
        return bar;
    }

    protected static DockPanel Row(UIElement left, UIElement right)
    {
        var row = new DockPanel();
        DockPanel.SetDock(right, System.Windows.Controls.Dock.Right);
        row.Children.Add(right);
        row.Children.Add(left);
        return row;
    }

    public static WidgetView Create(VergerController controller, WidgetInstance widget) => widget.Kind switch
    {
        WidgetKind.Clock => new ClockView(controller, widget),
        WidgetKind.Weather => new WeatherView(controller, widget),
        WidgetKind.Photo => new PhotoView(controller, widget),
        WidgetKind.Music => new MusicView(controller, widget),
        WidgetKind.Calendar => new CalendarView(controller, widget),
        WidgetKind.Battery => new BatteryView(controller, widget),
        WidgetKind.System => new SystemView(controller, widget),
        WidgetKind.Notes => new NotesView(controller, widget),
        _ => throw new ArgumentOutOfRangeException(nameof(widget)),
    };
}

/// <summary>WG-02.</summary>
internal sealed class ClockView : WidgetView
{
    private readonly TextBlock _time = Text("WidgetClock");
    private readonly TextBlock _date = Text("TextSecondary");

    public ClockView(VergerController controller, WidgetInstance widget) : base(controller, widget)
    {
        _date.SetResourceReference(TextBlock.FontSizeProperty, "FontTitle");
        Children.Add(_time);
        Children.Add(_date);
        Tick(DateTime.Now);
    }

    public override void Tick(DateTime now)
    {
        _time.Text = ClockText.Time(now);
        _date.Text = ClockText.Date(now);
    }
}

/// <summary>WG-03 : météo Open-Meteo de la ville choisie.</summary>
internal sealed class WeatherView : WidgetView
{
    internal static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly TextBlock _city = Text("WidgetTitle");
    private readonly TextBlock _glyph = Icon(Glyphs.Cloud, "FontTitle");
    private readonly TextBlock _temperature = Text("WidgetTemperature");
    private readonly TextBlock _description = Text("TextSecondary");
    private readonly TextBlock _maxMin = Text("TextSecondary");
    private readonly UniformGrid _hours = new() { Columns = 4, Margin = new Thickness(0, 12, 0, 0) };

    public WeatherView(VergerController controller, WidgetInstance widget) : base(controller, widget)
    {
        _city.Text = controller.Settings.Widgets.WeatherCity;
        _description.Text = Strings.Get("Widget.WeatherLoading");
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        _glyph.VerticalAlignment = VerticalAlignment.Center;
        _glyph.Margin = new Thickness(0, 0, 12, 0);
        head.Children.Add(_glyph);
        head.Children.Add(_temperature);
        Children.Add(_city);
        Children.Add(head);
        Children.Add(_description);
        Children.Add(_maxMin);
        Children.Add(_hours);
    }

    public override async Task LoadAsync()
    {
        var settings = Controller.Settings.Widgets;
        var client = new WeatherClient(Http);
        if (settings.WeatherLatitude is null || settings.WeatherLongitude is null)
        {
            var place = await client.FindCityAsync(settings.WeatherCity);
            if (place is null)
            {
                _description.Text = Strings.Format("Widget.CityNotFound", settings.WeatherCity);
                return;
            }
            (settings.WeatherCity, settings.WeatherLatitude, settings.WeatherLongitude) = (place.Name, place.Latitude, place.Longitude);
            Controller.Commit();
        }
        var report = await client.ForecastAsync(settings.WeatherCity, settings.WeatherLatitude!.Value, settings.WeatherLongitude!.Value);
        _city.Text = report.City;
        _glyph.Text = report.Glyph;
        _temperature.Text = $"{report.Temperature}°";
        _description.Text = report.Description;
        _maxMin.Text = report.MaxMin;
        _hours.Children.Clear();
        foreach (var hour in report.Hours)
        {
            var cell = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            var label = Text("TextSecondary", hour.Hour);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var temp = Text("Text", $"{hour.Temperature}°");
            temp.HorizontalAlignment = HorizontalAlignment.Center;
            cell.Children.Add(label);
            cell.Children.Add(temp);
            _hours.Children.Add(cell);
        }
    }
}

/// <summary>WG-04 : une image ou un diaporama d'un dossier.</summary>
internal sealed class PhotoView : WidgetView
{
    private readonly Image _image = new() { Stretch = Stretch.UniformToFill };
    private readonly Border _frame = new() { ClipToBounds = true };
    private readonly TextBlock _empty = Text("TextSecondary", Strings.Get("Widget.PhotoEmpty"));
    private Slideshow _slideshow = new([]);
    private string _source = "\0";
    private DateTime _shownAt;

    public PhotoView(VergerController controller, WidgetInstance widget) : base(controller, widget)
    {
        _frame.SetResourceReference(Border.CornerRadiusProperty, "RadiusTile");
        _frame.SetResourceReference(Border.BackgroundProperty, "PlaceholderBackgroundBrush");
        _frame.Height = WidgetLayout.Height(WidgetKind.Photo, widget.Size) - 40;
        _frame.Child = _image;
        _empty.TextWrapping = TextWrapping.Wrap;
        _empty.TextTrimming = TextTrimming.None;
        Children.Add(_frame);
        Children.Add(_empty);
        Tick(DateTime.Now);
    }

    public override void Tick(DateTime now)
    {
        var path = Controller.Settings.Widgets.PhotoPath;
        if (path != _source)
        {
            _source = path;
            _slideshow = Slideshow.From(path);
            Show(_slideshow.Current, now);
        }
        else if (_slideshow.Images.Count > 1 && now - _shownAt >= TimeSpan.FromSeconds(Controller.Settings.Widgets.PhotoIntervalSeconds))
        {
            Show(_slideshow.Next(), now);
        }
    }

    private void Show(string? file, DateTime now)
    {
        _shownAt = now;
        _empty.Visibility = file is null ? Visibility.Visible : Visibility.Collapsed;
        if (file is null)
        {
            _image.Source = null;
            return;
        }
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad; // ne garde pas le fichier ouvert
        bitmap.DecodePixelWidth = (int)WidgetLayout.Width(WidgetSize.Large) * 2;
        bitmap.UriSource = new Uri(file);
        bitmap.EndInit();
        bitmap.Freeze();
        _image.Source = bitmap;
    }
}

/// <summary>WG-05 : musique en cours via les contrôles média de Windows.</summary>
internal sealed class MusicView : WidgetView
{
    private readonly Image _artwork = new() { Stretch = Stretch.UniformToFill };
    private readonly TextBlock _title = Text("TextTitle");
    private readonly TextBlock _artist = Text("TextSecondary");
    private readonly TextBlock _play = Icon(Glyphs.Play);

    public MusicView(VergerController controller, WidgetInstance widget) : base(controller, widget)
    {
        var cover = new Border { Width = 56, Height = 56, Margin = new Thickness(0, 0, 12, 0), ClipToBounds = true, Child = _artwork };
        cover.SetResourceReference(Border.BackgroundProperty, "TileMusicBrush");
        cover.SetResourceReference(Border.CornerRadiusProperty, "RadiusTile");
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(_title);
        text.Children.Add(_artist);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
        buttons.Children.Add(Button(Icon(Glyphs.Previous), () => controller.Media.PreviousAsync()));
        buttons.Children.Add(Button(_play, () => controller.Media.TogglePlayPauseAsync()));
        buttons.Children.Add(Button(Icon(Glyphs.Next), () => controller.Media.NextAsync()));
        var head = new DockPanel();
        DockPanel.SetDock(cover, System.Windows.Controls.Dock.Left);
        head.Children.Add(cover);
        head.Children.Add(text);
        Children.Add(Title("Widget.Music"));
        Children.Add(head);
        Children.Add(buttons);
        controller.Media.Changed += OnMediaChanged;
        Show(controller.Media.Current);
    }

    private static Button Button(UIElement content, Func<Task> action)
    {
        var button = new Button { Content = content, Margin = new Thickness(8, 0, 8, 0) };
        button.SetResourceReference(StyleProperty, "IconButton");
        button.Click += async (_, _) => await action();
        return button;
    }

    private void OnMediaChanged(object? sender, EventArgs e) => Show(Controller.Media.Current);

    private void Show(NowPlaying? media)
    {
        _title.Text = media?.Title ?? Strings.Get("Media.Nothing");
        _artist.Text = media?.Subtitle ?? "";
        _play.Text = media?.IsPlaying == true ? Glyphs.Pause : Glyphs.Play;
        _artwork.Source = media?.Artwork is { } bytes ? ControlCenterWindow.LoadImage(bytes) : null;
    }

    public override void Detach() => Controller.Media.Changed -= OnMediaChanged;
}

/// <summary>WG-08 : calendrier du mois, jour courant en <c>Danger</c>.</summary>
internal sealed class CalendarView : WidgetView
{
    private readonly UniformGrid _grid = new() { Columns = 7 };
    private readonly TextBlock _title = Title("Widget.Calendar", "DangerBrush");
    private DateOnly _shown;

    public CalendarView(VergerController controller, WidgetInstance widget) : base(controller, widget)
    {
        Children.Add(_title);
        Children.Add(_grid);
        Tick(DateTime.Now);
    }

    public override void Tick(DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        if (today == _shown) return;
        _shown = today;
        var month = CalendarMonth.Build(today.Year, today.Month, today);
        _title.Text = month.Title;
        _grid.Children.Clear();
        foreach (var header in month.DayHeaders) _grid.Children.Add(Cell(header, "TextSecondary", false));
        foreach (var day in month.Weeks.SelectMany(w => w)) _grid.Children.Add(Cell(day?.ToString() ?? "", "Text", day == month.Today));
    }

    private static UIElement Cell(string text, string style, bool today)
    {
        var block = Text(style, text);
        block.HorizontalAlignment = HorizontalAlignment.Center;
        block.VerticalAlignment = VerticalAlignment.Center;
        var cell = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Child = block, Margin = new Thickness(0, 1, 0, 1) };
        if (today)
        {
            cell.SetResourceReference(Border.BackgroundProperty, "DangerBrush");
            block.SetResourceReference(TextBlock.ForegroundProperty, "TextOnAccentBrush");
        }
        return cell;
    }
}

/// <summary>WG-09 : niveau de batterie et charge en cours.</summary>
internal sealed class BatteryView : WidgetView
{
    private readonly TextBlock _percent = Text("WidgetTemperature");
    private readonly TextBlock _glyph = Icon("", "FontTitle");
    private readonly ProgressBar _gauge = Gauge("SuccessBrush");
    private readonly TextBlock _state = Text("TextSecondary");

    public BatteryView(VergerController controller, WidgetInstance widget) : base(controller, widget)
    {
        _glyph.VerticalAlignment = VerticalAlignment.Center;
        _glyph.Margin = new Thickness(12, 0, 0, 0);
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(_percent);
        head.Children.Add(_glyph);
        Children.Add(Title("Widget.Battery"));
        Children.Add(head);
        Children.Add(_gauge);
        Children.Add(_state);
        Measure(DateTime.Now);
    }

    public override void Measure(DateTime now)
    {
        var status = Controller.Status;
        _percent.Text = status.HasBattery ? SystemMetrics.Percent(status.BatteryPercent) : "—";
        _glyph.Text = status.HasBattery ? Glyphs.Battery(status.BatteryPercent, status.Charging) : "";
        _gauge.Value = status.HasBattery ? status.BatteryPercent : 0;
        _state.Text = SystemMetrics.BatteryState(status.HasBattery, status.Charging);
    }
}

/// <summary>WG-10 : processeur et mémoire, toutes les 2 s.</summary>
internal sealed class SystemView : WidgetView
{
    private readonly TextBlock _cpu = Text("TextSecondary");
    private readonly ProgressBar _cpuGauge = Gauge("AccentBrush");
    private readonly TextBlock _memory = Text("TextSecondary");
    private readonly ProgressBar _memoryGauge = Gauge("MemoryBrush");
    private (ulong Idle, ulong Kernel, ulong User)? _last;

    public SystemView(VergerController controller, WidgetInstance widget) : base(controller, widget)
    {
        Children.Add(Title("Widget.System"));
        Children.Add(Row(Text("Text", Strings.Get("Widget.Cpu")), _cpu));
        Children.Add(_cpuGauge);
        Children.Add(Row(Text("Text", Strings.Get("Widget.Memory")), _memory));
        Children.Add(_memoryGauge);
        Measure(DateTime.Now);
    }

    public override void Measure(DateTime now)
    {
        if (Native.GetSystemTimes(out var idle, out var kernel, out var user))
        {
            var sample = (idle.Value, kernel.Value, user.Value);
            var cpu = _last is { } last ? SystemMetrics.CpuPercent(last, sample) : 0;
            _last = sample;
            _cpu.Text = SystemMetrics.Percent(cpu);
            _cpuGauge.Value = cpu;
        }
        var memory = new Native.MEMORYSTATUSEX { dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Native.MEMORYSTATUSEX>() };
        if (Native.GlobalMemoryStatusEx(ref memory))
        {
            var used = memory.ullTotalPhys - memory.ullAvailPhys;
            _memory.Text = SystemMetrics.Memory(used, memory.ullTotalPhys);
            _memoryGauge.Value = memory.dwMemoryLoad;
        }
    }
}

/// <summary>WG-11 : bloc de notes, enregistré une seconde après la dernière frappe et à la fermeture.</summary>
internal sealed class NotesView : WidgetView
{
    private readonly TextBox _text = new();
    private readonly NotesAutoSave _autoSave = new(TimeSpan.FromSeconds(1));

    public NotesView(VergerController controller, WidgetInstance widget) : base(controller, widget)
    {
        _text.SetResourceReference(StyleProperty, "WidgetNotes");
        _text.Text = controller.Settings.Widgets.NotesText;
        _text.ToolTip = Strings.Get("Widget.NotesPlaceholder");
        _text.TextChanged += (_, _) => _autoSave.Changed(_text.Text, DateTime.Now);
        Children.Add(Title("Widget.Notes", "WarningBrush"));
        Children.Add(_text);
    }

    public override void Tick(DateTime now) => Save(_autoSave.Due(now));

    public override void Detach() => Save(_autoSave.Flush());

    private void Save(string? text)
    {
        if (text is null) return;
        Controller.Settings.Widgets.NotesText = text;
        Controller.Commit();
    }
}
