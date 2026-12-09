using System.Windows;
using System.Windows.Controls;

namespace Verger.App.SettingsUi;

public partial class DockPage : UserControl
{
    private readonly VergerController _controller;

    internal DockPage(VergerController controller)
    {
        _controller = controller;
        InitializeComponent();
        Refresh();
    }

    /// <summary>DK-11 : bouton « Barre Windows ».</summary>
    private void OnToggleTaskbar(object sender, RoutedEventArgs e)
    {
        _controller.ToggleTaskbar();
        Refresh();
    }

    private void Refresh()
    {
        var hidden = _controller.TaskbarHidden;
        TaskbarState.Text = Verger.Core.Localization.Strings.Get(hidden ? "Dock.TaskbarHidden" : "Dock.TaskbarVisible");
        TaskbarHint.Text = Verger.Core.Localization.Strings.Get(hidden ? "Dock.TaskbarHiddenHint" : "Dock.TaskbarVisibleHint");
        TaskbarButton.Content = Verger.Core.Localization.Strings.Get(hidden ? "Dock.ShowTaskbar" : "Dock.HideTaskbar");
    }
}
