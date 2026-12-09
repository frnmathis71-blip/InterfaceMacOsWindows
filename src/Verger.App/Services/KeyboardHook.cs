using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Verger.App.Interop;
using Verger.Core.StartMenu;

namespace Verger.App.Services;

/// <summary>
/// MD-01 / MD-02 : hook clavier bas niveau (WH_KEYBOARD_LL), sans droits administrateur. Il n'avale aucune
/// touche : seule la touche Windows relâchée seule déclenche le menu de Verger.
/// </summary>
internal sealed class KeyboardHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13, WM_KEYUP = 0x101, WM_SYSKEYUP = 0x105;
    private const uint LLKHF_INJECTED = 0x10;

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode, scanCode, flags, time;
        public IntPtr extraInfo;
    }

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc proc, IntPtr module, uint threadId);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? name);

    private readonly HookProc _proc; // gardé vivant tant que le hook est posé
    private readonly WinKeyDetector _detector = new();
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly Action _openMenu;
    private IntPtr _hook;

    public KeyboardHook(Action openMenu)
    {
        _openMenu = openMenu;
        _proc = Callback;
        using var module = Process.GetCurrentProcess().MainModule;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(module?.ModuleName), 0);
    }

    public bool Installed => _hook != IntPtr.Zero;

    private IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            var keyUp = wParam.ToInt32() is WM_KEYUP or WM_SYSKEYUP;
            if (_detector.OnKey((int)data.vkCode, keyUp, (data.flags & LLKHF_INJECTED) != 0) == WinKeyDecision.MaskAndOpenMenu)
            {
                SendMaskKey(); // Windows voit « Win + touche neutre » et n'ouvre pas son menu Démarrer
                _dispatcher.BeginInvoke(_openMenu);
            }
        }
        return CallNextHookEx(_hook, code, wParam, lParam);
    }

    private static void SendMaskKey()
    {
        var inputs = new[] { false, true }.Select(up => new Native.INPUT
        {
            type = Native.INPUT_KEYBOARD,
            u = new Native.INPUTUNION { ki = new Native.KEYBDINPUT { wVk = WinKeyDetector.MaskKey, dwFlags = up ? Native.KEYEVENTF_KEYUP : 0 } },
        }).ToArray();
        Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.INPUT>());
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero) UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }
}
