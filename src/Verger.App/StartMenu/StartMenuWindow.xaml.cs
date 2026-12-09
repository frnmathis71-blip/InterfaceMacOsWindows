using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Verger.App.Interop;
using Verger.App.Services;
using Verger.Core.Design;
using Verger.Core.Dock;
using Verger.Core.Localization;
using Verger.Core.MenuBar;
using Verger.Core.Screens;
using Verger.Core.Settings;
using Verger.Core.StartMenu;
using Verger.Core.SystemActions;

namespace Verger.App.StartMenu;

/// <summary>Menu Démarrer de Verger (MD-03 à MD-09), sur l'écran où se trouve la souris.</summary>
public partial class StartMenuWindow : Window
{
    private const string DragFormat = "Verger.StartMenuApp";
    private readonly VergerController _controller;
    private readonly AppCatalogService _catalog;
    private readonly ScreenInfo _screen;
    private int _page;
    private bool _closing;
    private AppFolder? _openFolder;
    private Point? _dragStart;

    internal StartMenuWindow(VergerController controller, AppCatalogService catalog, ScreenInfo screen)
    {
        _controller = controller;
        _catalog = catalog;
        _screen = screen;
        InitializeComponent();
        SearchGlyph.Text = Glyphs.Search;
        BuildQuickAccess();
        Render();
        catalog.Changed += OnCatalogChanged;
        Deactivated += (_, _) => CloseMenu();
        Loaded += (_, _) =>
        {
            Activate();
            Search.Focus(); // MD-04 : la saisie va directement dans la recherche
            Animate(opening: true);
        };
    }

    private StartMenuSettings Settings => _controller.Settings.StartMenu;

    private static int Columns => (int)DesignTokens.Dimension("LaunchpadColumns");

    private static int Rows => (int)DesignTokens.Dimension("LaunchpadRows");

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        Native.MakeToolWindow(hwnd, noActivate: false);
        Backdrop.Apply(this, _controller.Theme.Current.Kind == ThemeKind.Dark, _controller.Theme.Current.HighContrast);
        var b = _screen.Bounds;
        Native.SetWindowPos(hwnd, IntPtr.Zero, b.Left, b.Top, b.Width, b.Height, 0);
    }

    private void OnCatalogChanged(object? sender, EventArgs e) => Render();

    /// <summary>Épinglées en tête (MD-05), puis dossiers et applis, page par page ; la recherche filtre la grille (MD-04).</summary>
    private void Render()
    {
        var query = Search.Text;
        Placeholder.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        PinnedGrid.Children.Clear();
        AppsGrid.Children.Clear();
        IReadOnlyList<LaunchpadTile> tiles;
        if (string.IsNullOrWhiteSpace(query))
        {
            var content = Launchpad.Build(_catalog.Apps, Settings);
            foreach (var app in content.Pinned) PinnedGrid.Children.Add(Tile(new LaunchpadTile(app, null, []), pinned: true));
            PinnedSection.Visibility = content.Pinned.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            tiles = content.All;
        }
        else
        {
            PinnedSection.Visibility = Visibility.Collapsed;
            tiles = [.. AppSearch.Filter(_catalog.Apps, query).Select(a => new LaunchpadTile(a, null, []))];
        }
        var rows = PinnedSection.Visibility == Visibility.Visible ? Rows - 2 : Rows;
        var pages = Launchpad.Pages(tiles, Columns, rows);
        _page = Math.Clamp(_page, 0, pages.Count - 1);
        foreach (var tile in pages[_page]) AppsGrid.Children.Add(Tile(tile, pinned: false));
        NoResult.Visibility = tiles.Count == 0 && query.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        NoResult.Text = Strings.Format("StartMenu.NoResult", query);
        RenderDots(pages.Count);
    }

    private void RenderDots(int count)
    {
        Dots.Items.Clear();
        if (count < 2) return;
        for (var i = 0; i < count; i++)
        {
            var index = i;
            var dot = new Ellipse
            {
                Width = DesignTokens.Dimension("Space2"), Height = DesignTokens.Dimension("Space2"), Margin = new Thickness(DesignTokens.Dimension("Space1")),
                Fill = (Brush)FindResource(i == _page ? "TextPrimaryBrush" : "TrackBackgroundBrush"), Cursor = Cursors.Hand,
            };
            dot.MouseLeftButtonUp += (_, e) => { _page = index; Render(); e.Handled = true; };
            Dots.Items.Add(dot);
        }
    }

    private LaunchpadTileView Tile(LaunchpadTile tile, bool pinned)
    {
        var view = new LaunchpadTileView(tile);
        view.MouseLeftButtonDown += (_, e) => _dragStart = e.GetPosition(this);
        view.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (_dragStart is null) return;
            _dragStart = null;
            if (tile.IsFolder) OpenFolder(tile.Folder!);
            else Launch(tile.App!);
        };
        view.MouseRightButtonUp += (_, e) => { e.Handled = true; OpenMenu(view, tile); };
        if (pinned)
        {
            // MD-05 : réorganiser les épinglées par glisser-déposer
            view.AllowDrop = true;
            view.MouseMove += (_, e) =>
            {
                if (_dragStart is not { } start || e.LeftButton != MouseButtonState.Pressed) return;
                var d = e.GetPosition(this) - start;
                if (Math.Abs(d.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(d.Y) < SystemParameters.MinimumVerticalDragDistance) return;
                _dragStart = null;
                DragDrop.DoDragDrop(view, new DataObject(DragFormat, tile.App!.Id), DragDropEffects.Move);
            };
            view.Drop += (_, e) =>
            {
                if (e.Data.GetData(DragFormat) is not string id) return;
                PinnedApps.Move(Settings.PinnedApps, id, Settings.PinnedApps.FindIndex(p => string.Equals(p, tile.App!.Id, StringComparison.OrdinalIgnoreCase)));
                _controller.Commit();
                Render();
            };
        }
        return view;
    }

    private void Launch(AppEntry app)
    {
        try
        {
            AppLauncher.Launch(app.Id);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _controller.Log.Error($"Lancement impossible : {app.Name}", ex);
        }
        CloseMenu();
    }

    private void OpenMenu(FrameworkElement target, LaunchpadTile tile)
    {
        if (tile.App is not { } app) return;
        var menu = new ContextMenu { PlacementTarget = target };
        void Add(string label, Action action)
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => { action(); _controller.Commit(); Render(); };
            menu.Items.Add(item);
        }
        var isPinned = Settings.PinnedApps.Contains(app.Id, StringComparer.OrdinalIgnoreCase);
        Add(Strings.Get(isPinned ? "StartMenu.Unpin" : "StartMenu.Pin"), () => StartMenuEdits.TogglePin(Settings, app.Id));
        Add(Strings.Get("StartMenu.AddToDock"), () => PinnedApps.Pin(_controller.Settings.Dock.PinnedApps, app.Id));
        menu.Items.Add(new Separator());
        Add(Strings.Get("StartMenu.NewFolder"), () => OpenFolder(StartMenuEdits.CreateFolder(Settings, Strings.Get("StartMenu.DefaultFolder"), app.Id)));
        foreach (var folder in Settings.Folders.Where(f => !f.Apps.Contains(app.Id, StringComparer.OrdinalIgnoreCase)))
            Add(Strings.Format("StartMenu.MoveToFolder", folder.Name), () => StartMenuEdits.AddToFolder(Settings, folder.Name, app.Id));
        if (Settings.Folders.Any(f => f.Apps.Contains(app.Id, StringComparer.OrdinalIgnoreCase)))
            Add(Strings.Get("StartMenu.RemoveFromFolder"), () => StartMenuEdits.RemoveFromFolders(Settings, app.Id));
        menu.IsOpen = true;
    }

    private void OpenFolder(AppFolder folder)
    {
        _openFolder = folder;
        FolderName.Text = folder.Name;
        FolderGrid.Children.Clear();
        var byId = _catalog.Apps.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase);
        foreach (var app in folder.Apps.Select(id => byId.GetValueOrDefault(id)).OfType<AppEntry>())
            FolderGrid.Children.Add(Tile(new LaunchpadTile(app, null, []), pinned: false));
        FolderOverlay.Visibility = Visibility.Visible;
    }

    private void OnFolderRenamed(object sender, RoutedEventArgs e)
    {
        if (_openFolder is null) return;
        StartMenuEdits.Rename(Settings, _openFolder, FolderName.Text);
        _controller.Commit();
        Render();
    }

    private void OnFolderOverlayClick(object sender, MouseButtonEventArgs e)
    {
        FolderOverlay.Visibility = Visibility.Collapsed;
        _openFolder = null;
        e.Handled = true;
    }

    private void OnFolderPanelClick(object sender, MouseButtonEventArgs e) => e.Handled = true;

    private void BuildQuickAccess()
    {
        foreach (var action in SystemActions.QuickAccess)
        {
            var glyph = action switch
            {
                SystemAction.Settings => Glyphs.Settings,
                SystemAction.Explorer => Glyphs.Folder,
                SystemAction.Sleep => Glyphs.Sleep,
                SystemAction.Restart => Glyphs.Restart,
                _ => Glyphs.Power,
            };
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            content.Children.Add(new TextBlock { Text = glyph, Style = (Style)FindResource("Icon"), Margin = new Thickness(0, 0, DesignTokens.Dimension("Space2"), 0) });
            content.Children.Add(new TextBlock { Text = SystemActions.Label(action), Style = (Style)FindResource("Text"), FontSize = DesignTokens.FontSizes["FontSettingsBody"] });
            var button = new Button { Content = content, Style = (Style)FindResource("BarButton"), Padding = new Thickness(DesignTokens.Dimension("Space4"), DesignTokens.Dimension("Space2"), DesignTokens.Dimension("Space4"), DesignTokens.Dimension("Space2")) };
            button.Click += (_, _) => { CloseMenu(); SystemActionRunner.Run(action); };
            QuickAccess.Children.Add(button);
        }
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        _page = 0;
        Render();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape: // MD-08
                if (FolderOverlay.Visibility == Visibility.Visible) FolderOverlay.Visibility = Visibility.Collapsed;
                else CloseMenu();
                e.Handled = true;
                break;
            case Key.Enter when Search.IsKeyboardFocused: // MD-04
                if (AppSearch.First(_catalog.Apps, Search.Text) is { } first) Launch(first);
                e.Handled = true;
                break;
            case Key.PageDown:
                _page++;
                Render();
                break;
            case Key.PageUp:
                _page = Math.Max(0, _page - 1);
                Render();
                break;
        }
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        _page = Math.Max(0, _page + (e.Delta < 0 ? 1 : -1));
        Render();
    }

    /// <summary>MD-08 : un clic dans le vide ferme le menu.</summary>
    private void OnBackgroundClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource == Root || e.OriginalSource == Body) CloseMenu();
    }

    internal void CloseMenu()
    {
        if (_closing) return;
        _closing = true;
        _catalog.Changed -= OnCatalogChanged;
        Animate(opening: false);
    }

    /// <summary>Ouverture et fermeture en 250 ms (charte § 6), instantanées si « Réduire les animations » est actif.</summary>
    private void Animate(bool opening)
    {
        var duration = DesignTokens.AnimationDuration("DurationLaunchpad", _controller.Theme.Current.ReduceMotion);
        if (duration == TimeSpan.Zero)
        {
            if (!opening) Close();
            return;
        }
        var fade = new DoubleAnimation(opening ? 0 : 1, opening ? 1 : 0, duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        var zoom = new DoubleAnimation(opening ? 1.04 : 1, opening ? 1 : 1.04, duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        if (!opening) fade.Completed += (_, _) => Close();
        Root.BeginAnimation(OpacityProperty, fade);
        Zoom.BeginAnimation(ScaleTransform.ScaleXProperty, zoom);
        Zoom.BeginAnimation(ScaleTransform.ScaleYProperty, zoom);
    }
}
