using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Verger.App.Widgets;
using Verger.Core.Localization;
using Verger.Core.Widgets;

namespace Verger.App.SettingsUi;

/// <summary>WG-07 : ajout et retrait des widgets, taille (WG-06), ville de la météo (WG-03), cadre photo (WG-04).</summary>
public partial class WidgetsPage : UserControl
{
    private readonly VergerController _controller;

    internal WidgetsPage(VergerController controller)
    {
        _controller = controller;
        InitializeComponent();
        City.Text = controller.Settings.Widgets.WeatherCity;
        foreach (var kind in WidgetLayout.Catalog)
        {
            var button = new Button { Content = "+ " + WidgetLayout.Title(kind), Margin = new Thickness(4) };
            button.SetResourceReference(StyleProperty, "SecondaryButton");
            button.Click += (_, _) => Add(kind);
            Catalog.Children.Add(button);
        }
        controller.SettingsChanged += OnSettingsChanged;
        Unloaded += (_, _) => controller.SettingsChanged -= OnSettingsChanged;
        Refresh();
    }

    private List<WidgetInstance> Instances => _controller.Settings.Widgets.Instances ??= [];

    private void OnSettingsChanged(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        Placed.Children.Clear();
        if (Instances.Count == 0)
        {
            Placed.Children.Add(Row(Label(Strings.Get("Widgets.None")), null, last: true));
            return;
        }
        for (var i = 0; i < Instances.Count; i++)
        {
            var widget = Instances[i];
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            var group = new Border();
            group.SetResourceReference(StyleProperty, "SegmentedGroup");
            var segments = new StackPanel { Orientation = Orientation.Horizontal };
            segments.Children.Add(Segment(widget, WidgetSize.Small, "Widget.Small"));
            segments.Children.Add(Segment(widget, WidgetSize.Large, "Widget.Large"));
            group.Child = segments;
            actions.Children.Add(group);
            var remove = new Button { Content = Strings.Get("Widget.Remove"), Margin = new Thickness(12, 0, 0, 0) };
            remove.SetResourceReference(StyleProperty, "SecondaryButton");
            remove.Click += (_, _) =>
            {
                Instances.Remove(widget);
                _controller.Commit();
            };
            actions.Children.Add(remove);
            Placed.Children.Add(Row(Label(WidgetLayout.Title(widget.Kind)), actions, last: i == Instances.Count - 1));
        }
    }

    private static TextBlock Label(string text)
    {
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        label.SetResourceReference(StyleProperty, "SettingsLabel");
        return label;
    }

    private static Border Row(UIElement label, UIElement? right, bool last)
    {
        var panel = new DockPanel();
        if (right is not null)
        {
            DockPanel.SetDock(right, System.Windows.Controls.Dock.Right);
            panel.Children.Add(right);
        }
        panel.Children.Add(label);
        var row = new Border { Child = panel };
        row.SetResourceReference(StyleProperty, last ? "SettingsRowLast" : "SettingsRow");
        return row;
    }

    private RadioButton Segment(WidgetInstance widget, WidgetSize size, string key)
    {
        var radio = new RadioButton { Content = Strings.Get(key), GroupName = "Size" + widget.Id, IsChecked = widget.Size == size };
        radio.SetResourceReference(StyleProperty, "Segment");
        radio.Checked += (_, _) =>
        {
            if (widget.Size == size) return;
            widget.Size = size;
            _controller.Commit();
        };
        return radio;
    }

    private void Add(WidgetKind kind)
    {
        var screen = _controller.Screens!.Screens.First(s => s.IsPrimary);
        WidgetLayout.Add(Instances, kind, screen);
        _controller.Commit();
    }

    /// <summary>WG-03 : la ville est cherchée par le géocodage d'Open-Meteo.</summary>
    private async void OnValidateCity(object sender, RoutedEventArgs e)
    {
        var settings = _controller.Settings.Widgets;
        try
        {
            var place = await new WeatherClient(WeatherView.Http).FindCityAsync(City.Text);
            if (place is null)
            {
                CityHint.Text = Strings.Format("Widget.CityNotFound", City.Text.Trim());
                return;
            }
            (settings.WeatherCity, settings.WeatherLatitude, settings.WeatherLongitude) = (place.Name, place.Latitude, place.Longitude);
            City.Text = place.Name;
            CityHint.Text = Strings.Format("Widgets.CityFound", place.Name);
            _controller.Commit();
        }
        catch (Exception ex)
        {
            _controller.Log.Error("Recherche de la ville impossible.", ex);
            CityHint.Text = Strings.Get("Widget.Error");
        }
    }

    private void OnBrowsePhoto(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = Strings.Get("Widgets.PhotoPath") };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        _controller.Settings.Widgets.PhotoPath = dialog.FolderName;
        _controller.Commit();
        PhotoPath.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
    }
}
