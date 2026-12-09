using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using Verger.App.Interop;
using Verger.App.Services;
using Verger.Core.MenuBar;
using Verger.Core.Screens;
using Verger.Core.SystemActions;
using Verger.Core.Windows;

namespace Verger.App.MenuBar;

/// <summary>Barre de menu d'un écran (BM-01 à BM-08), qui réserve sa bande d'écran via l'API AppBar (BM-02).</summary>
public partial class MenuBarWindow : Window
{
    private static readonly uint CallbackMessage = Native.RegisterWindowMessage("VergerAppBar");
    private const int ABN_POSCHANGED = 1, ABN_FULLSCREENAPP = 2;
    private readonly VergerController _controller;
    private readonly DispatcherTimer _clock = new(DispatcherPriority.Background);
    private IntPtr _hwnd;
    private bool _registered;

    internal MenuBarWindow(VergerController controller, ScreenInfo screen)
    {
        _controller = controller;
        Screen = screen;
        InitializeComponent();
        ControlCenterGlyph.Text = Glyphs.ControlCenter;
        BuildMenus();
        _clock.Tick += (_, _) => UpdateClock();
        UpdateClock();
        UpdateStatus();
        UpdateAppName(controller.Windows.Foreground);
    }

    internal ScreenInfo Screen { get; private set; }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        Native.MakeToolWindow(_hwnd, noActivate: true);
        HwndSource.FromHwnd(_hwnd)!.AddHook(WndProc);
        Backdrop.Apply(this, _controller.Theme.Current.Kind == Core.Design.ThemeKind.Dark, _controller.Theme.Current.HighContrast);
        Reserve();
    }

    /// <summary>BM-02 : réserve la bande du haut de l'écran ; les fenêtres maximisées s'arrêtent dessous.</summary>
    private void Reserve()
    {
        var band = MenuBarLayout.Band(Screen);
        var data = new Native.APPBARDATA { cbSize = Marshal.SizeOf<Native.APPBARDATA>(), hWnd = _hwnd, uCallbackMessage = CallbackMessage, uEdge = Native.ABE_TOP };
        if (!_registered)
        {
            _controller.Guard.NoteWorkAreaReserved(); // noté avant d'agir : la sortie sûre saura le défaire
            Native.SHAppBarMessage(Native.ABM_NEW, ref data);
            _controller.AppBars.Track(_hwnd);
            _registered = true;
        }
        data.rc = new Native.RECT { Left = band.Left, Top = band.Top, Right = band.Right, Bottom = band.Bottom };
        Native.SHAppBarMessage(Native.ABM_QUERYPOS, ref data);
        data.rc.Bottom = data.rc.Top + band.Height;
        Native.SHAppBarMessage(Native.ABM_SETPOS, ref data);
        Native.SetWindowPos(_hwnd, IntPtr.Zero, data.rc.Left, data.rc.Top, data.rc.Right - data.rc.Left, band.Height, Native.SWP_NOACTIVATE);
    }

    internal void MoveTo(ScreenInfo screen)
    {
        Screen = screen;
        if (_hwnd != IntPtr.Zero) Reserve();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == CallbackMessage)
        {
            if (wParam.ToInt32() == ABN_POSCHANGED) Reserve();
            if (wParam.ToInt32() == ABN_FULLSCREENAPP) SetFullscreen(lParam != IntPtr.Zero);
            handled = true;
        }
        return IntPtr.Zero;
    }

    /// <summary>BM-08 / NF-09 : la barre de cet écran se masque quand une appli y est en plein écran.</summary>
    internal void SetFullscreen(bool fullscreen)
    {
        var hide = fullscreen && _controller.Settings.MenuBar.HideInFullscreen;
        if (hide && IsVisible) Hide();
        else if (!hide && !IsVisible) Show();
    }

    private void BuildMenus()
    {
        foreach (var menu in GenericMenus.All)
        {
            var button = new ToggleButton { Content = menu.Title, Style = (Style)FindResource("BarButton") };
            var context = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
            foreach (var entry in menu.Entries)
            {
                if (entry is null)
                {
                    context.Items.Add(new Separator());
                    continue;
                }
                var item = new MenuItem { Header = entry.Label, InputGestureText = entry.Gesture.ToString() };
                var gesture = entry.Gesture;
                item.Click += (_, _) => InputSender.SendTo(_controller.Windows.LastExternal, gesture);
                context.Items.Add(item);
            }
            context.Closed += (_, _) => button.IsChecked = false;
            button.Click += (_, _) => context.IsOpen = true;
            Menus.Items.Add(button);
        }
    }

    private void OnLogoClick(object sender, RoutedEventArgs e)
    {
        var context = new ContextMenu { PlacementTarget = Logo, Placement = PlacementMode.Bottom };
        foreach (var action in SystemActions.LogoMenu)
        {
            if (action is not { } a)
            {
                context.Items.Add(new Separator());
                continue;
            }
            var item = new MenuItem { Header = SystemActions.Label(a) };
            item.Click += (_, _) => SystemActionRunner.Run(a);
            context.Items.Add(item);
        }
        context.IsOpen = true;
    }

    private void OnOpenControlCenter(object sender, RoutedEventArgs e)
    {
        ControlCenterButton.IsChecked = true;
        var window = new ControlCenterWindow(_controller, Screen);
        window.Closed += (_, _) => ControlCenterButton.IsChecked = false;
        window.Show();
    }

    private void OnClockClick(object sender, RoutedEventArgs e) => SystemActionRunner.Run(SystemAction.Settings);

    internal void UpdateAppName(WindowInfo? foreground)
    {
        if (foreground is not null) AppName.Text = AppNames.Resolve(foreground);
    }

    internal void UpdateStatus()
    {
        var settings = _controller.Settings.MenuBar;
        var status = _controller.Status;
        Wifi.Visibility = settings.ShowWifi ? Visibility.Visible : Visibility.Collapsed;
        Volume.Visibility = settings.ShowVolume ? Visibility.Visible : Visibility.Collapsed;
        Battery.Visibility = settings.ShowBattery && status.HasBattery ? Visibility.Visible : Visibility.Collapsed;
        WifiGlyph.Text = StatusFormat.WifiGlyph(status.WifiConnected, status.WifiBars);
        VolumeGlyph.Text = StatusFormat.VolumeGlyph(status.Volume, status.Muted);
        BatteryText.Text = StatusFormat.Percent(status.BatteryPercent);
        BatteryGlyph.Text = Glyphs.Battery(status.BatteryPercent, status.Charging);
    }

    /// <summary>BM-06 : date et heure au format choisi ; réveil une fois par minute (ou par seconde si le format en affiche).</summary>
    internal void UpdateClock()
    {
        var now = DateTime.Now;
        var format = _controller.Settings.MenuBar.ClockFormat;
        Clock.Text = StatusFormat.Clock(now, format);
        _clock.Interval = format.Contains('s', StringComparison.Ordinal) ? TimeSpan.FromSeconds(1) - TimeSpan.FromMilliseconds(now.Millisecond) : StatusFormat.UntilNextMinute(now);
        _clock.Start();
    }

    protected override void OnClosed(EventArgs e)
    {
        _clock.Stop();
        if (_registered) _controller.AppBars.Release(_hwnd);
        base.OnClosed(e);
    }
}
