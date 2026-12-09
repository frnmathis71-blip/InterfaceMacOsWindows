using System.Windows.Interop;
using Verger.App.Interop;
using Verger.Core.Input;

namespace Verger.App.Services;

/// <summary>Raccourcis globaux (RegisterHotKey), dont le raccourci d'urgence RG-07.</summary>
internal sealed class HotkeyService : IDisposable
{
    private readonly HwndSource _source;
    private readonly Dictionary<int, Action> _handlers = [];
    private int _nextId = 1;

    public HotkeyService()
    {
        _source = new HwndSource(new HwndSourceParameters("VergerHotkeys") { ParentWindow = new IntPtr(-3) }); // HWND_MESSAGE
        _source.AddHook(WndProc);
    }

    public bool Register(KeyGesture gesture, Action handler)
    {
        uint modifiers = Native.MOD_NOREPEAT;
        if (gesture.Modifiers.HasFlag(KeyModifiers.Alt)) modifiers |= Native.MOD_ALT;
        if (gesture.Modifiers.HasFlag(KeyModifiers.Ctrl)) modifiers |= Native.MOD_CONTROL;
        if (gesture.Modifiers.HasFlag(KeyModifiers.Shift)) modifiers |= Native.MOD_SHIFT;
        if (gesture.Modifiers.HasFlag(KeyModifiers.Win)) modifiers |= Native.MOD_WIN;
        var id = _nextId++;
        if (!Native.RegisterHotKey(_source.Handle, id, modifiers, (uint)gesture.VirtualKey)) return false;
        _handlers[id] = handler;
        return true;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Native.WM_HOTKEY && _handlers.TryGetValue(wParam.ToInt32(), out var handler))
        {
            handled = true;
            handler();
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (var id in _handlers.Keys) Native.UnregisterHotKey(_source.Handle, id);
        _source.Dispose();
    }
}
