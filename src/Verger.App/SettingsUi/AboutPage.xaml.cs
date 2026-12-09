using System.Windows;
using System.Windows.Controls;

namespace Verger.App.SettingsUi;

public partial class AboutPage : UserControl
{
    public AboutPage()
    {
        InitializeComponent();
        Version.Text = Verger.Core.Localization.Strings.Format("About.Version", typeof(AboutPage).Assembly.GetName().Version?.ToString(3) ?? "");
    }

    private void OnOpenLog(object sender, RoutedEventArgs e) =>
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Verger.App.Services.AppPaths.Log) { UseShellExecute = true });
}
