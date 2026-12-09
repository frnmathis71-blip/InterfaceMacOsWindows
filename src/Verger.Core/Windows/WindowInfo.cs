using Verger.Core.Localization;
using Verger.Core.Screens;

namespace Verger.Core.Windows;

/// <summary>Fenêtre de premier niveau vue par Verger (SetWinEventHook, EnumWindows).</summary>
public sealed record WindowInfo(
    nint Handle,
    string Title,
    string ClassName,
    int ProcessId,
    string ProcessName,
    string? ExecutablePath,
    string? FileDescription,
    PixelRect Bounds,
    bool IsVisible = true,
    bool IsMinimized = false,
    bool IsToolWindow = false,
    nint Owner = 0);

/// <summary>Nom affiché de l'application au premier plan (BM-04).</summary>
public static class AppNames
{
    private static readonly HashSet<string> DesktopClasses = ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    public static bool IsDesktop(WindowInfo window) => DesktopClasses.Contains(window.ClassName);

    public static string Resolve(WindowInfo window)
    {
        if (IsDesktop(window)) return Strings.Get("App.Desktop");
        if (window.ClassName == "CabinetWClass" || (window.ProcessName.Equals("explorer", StringComparison.OrdinalIgnoreCase) && window.ClassName != "ApplicationFrameWindow"))
            return Strings.Get("App.FileExplorer");
        if (!string.IsNullOrWhiteSpace(window.FileDescription)) return window.FileDescription.Trim();
        if (window.ClassName == "ApplicationFrameWindow" && !string.IsNullOrWhiteSpace(window.Title))
        {
            // Applis du Store : « Document – Calculatrice » → « Calculatrice ».
            var parts = window.Title.Split([" – ", " - "], StringSplitOptions.RemoveEmptyEntries);
            return parts[^1].Trim();
        }
        return string.IsNullOrWhiteSpace(window.ProcessName) ? window.Title : char.ToUpperInvariant(window.ProcessName[0]) + window.ProcessName[1..];
    }
}

/// <summary>BM-08 / NF-09 : une appli occupe tout l'écran (jeu, vidéo) ?</summary>
public static class Fullscreen
{
    public static bool Covers(WindowInfo window, ScreenInfo screen) =>
        window.IsVisible && !window.IsMinimized && !AppNames.IsDesktop(window)
        && window.Bounds.Left <= screen.Bounds.Left && window.Bounds.Top <= screen.Bounds.Top
        && window.Bounds.Right >= screen.Bounds.Right && window.Bounds.Bottom >= screen.Bounds.Bottom;

    /// <summary>Écrans à libérer : ceux que la fenêtre au premier plan couvre entièrement.</summary>
    public static IReadOnlyList<string> ScreensToHide(WindowInfo? foreground, IEnumerable<ScreenInfo> screens) =>
        foreground is null ? [] : [.. screens.Where(s => Covers(foreground, s)).Select(s => s.Id)];
}
