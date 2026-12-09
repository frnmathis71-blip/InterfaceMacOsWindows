using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Verger.Core.Settings;

namespace Verger.App.SettingsUi;

/// <summary>Fenêtre de réglages façon Préférences Système (RG-01) ; chaque modification est enregistrée aussitôt.</summary>
public partial class SettingsWindow : Window
{
    private readonly VergerController _controller;
    private readonly Dictionary<string, Func<FrameworkElement>> _pages;

    internal SettingsWindow(VergerController controller)
    {
        _controller = controller;
        InitializeComponent();
        DataContext = controller.Settings;
        _pages = new()
        {
            ["General"] = () => new GeneralPage(controller),
            ["Appearance"] = () => new AppearancePage(),
            ["MenuBar"] = () => new MenuBarPage(),
            ["Dock"] = () => new DockPage(controller),
            ["StartMenu"] = () => new StartMenuPage(),
            ["Widgets"] = () => new WidgetsPage(controller),
            ["Shortcuts"] = () => new ShortcutsPage(),
            ["About"] = () => new AboutPage(),
        };
        Tabs.ItemsSource = SettingsTabs.All();
        Tabs.SelectedIndex = 0;
        controller.SettingsReplaced += (_, _) => DataContext = controller.Settings;
    }

    /// <summary>Ouvre un onglet précis (ex. « Dock » depuis l'icône de notification).</summary>
    public void Show(string tabId)
    {
        Tabs.SelectedItem = Tabs.Items.Cast<SettingsTab>().First(t => t.Id == tabId);
        Show();
        Activate();
    }

    private void OnTabChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Tabs.SelectedItem is SettingsTab tab) Page.Content = _pages[tab.Id]();
    }

    private void OnSettingChanged(object? sender, DataTransferEventArgs e) => _controller.Commit();

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
}
