using System.Windows;
using System.Windows.Controls;

namespace Verger.App.SettingsUi;

public partial class GeneralPage : UserControl
{
    private readonly VergerController _controller;

    internal GeneralPage(VergerController controller)
    {
        _controller = controller;
        InitializeComponent();
    }

    private void OnExport(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { FileName = "reglages-verger.json", Filter = Verger.Core.Localization.Strings.Get("General.JsonFilter") };
        if (dialog.ShowDialog() == true) _controller.ExportSettings(dialog.FileName);
    }

    private void OnImport(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Verger.Core.Localization.Strings.Get("General.JsonFilter") };
        if (dialog.ShowDialog() != true) return;
        if (!_controller.ImportSettings(dialog.FileName))
            MessageBox.Show(Verger.Core.Localization.Strings.Get("General.ImportError"), Verger.Core.Localization.Strings.Get("App.Name"), MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
