using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Verger.App.Interop;
using Verger.App.Services;
using Verger.Core.Design;
using Verger.Core.Dock;
using Verger.Core.Screens;
using Verger.Core.Settings;

namespace Verger.App.Dock;

/// <summary>Le Dock d'un écran (DK-01 à DK-12).</summary>
public partial class DockWindow : Window
{
    private const string DragFormat = "Verger.DockItem";
    private readonly VergerController _controller;
    private readonly DispatcherTimer _autoHideTimer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(150) };
    private readonly AutoHideState _autoHide = new(TimeSpan.FromMilliseconds(500));
    private IntPtr _hwnd;
    private bool _reserved;
    private bool _menuOpen;
    private Point? _dragStart;
    private DockEdgeWindow? _edge;

    internal DockWindow(VergerController controller, ScreenInfo screen)
    {
        _controller = controller;
        Screen = screen;
        InitializeComponent();
        _autoHideTimer.Tick += (_, _) => UpdateAutoHide(pointerAtEdge: false);
        Drop += OnDrop;
        DragOver += OnDragOver;
    }

    internal ScreenInfo Screen { get; private set; }

    private DockSettings Settings => _controller.Settings.Dock;
    private bool Vertical => Settings.Position != DockPosition.Bottom;
    private bool ReduceMotion => _controller.Theme.Current.ReduceMotion;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        Native.MakeToolWindow(_hwnd, noActivate: true);
        Place();
    }

    internal void MoveTo(ScreenInfo screen)
    {
        Screen = screen;
        Place();
    }

    /// <summary>Position collée au bord choisi, centrée (DK-01) ; bande réservée si le Dock reste affiché.</summary>
    internal void Place()
    {
        if (_hwnd == IntPtr.Zero) return;
        var vertical = Vertical;
        Icons.Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal;
        var margin = DesignTokens.Dimension("DockBottomMargin");
        Plate.HorizontalAlignment = Settings.Position switch { DockPosition.Left => HorizontalAlignment.Left, DockPosition.Right => HorizontalAlignment.Right, _ => HorizontalAlignment.Center };
        Plate.VerticalAlignment = vertical ? VerticalAlignment.Center : VerticalAlignment.Bottom;
        Plate.Margin = Settings.Position switch { DockPosition.Left => new Thickness(margin, 0, 0, 0), DockPosition.Right => new Thickness(0, 0, margin, 0), _ => new Thickness(0, 0, 0, margin) };
        var padding = DesignTokens.Dimension("DockPadding");
        Plate.Padding = new Thickness(padding);
        if (vertical) Plate.Width = DockLayout.Thickness(Settings.IconSize); else Plate.Height = DockLayout.Thickness(Settings.IconSize);
        if (vertical) Plate.ClearValue(HeightProperty); else Plate.ClearValue(WidthProperty);

        var thickness = (int)Math.Round(DockLayout.WindowThickness(Settings.IconSize, Settings.Magnification) * Screen.Scale);
        var b = Screen.Bounds;
        var (x, y, w, h) = Settings.Position switch
        {
            DockPosition.Left => (b.Left, b.Top, thickness, b.Height),
            DockPosition.Right => (b.Right - thickness, b.Top, thickness, b.Height),
            _ => (b.Left, b.Bottom - thickness, b.Width, thickness),
        };
        Native.SetWindowPos(_hwnd, IntPtr.Zero, x, y, w, h, Native.SWP_NOACTIVATE);
        Reserve(!Settings.AutoHide);
        ConfigureAutoHide();
    }

    private void Reserve(bool reserve)
    {
        var data = new Native.APPBARDATA { cbSize = Marshal.SizeOf<Native.APPBARDATA>(), hWnd = _hwnd };
        if (!reserve)
        {
            if (_reserved) _controller.AppBars.Release(_hwnd);
            _reserved = false;
            return;
        }
        if (!_reserved)
        {
            _controller.Guard.NoteWorkAreaReserved();
            Native.SHAppBarMessage(Native.ABM_NEW, ref data);
            _controller.AppBars.Track(_hwnd);
            _reserved = true;
        }
        var band = DockLayout.ReservedBand(Screen, Settings.Position, Settings.IconSize);
        data.uEdge = Settings.Position switch { DockPosition.Left => 0u, DockPosition.Right => 2u, _ => Native.ABE_BOTTOM };
        data.rc = new Native.RECT { Left = band.Left, Top = band.Top, Right = band.Right, Bottom = band.Bottom };
        Native.SHAppBarMessage(Native.ABM_QUERYPOS, ref data);
        Native.SHAppBarMessage(Native.ABM_SETPOS, ref data);
    }

    /// <summary>Affiche les icônes (DK-02) ; l'appli lancée rebondit.</summary>
    internal void Show(IReadOnlyList<DockItem> items, string? bounceId = null)
    {
        Icons.Children.Clear();
        foreach (var item in items)
        {
            var view = new DockIconView(item, Settings.IconSize, Vertical, _controller.Theme.Current.Kind);
            if (item.Kind != DockItemKind.Separator)
            {
                view.Margin = Vertical ? new Thickness(0, 0, 0, DesignTokens.Dimension("DockItemSpacing")) : new Thickness(0, 0, DesignTokens.Dimension("DockItemSpacing"), 0);
                view.MouseLeftButtonDown += (_, e) => _dragStart = e.GetPosition(this);
                view.MouseLeftButtonUp += (_, _) => OnClick(view);
                view.MouseMove += (_, e) => StartDrag(view, e);
                view.MouseRightButtonUp += (_, _) => OpenMenu(view);
                view.AllowDrop = item.Kind == DockItemKind.Trash;
            }
            else
            {
                view.Margin = Vertical ? new Thickness(0, 0, 0, DesignTokens.Dimension("DockItemSpacing")) : new Thickness(0, 0, DesignTokens.Dimension("DockItemSpacing"), 0);
            }
            Icons.Children.Add(view);
            if (bounceId is not null && item.Id == bounceId && Settings.AnimateLaunch && !ReduceMotion) view.Bounce();
        }
        if (Icons.Children.Count > 0 && Icons.Children[^1] is FrameworkElement last) last.Margin = new Thickness(0);
    }

    private IEnumerable<DockIconView> Views => Icons.Children.OfType<DockIconView>();

    // DK-03 : loupe progressive au survol
    private void OnIconsMouseMove(object sender, MouseEventArgs e)
    {
        if (Settings.Magnification <= 1) return;
        ResourceWatch.Animating = true; // NF-01 : budget processeur « en animation »
        var position = e.GetPosition(Plate);
        var along = Vertical ? position.Y : position.X;
        // Position ramenée au Dock au repos, centré sur le même milieu.
        var rest = DockLayout.Length(Views.Count(), Views.Count(v => v.Item.Kind == DockItemKind.Separator), Settings.IconSize);
        var current = Vertical ? Plate.ActualHeight : Plate.ActualWidth;
        var pointer = along - (current - rest) / 2;
        var scales = Magnification.Scales(Views.Count(), pointer, Settings.IconSize, DesignTokens.Dimension("DockItemSpacing"), Settings.Magnification);
        var i = 0;
        foreach (var view in Views) view.SetScale(scales[i++], TimeSpan.Zero);
    }

    private void OnIconsMouseLeave(object sender, MouseEventArgs e)
    {
        ResourceWatch.Animating = false;
        var duration = DesignTokens.AnimationDuration("DurationMagnify", ReduceMotion);
        foreach (var view in Views) view.SetScale(1, duration);
    }

    // DK-04 : clic
    private void OnClick(DockIconView view)
    {
        if (_dragStart is null) return;
        _dragStart = null;
        var item = view.Item;
        switch (DockClick.Decide(item, _controller.Windows.Foreground?.Handle ?? 0))
        {
            case DockClickAction.Launch:
                if (Settings.AnimateLaunch && !ReduceMotion) view.Bounce();
                Try(() => AppLauncher.Launch(item.Id));
                break;
            case DockClickAction.Activate:
                if (DockClick.Target(item) is { } target) AppLauncher.Activate(target);
                break;
            case DockClickAction.Minimize:
                if (DockClick.Target(item) is { } active) AppLauncher.Minimize(active);
                break;
            case DockClickAction.OpenStartMenu:
                _controller.RequestStartMenu(Screen);
                break;
            case DockClickAction.OpenTrash:
                Try(AppLauncher.OpenTrash);
                break;
        }
    }

    private void Try(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            _controller.Log.Error("Action du Dock impossible.", ex);
        }
    }

    // DK-05 : clic droit
    private void OpenMenu(DockIconView view)
    {
        var entries = DockContextMenu.Build(view.Item);
        if (entries.Count == 0) return;
        var menu = new ContextMenu { PlacementTarget = view, Placement = Vertical ? System.Windows.Controls.Primitives.PlacementMode.Right : System.Windows.Controls.Primitives.PlacementMode.Top };
        foreach (var entry in entries)
        {
            if (entry is null)
            {
                menu.Items.Add(new Separator());
                continue;
            }
            var item = new MenuItem { Header = entry.Label };
            item.Click += (_, _) => Execute(view.Item, entry);
            menu.Items.Add(item);
        }
        _menuOpen = true;
        menu.Closed += (_, _) => _menuOpen = false;
        menu.IsOpen = true;
    }

    private void Execute(DockItem item, DockMenuEntry entry)
    {
        var pinned = Settings.PinnedApps;
        switch (entry.Command)
        {
            case DockMenuCommand.KeepInDock: PinnedApps.Pin(pinned, item.Id); _controller.Commit(); break;
            case DockMenuCommand.RemoveFromDock: PinnedApps.Unpin(pinned, item.Id); _controller.Commit(); break;
            case DockMenuCommand.ShowInExplorer: Try(() => AppLauncher.ShowInExplorer(item.Id)); break;
            case DockMenuCommand.FocusWindow: if (entry.Window is { } w) AppLauncher.Activate(w); break;
            case DockMenuCommand.Quit: AppLauncher.Quit(item.Windows); break;
            case DockMenuCommand.EmptyTrash: AppLauncher.EmptyTrash(); break;
        }
    }

    // DK-06 : glisser-déposer pour réordonner ou épingler ; DK-07 : Corbeille
    private void StartDrag(DockIconView view, MouseEventArgs e)
    {
        if (_dragStart is not { } start || e.LeftButton != MouseButtonState.Pressed || view.Item.Kind != DockItemKind.App) return;
        var delta = e.GetPosition(this) - start;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        _dragStart = null;
        DragDrop.DoDragDrop(view, new DataObject(DragFormat, view.Item.Id), DragDropEffects.Move);
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DragFormat) ? DragDropEffects.Move
            : e.Data.GetDataPresent(DataFormats.FileDrop) ? (OverTrash(e) ? DragDropEffects.Move : DragDropEffects.Link)
            : DragDropEffects.None;
        e.Handled = true;
    }

    private bool OverTrash(DragEventArgs e) =>
        Views.Any(v => v.Item.Kind == DockItemKind.Trash && v.InputHitTest(e.GetPosition(v)) is not null);

    private void OnDrop(object sender, DragEventArgs e)
    {
        var pinned = Settings.PinnedApps;
        var index = DropIndex(e);
        if (e.Data.GetData(DragFormat) is string id)
        {
            PinnedApps.Move(pinned, id, index);
            _controller.Commit();
            return;
        }
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
        if (OverTrash(e))
        {
            if (Trash.Accepts(files)) Try(() => AppLauncher.Recycle(files));
            return;
        }
        foreach (var file in files.Where(PinnedApps.CanPin)) PinnedApps.Pin(pinned, file, index++);
        _controller.Commit();
    }

    /// <summary>Rang d'insertion parmi les applis épinglées, d'après la position du pointeur.</summary>
    private int DropIndex(DragEventArgs e)
    {
        var index = 0;
        foreach (var view in Views.Where(v => v.Item.IsPinned && v.Item.Kind == DockItemKind.App))
        {
            var p = e.GetPosition(view);
            if ((Vertical ? p.Y : p.X) < (Vertical ? view.ActualHeight : view.ActualWidth) / 2) break;
            index++;
        }
        return index;
    }

    // DK-08 : masquage automatique
    private void ConfigureAutoHide()
    {
        if (Settings.AutoHide)
        {
            _edge ??= new DockEdgeWindow(Screen, Settings.Position, () => UpdateAutoHide(pointerAtEdge: true));
            _edge.Place(Screen, Settings.Position);
            _autoHideTimer.Start();
        }
        else
        {
            _autoHideTimer.Stop();
            _edge?.Close();
            _edge = null;
            _autoHide.Update(false, false, false, false, DateTime.Now);
            SlideTo(visible: true);
        }
    }

    private void UpdateAutoHide(bool pointerAtEdge)
    {
        if (_autoHide.Update(Settings.AutoHide, pointerAtEdge, Plate.IsMouseOver, _menuOpen, DateTime.Now))
            SlideTo(_autoHide.Visible);
        if (_autoHide.Visible) _autoHideTimer.Start();
    }

    private void SlideTo(bool visible)
    {
        var distance = visible ? 0 : DockLayout.WindowThickness(Settings.IconSize, Settings.Magnification);
        var (property, value) = Settings.Position switch
        {
            DockPosition.Left => (TranslateTransform.XProperty, -distance),
            DockPosition.Right => (TranslateTransform.XProperty, distance),
            _ => (TranslateTransform.YProperty, distance),
        };
        var duration = DesignTokens.AnimationDuration("DurationDockHide", ReduceMotion);
        Slide.BeginAnimation(property, duration == TimeSpan.Zero ? null : new DoubleAnimation(value, duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
        if (duration == TimeSpan.Zero) Slide.SetValue(property, value);
        if (_edge is not null) _edge.Visibility = visible ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>NF-09 : une appli en plein écran sur cet écran (jeu, vidéo) passe devant ; le Dock s'efface.</summary>
    internal void SetFullscreen(bool fullscreen)
    {
        Visibility = fullscreen ? Visibility.Hidden : Visibility.Visible;
        if (_edge is not null) _edge.Visibility = fullscreen || _autoHide.Visible ? Visibility.Collapsed : Visibility.Visible;
    }

    protected override void OnClosed(EventArgs e)
    {
        _autoHideTimer.Stop();
        _edge?.Close();
        if (_reserved) _controller.AppBars.Release(_hwnd);
        base.OnClosed(e);
    }
}
