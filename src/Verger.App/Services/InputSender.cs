using System.Runtime.InteropServices;
using Verger.App.Interop;
using Verger.Core.Input;
using Verger.Core.MenuBar;
using Verger.Core.Windows;

namespace Verger.App.Services;

/// <summary>BM-05 : envoie un raccourci standard à l'appli active, via SendInput.</summary>
internal static class InputSender
{
    public static void SendTo(WindowInfo? target, KeyGesture gesture)
    {
        if (target is not null) Native.SetForegroundWindow(target.Handle);
        var inputs = KeyStrokes.For(gesture).Select(stroke => new Native.INPUT
        {
            type = Native.INPUT_KEYBOARD,
            u = new Native.INPUTUNION
            {
                ki = new Native.KEYBDINPUT
                {
                    wVk = (ushort)stroke.VirtualKey,
                    dwFlags = stroke.KeyUp ? Native.KEYEVENTF_KEYUP : 0,
                },
            },
        }).ToArray();
        Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.INPUT>());
    }
}
