using Verger.Core.Localization;

namespace Verger.Core.MenuBar;

/// <summary>BM-07 : état du Centre de contrôle (Wi-Fi, Bluetooth, volume, luminosité, mode sombre, Ne pas déranger, musique).</summary>
public sealed record ControlCenterState
{
    public bool WifiOn { get; init; }
    public string? WifiNetwork { get; init; }
    public bool BluetoothOn { get; init; }
    public bool DoNotDisturb { get; init; }
    public bool DarkMode { get; init; }
    public double Brightness { get; init; } = 100;
    public bool BrightnessAvailable { get; init; } = true;
    public double Volume { get; init; } = 50;
    public bool Muted { get; init; }
    public NowPlaying? Media { get; init; }

    public string WifiSubtitle => WifiOn ? WifiNetwork ?? Strings.Get("State.On") : Strings.Get("State.Off");
    public string BluetoothSubtitle => Strings.Get(BluetoothOn ? "State.On" : "State.Off");
    public string DoNotDisturbSubtitle => Strings.Get(DoNotDisturb ? "State.On" : "State.Off");
    public string DarkModeSubtitle => Strings.Get(DarkMode ? "State.On" : "State.Off");

    public static double ClampLevel(double value) => Math.Clamp(Math.Round(value), 0, 100);
}

/// <summary>Morceau en cours (BM-07, WG-05), lu dans les contrôles média de Windows.</summary>
public sealed record NowPlaying(string Title, string Artist, bool IsPlaying, byte[]? Artwork = null, double Progress = 0)
{
    public string Subtitle => string.IsNullOrWhiteSpace(Artist) ? Strings.Get("Media.UnknownArtist") : Artist;
}
