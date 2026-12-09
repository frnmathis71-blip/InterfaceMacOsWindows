using System.Diagnostics;
using System.Windows.Threading;
using Verger.App.Interop;
using Verger.Core.Screens;
using Verger.Core.Windows;

namespace Verger.App.Services;

/// <summary>Suivi des fenêtres (SetWinEventHook, EnumWindows) : appli au premier plan (BM-04), fenêtres ouvertes (DK-02).</summary>
internal sealed class WindowTracker : IDisposable
{
    private readonly Native.WinEventProc _callback; // gardé vivant pour le hook
    private readonly List<IntPtr> _hooks = [];
    private readonly Dispatcher _dispatcher;

    public WindowTracker()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        _callback = OnWinEvent;
        _hooks.Add(Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, _callback, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS));
        _hooks.Add(Native.SetWinEventHook(Native.EVENT_SYSTEM_MINIMIZEEND, Native.EVENT_SYSTEM_MINIMIZEEND, IntPtr.Zero, _callback, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS));
        _hooks.Add(Native.SetWinEventHook(Native.EVENT_OBJECT_DESTROY, Native.EVENT_OBJECT_SHOW, IntPtr.Zero, _callback, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS));
        _hooks.Add(Native.SetWinEventHook(Native.EVENT_OBJECT_LOCATIONCHANGE, Native.EVENT_OBJECT_LOCATIONCHANGE, IntPtr.Zero, _callback, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS));
        Foreground = Describe(Native.GetForegroundWindow());
        LastExternal = Foreground;
    }

    /// <summary>Fenêtre au premier plan (hors Verger).</summary>
    public WindowInfo? Foreground { get; private set; }

    /// <summary>Dernière fenêtre d'une autre appli que Verger : cible des raccourcis des menus (BM-05).</summary>
    public WindowInfo? LastExternal { get; private set; }

    public event EventHandler<WindowInfo?>? ForegroundChanged;
    public event EventHandler? WindowsChanged;

    private void OnWinEvent(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (idObject != 0) return; // OBJID_WINDOW
        _dispatcher.BeginInvoke(() =>
        {
            switch (eventType)
            {
                case Native.EVENT_SYSTEM_FOREGROUND:
                case Native.EVENT_SYSTEM_MINIMIZEEND:
                    Foreground = Describe(Native.GetForegroundWindow());
                    if (Foreground is not null) LastExternal = Foreground;
                    ForegroundChanged?.Invoke(this, Foreground);
                    WindowsChanged?.Invoke(this, EventArgs.Empty);
                    break;
                case Native.EVENT_OBJECT_LOCATIONCHANGE:
                    if (Foreground is not null && hwnd == Foreground.Handle)
                    {
                        Foreground = Describe(hwnd);
                        ForegroundChanged?.Invoke(this, Foreground);
                    }
                    break;
                default:
                    WindowsChanged?.Invoke(this, EventArgs.Empty);
                    break;
            }
        });
    }

    public static WindowInfo? Describe(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !Native.IsWindow(hwnd)) return null;
        Native.GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == Environment.ProcessId) return null;
        string name = "", description = "";
        string? path = null;
        try
        {
            using var process = Process.GetProcessById(pid);
            name = process.ProcessName;
            path = process.MainModule?.FileName;
            if (path is not null) description = FileVersionInfo.GetVersionInfo(path).FileDescription ?? "";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Processus protégé ou terminé : on garde ce qu'on a.
        }
        Native.GetWindowRect(hwnd, out var r);
        var exStyle = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE).ToInt64();
        return new WindowInfo(hwnd, Native.Text(hwnd), Native.ClassOf(hwnd), pid, name, path, description,
            new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top),
            Native.IsWindowVisible(hwnd), Native.IsIconic(hwnd), (exStyle & Native.WS_EX_TOOLWINDOW) != 0, Native.GetWindow(hwnd, Native.GW_OWNER));
    }

    /// <summary>Fenêtres de premier niveau visibles (comme Alt+Tab).</summary>
    public static IReadOnlyList<WindowInfo> Enumerate()
    {
        var list = new List<WindowInfo>();
        Native.EnumWindows((hwnd, _) =>
        {
            if (Native.IsWindowVisible(hwnd) && Describe(hwnd) is { } info) list.Add(info);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public void Dispose()
    {
        foreach (var hook in _hooks) Native.UnhookWinEvent(hook);
        _hooks.Clear();
    }
}
