using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using Verger.App.Interop;
using Verger.Core.Localization;
using Verger.Core.Screens;
using Verger.Core.Widgets;

namespace Verger.App.Widgets;

/// <summary>
/// Fenêtre d'un widget (WG-01) : posée sur le bureau, toujours derrière les fenêtres ouvertes,
/// déplaçable à la souris (WG-06), avec un menu contextuel taille / retrait.
/// </summary>
internal sealed class WidgetWindow : Window
{
    private readonly Border _card = new();
    private readonly TextBlock _error = new() { TextWrapping = TextWrapping.Wrap };
    private IntPtr _hwnd;
    private ScreenInfo _screen;
    private double _x, _y;

    public WidgetWindow(VergerController controller, WidgetInstance widget, ScreenInfo screen, double x, double y)
    {
        Widget = widget;
        (_screen, _x, _y) = (screen, x, y);
        View = WidgetView.Create(controller, widget);
        _builtSize = widget.Size;
        Title = WidgetLayout.Title(widget.Kind);
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        SizeToContent = SizeToContent.Height;
        Width = WidgetLayout.Width(widget.Size);
        SetResourceReference(FontFamilyProperty, "FontFamily");
        _card.SetResourceReference(StyleProperty, "WidgetCard");
        _error.SetResourceReference(StyleProperty, "TextSecondary");
        _card.Child = View;
        Content = _card;
        ContextMenu = BuildMenu();
        MouseLeftButtonDown += OnMouseDown;
    }

    public WidgetInstance Widget { get; }

    public WidgetView View { get; }

    private readonly WidgetSize _builtSize;

    /// <summary>Vrai si la fenêtre a été construite pour cette taille ; sinon le module la recrée.</summary>
    public bool IsSized(WidgetSize size) => _builtSize == size;

    /// <summary>Fin d'un déplacement : écran et position en DIP dans cet écran.</summary>
    public event Action<WidgetWindow, ScreenInfo, double, double>? Moved;

    public event Action<WidgetWindow, WidgetSize>? SizeRequested;

    public event Action<WidgetWindow>? RemoveRequested;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        // Les notes doivent pouvoir recevoir le clavier ; les autres widgets ne prennent jamais le focus.
        Native.MakeToolWindow(_hwnd, noActivate: Widget.Kind != WidgetKind.Notes);
        HwndSource.FromHwnd(_hwnd)!.AddHook(WndProc);
        MoveTo(_screen, _x, _y);
    }

    /// <summary>Place le widget dans l'écran (pixels physiques = origine de l'écran + DIP × échelle).</summary>
    public void MoveTo(ScreenInfo screen, double x, double y)
    {
        (_screen, _x, _y) = (screen, x, y);
        if (_hwnd == IntPtr.Zero) return;
        Native.SetWindowPos(_hwnd, Native.HWND_BOTTOM,
            screen.Bounds.Left + (int)Math.Round(x * screen.Scale), screen.Bounds.Top + (int)Math.Round(y * screen.Scale),
            0, 0, Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
    }

    /// <summary>NF-10 : un widget en erreur affiche un message au lieu de son contenu.</summary>
    public void ShowError(string? message)
    {
        if (message is null)
        {
            if (_card.Child != View) _card.Child = View;
            return;
        }
        _error.Text = message;
        if (_card.Child != _error) _card.Child = _error;
    }

    /// <summary>WG-01 : toute tentative de passer devant est ramenée tout en bas de l'ordre d'affichage.</summary>
    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Native.WM_WINDOWPOSCHANGING)
        {
            var pos = Marshal.PtrToStructure<Native.WINDOWPOS>(lParam);
            if ((pos.flags & Native.SWP_NOZORDER) == 0)
            {
                pos.hwndInsertAfter = Native.HWND_BOTTOM;
                Marshal.StructureToPtr(pos, lParam, false);
            }
        }
        return IntPtr.Zero;
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && IsInteractive(source)) return;
        DragMove();
        if (!Native.GetWindowRect(_hwnd, out var rect)) return;
        var centerX = (rect.Left + rect.Right) / 2;
        var centerY = (rect.Top + rect.Bottom) / 2;
        var screens = ScreenProvider?.Invoke() ?? [_screen];
        var screen = screens.FirstOrDefault(s => s.Bounds.Contains(centerX, centerY)) ?? _screen;
        _screen = screen;
        _x = (rect.Left - screen.Bounds.Left) / screen.Scale;
        _y = (rect.Top - screen.Bounds.Top) / screen.Scale;
        Moved?.Invoke(this, screen, _x, _y);
        MoveTo(screen, Math.Max(0, _x), Math.Max(0, _y));
    }

    /// <summary>Fournit la liste des écrans au moment d'un déplacement.</summary>
    public Func<IReadOnlyList<ScreenInfo>>? ScreenProvider { get; init; }

    private static bool IsInteractive(DependencyObject source)
    {
        for (var node = source; node is not null; node = node is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D ? System.Windows.Media.VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
        {
            if (node is ButtonBase or TextBoxBase) return true;
        }
        return false;
    }

    private ContextMenu BuildMenu()
    {
        var menu = new ContextMenu();
        menu.Items.Add(Item("Widget.Small", Widget.Size == WidgetSize.Small, () => SizeRequested?.Invoke(this, WidgetSize.Small)));
        menu.Items.Add(Item("Widget.Large", Widget.Size == WidgetSize.Large, () => SizeRequested?.Invoke(this, WidgetSize.Large)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Widget.Remove", false, () => RemoveRequested?.Invoke(this)));
        return menu;
    }

    private static MenuItem Item(string key, bool isChecked, Action action)
    {
        var item = new MenuItem { Header = Strings.Get(key), IsCheckable = false, IsChecked = isChecked };
        item.Click += (_, _) => action();
        return item;
    }
}
