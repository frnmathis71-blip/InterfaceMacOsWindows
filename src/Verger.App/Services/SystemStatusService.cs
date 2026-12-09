using System.Management;
using System.Windows.Threading;
using Verger.App.Interop;
using Windows.Devices.Radios;
using Windows.Networking.Connectivity;
using Windows.UI.Shell;

namespace Verger.App.Services;

/// <summary>Batterie, Wi-Fi, volume, Bluetooth, luminosité, Ne pas déranger : lecture et commande (BM-06, BM-07, WG-09).</summary>
internal sealed class SystemStatusService : IDisposable
{
    private readonly DispatcherTimer _timer;

    public SystemStatusService()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += (_, _) => Refresh();
        NetworkInformation.NetworkStatusChanged += OnNetworkChanged;
        Refresh();
        _timer.Start();
    }

    public bool HasBattery { get; private set; }
    public int BatteryPercent { get; private set; }
    public bool Charging { get; private set; }
    public bool WifiConnected { get; private set; }
    public string? WifiNetwork { get; private set; }
    public int WifiBars { get; private set; }
    public double Volume { get; private set; }
    public bool Muted { get; private set; }

    public event EventHandler? Changed;

    public void Refresh()
    {
        if (Native.GetSystemPowerStatus(out var power))
        {
            HasBattery = (power.BatteryFlag & 128) == 0 && power.BatteryLifePercent <= 100;
            BatteryPercent = power.BatteryLifePercent;
            Charging = power.ACLineStatus == 1;
        }
        if (CoreAudio.Read() is var (level, muted))
        {
            Volume = level;
            Muted = muted;
        }
        ReadNetwork();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ReadNetwork()
    {
        try
        {
            var profile = NetworkInformation.GetInternetConnectionProfile();
            WifiConnected = profile?.IsWlanConnectionProfile == true;
            WifiNetwork = WifiConnected ? profile!.WlanConnectionProfileDetails.GetConnectedSsid() : null;
            WifiBars = WifiConnected ? Math.Min(3, (int)Math.Ceiling((profile!.GetSignalBars() ?? 5) * 3 / 5.0)) : 0;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or UnauthorizedAccessException)
        {
            WifiConnected = false;
        }
    }

    private void OnNetworkChanged(object sender) => _timer.Dispatcher.BeginInvoke(Refresh);

    public static void SetVolume(double level) => CoreAudio.Set(level);

    /// <summary>Wi-Fi et Bluetooth : API Radios de Windows (l'utilisateur garde la main dans Paramètres).</summary>
    public static async Task<bool?> RadioState(RadioKind kind)
    {
        var radio = (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == kind);
        return radio is null ? null : radio.State == Windows.Devices.Radios.RadioState.On;
    }

    public static async Task SetRadio(RadioKind kind, bool on)
    {
        if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed) return;
        var radio = (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == kind);
        if (radio is not null) await radio.SetStateAsync(on ? Windows.Devices.Radios.RadioState.On : Windows.Devices.Radios.RadioState.Off);
    }

    /// <summary>Ne pas déranger : session de concentration de Windows 11 (FocusSessionManager).</summary>
    public static bool DoNotDisturb => FocusSessionManager.IsSupported && FocusSessionManager.GetDefault().IsFocusActive;

    public static void SetDoNotDisturb(bool on)
    {
        if (!FocusSessionManager.IsSupported) return;
        var manager = FocusSessionManager.GetDefault();
        if (on) manager.TryStartFocusSession();
        else manager.DeactivateFocus();
    }

    /// <summary>Luminosité de l'écran intégré (WMI) ; null sur un écran externe.</summary>
    public static double? Brightness()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("root\\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness");
            foreach (ManagementObject item in searcher.Get()) return Convert.ToDouble(item["CurrentBrightness"], System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (ManagementException)
        {
        }
        return null;
    }

    public static void SetBrightness(double level)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods");
            foreach (ManagementObject item in searcher.Get())
                item.InvokeMethod("WmiSetBrightness", [(uint)1, (byte)Math.Clamp(level, 0, 100)]);
        }
        catch (ManagementException)
        {
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        NetworkInformation.NetworkStatusChanged -= OnNetworkChanged;
    }
}
