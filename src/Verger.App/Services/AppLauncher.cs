using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using Microsoft.VisualBasic.FileIO;
using Verger.App.Interop;
using Verger.Core.Windows;

namespace Verger.App.Services;

/// <summary>Service « Lanceur » : ouvrir, activer, réduire, quitter une appli, icônes et Corbeille (DK-04, DK-05, DK-07).</summary>
internal static class AppLauncher
{
    private static readonly ConcurrentDictionary<string, BitmapSource?> Icons = new(StringComparer.OrdinalIgnoreCase);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? rootPath, uint flags);

    /// <summary>Une appli du Store est désignée par son AUMID (« Éditeur.Appli_xxx!App »).</summary>
    public static bool IsStoreApp(string id) => id.Contains('!', StringComparison.Ordinal) && !Path.IsPathRooted(id);

    public static string ShellName(string id) => IsStoreApp(id) ? $@"shell:AppsFolder\{id}" : id;

    public static void Launch(string id) =>
        Process.Start(new ProcessStartInfo(IsStoreApp(id) ? "explorer.exe" : id, IsStoreApp(id) ? ShellName(id) : "") { UseShellExecute = true });

    public static void Activate(WindowInfo window)
    {
        if (Native.IsIconic(window.Handle)) Native.ShowWindow(window.Handle, Native.SW_RESTORE);
        Native.SetForegroundWindow(window.Handle);
    }

    public static void Minimize(WindowInfo window) => Native.ShowWindow(window.Handle, Native.SW_MINIMIZE);

    /// <summary>« Quitter » : demande poliment la fermeture de chaque fenêtre (l'appli peut proposer d'enregistrer).</summary>
    public static void Quit(IEnumerable<WindowInfo> windows)
    {
        foreach (var window in windows) Native.PostMessage(window.Handle, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
    }

    public static void ShowInExplorer(string path) => Process.Start("explorer.exe", $"/select,\"{path}\"");

    public static BitmapSource? Icon(string id) => Icons.GetOrAdd(id, key => ShellIcons.Load(ShellName(key)));

    public static string? DisplayName(string id)
    {
        if (IsStoreApp(id) || !File.Exists(id)) return null;
        if (Path.GetExtension(id).Equals(".exe", StringComparison.OrdinalIgnoreCase))
        {
            var description = FileVersionInfo.GetVersionInfo(id).FileDescription;
            if (!string.IsNullOrWhiteSpace(description)) return description.Trim();
        }
        return Path.GetFileNameWithoutExtension(id);
    }

    /// <summary>DK-07 : envoie des fichiers à la Corbeille (récupérables).</summary>
    public static void Recycle(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            if (Directory.Exists(path)) FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            else if (File.Exists(path)) FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }
    }

    public static void OpenTrash() => Process.Start("explorer.exe", "shell:RecycleBinFolder");

    public static void EmptyTrash() => SHEmptyRecycleBin(IntPtr.Zero, null, 0);
}
