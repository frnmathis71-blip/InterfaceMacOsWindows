using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace Verger.App.Services;

/// <summary>DK-10 : nombre de notifications par appli, quand Windows les fournit (accès accordé par l'utilisateur).</summary>
internal sealed class BadgeService
{
    private UserNotificationListener? _listener;

    public IReadOnlyDictionary<string, int> CountsByName { get; private set; } = new Dictionary<string, int>();

    public event EventHandler? Changed;

    public async Task StartAsync()
    {
        var listener = UserNotificationListener.Current;
        if (await listener.RequestAccessAsync() != UserNotificationListenerAccessStatus.Allowed) return;
        _listener = listener;
        await RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        if (_listener is null) return;
        var notifications = await _listener.GetNotificationsAsync(NotificationKinds.Toast);
        CountsByName = notifications
            .GroupBy(n => n.AppInfo?.DisplayInfo?.DisplayName ?? "", StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Key.Length > 0)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
