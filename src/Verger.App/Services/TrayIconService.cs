using System.Windows.Controls;
using System.Windows.Media.Imaging;
using H.NotifyIcon;
using Verger.Core.Localization;
using Verger.Core.Tray;

namespace Verger.App.Services;

/// <summary>Icône de la zone de notification (RG-06) : Réglages, Barre Windows (DK-11), Pause, Quitter.</summary>
internal sealed class TrayIconService : IDisposable
{
    private readonly TaskbarIcon _icon;
    private readonly VergerController _controller;

    public TrayIconService(VergerController controller)
    {
        _controller = controller;
        var menu = new ContextMenu();
        menu.Opened += (_, _) => Fill(menu);
        Fill(menu);
        _icon = new TaskbarIcon
        {
            ToolTipText = Strings.Get("Tray.Tooltip"),
            IconSource = new BitmapImage(new Uri("pack://application:,,,/Assets/verger.ico")),
            ContextMenu = menu,
        };
        _icon.TrayMouseDoubleClick += (_, _) => controller.OpenSettings();
        _icon.ForceCreate(enablesEfficiencyMode: false);
    }

    private void Fill(ContextMenu menu)
    {
        menu.Items.Clear();
        foreach (var item in TrayMenu.Build(!_controller.TaskbarHidden, _controller.IsPaused))
        {
            if (item.Command == TrayCommand.Quit) menu.Items.Add(new Separator());
            var entry = new MenuItem { Header = item.Label };
            var command = item.Command;
            entry.Click += (_, _) => _controller.Execute(command);
            menu.Items.Add(entry);
        }
    }

    public void Dispose() => _icon.Dispose();
}
