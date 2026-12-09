using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Verger.App.Services;
using Verger.Core.Localization;
using Verger.Core.MenuBar;
using Verger.Core.Screens;
using Verger.Core.Settings;
using Windows.Devices.Radios;

namespace Verger.App.MenuBar;

/// <summary>BM-07 : Wi-Fi, Bluetooth, Ne pas déranger, mode sombre, luminosité, volume, lecture musicale.</summary>
public partial class ControlCenterWindow : Window
{
    private readonly VergerController _controller;
    private readonly ScreenInfo _screen;
    private bool _loading = true;

    internal ControlCenterWindow(VergerController controller, ScreenInfo screen)
    {
        _controller = controller;
        _screen = screen;
        InitializeComponent();
        WifiIcon.Text = Core.MenuBar.Glyphs.Wifi[3];
        BluetoothIcon.Text = Core.MenuBar.Glyphs.Bluetooth;
        DndIcon.Text = Core.MenuBar.Glyphs.DoNotDisturb;
        DarkIcon.Text = Core.MenuBar.Glyphs.DarkMode;
        Deactivated += (_, _) => Close();
        Loaded += async (_, _) => await LoadStateAsync();
        controller.Media.Changed += OnMediaChanged;
        Closed += (_, _) => controller.Media.Changed -= OnMediaChanged;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // Sous la barre, aligné à droite de l'écran (pixels physiques → DIP de cet écran).
        var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)!;
        var toDip = source.CompositionTarget!.TransformFromDevice;
        var topRight = toDip.Transform(new Point(_screen.Bounds.Right, _screen.Bounds.Top + MenuBarLayout.HeightPixels(_screen.Scale)));
        Left = topRight.X - Width - 8;
        Top = topRight.Y;
    }

    private async Task LoadStateAsync()
    {
        var status = _controller.Status;
        var brightness = SystemStatusService.Brightness();
        var state = new ControlCenterState
        {
            WifiOn = await SystemStatusService.RadioState(RadioKind.WiFi) ?? status.WifiConnected,
            WifiNetwork = status.WifiNetwork,
            BluetoothOn = await SystemStatusService.RadioState(RadioKind.Bluetooth) ?? false,
            DoNotDisturb = SystemStatusService.DoNotDisturb,
            DarkMode = _controller.Theme.Current.Kind == Core.Design.ThemeKind.Dark,
            Brightness = brightness ?? 100,
            BrightnessAvailable = brightness is not null,
            Volume = status.Volume,
            Muted = status.Muted,
            Media = _controller.Media.Current,
        };
        Show(state);
        _loading = false;
    }

    private void Show(ControlCenterState state)
    {
        WifiToggle.IsChecked = state.WifiOn;
        WifiState.Text = state.WifiSubtitle;
        BluetoothToggle.IsChecked = state.BluetoothOn;
        BluetoothState.Text = state.BluetoothSubtitle;
        DndToggle.IsChecked = state.DoNotDisturb;
        DndState.Text = state.DoNotDisturbSubtitle;
        DarkToggle.IsChecked = state.DarkMode;
        DarkState.Text = state.DarkModeSubtitle;
        BrightnessTile.Visibility = state.BrightnessAvailable ? Visibility.Visible : Visibility.Collapsed;
        BrightnessSlider.Value = state.Brightness;
        VolumeSlider.Value = state.Muted ? 0 : state.Volume;
        ShowMedia(state.Media);
    }

    private void ShowMedia(NowPlaying? media)
    {
        MediaTitle.Text = media?.Title ?? Strings.Get("Media.Nothing");
        MediaArtist.Text = media?.Subtitle ?? "";
        PlayGlyph.Text = media?.IsPlaying == true ? Core.MenuBar.Glyphs.Pause : Core.MenuBar.Glyphs.Play;
        Artwork.Source = media?.Artwork is { } bytes ? LoadImage(bytes) : null;
    }

    internal static BitmapImage LoadImage(byte[] bytes)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = new MemoryStream(bytes);
        image.EndInit();
        image.Freeze();
        return image;
    }

    private void OnMediaChanged(object? sender, EventArgs e) => ShowMedia(_controller.Media.Current);

    private async void OnWifi(object sender, RoutedEventArgs e)
    {
        await SystemStatusService.SetRadio(RadioKind.WiFi, WifiToggle.IsChecked == true);
        WifiState.Text = Strings.Get(WifiToggle.IsChecked == true ? "State.On" : "State.Off");
    }

    private async void OnBluetooth(object sender, RoutedEventArgs e)
    {
        await SystemStatusService.SetRadio(RadioKind.Bluetooth, BluetoothToggle.IsChecked == true);
        BluetoothState.Text = Strings.Get(BluetoothToggle.IsChecked == true ? "State.On" : "State.Off");
    }

    private void OnDoNotDisturb(object sender, RoutedEventArgs e)
    {
        SystemStatusService.SetDoNotDisturb(DndToggle.IsChecked == true);
        DndState.Text = Strings.Get(DndToggle.IsChecked == true ? "State.On" : "State.Off");
    }

    /// <summary>Le mode sombre bascule le thème de Verger (le thème de Windows n'est jamais modifié).</summary>
    private void OnDarkMode(object sender, RoutedEventArgs e)
    {
        _controller.Settings.Appearance.Theme = DarkToggle.IsChecked == true ? ThemePreference.Dark : ThemePreference.Light;
        _controller.Commit();
        DarkState.Text = Strings.Get(DarkToggle.IsChecked == true ? "State.On" : "State.Off");
    }

    private void OnBrightness(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loading) SystemStatusService.SetBrightness(ControlCenterState.ClampLevel(e.NewValue));
    }

    private void OnVolume(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loading) SystemStatusService.SetVolume(ControlCenterState.ClampLevel(e.NewValue));
    }

    private async void OnPlayPause(object sender, RoutedEventArgs e) => await _controller.Media.TogglePlayPauseAsync();
}
