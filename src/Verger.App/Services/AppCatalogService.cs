using System.Runtime.InteropServices;
using Verger.Core.Logging;
using Verger.Core.StartMenu;

namespace Verger.App.Services;

/// <summary>MD-03 : applis installées, lues dans le dossier shell:AppsFolder (raccourcis du menu Démarrer et applis du Store).</summary>
internal sealed class AppCatalogService(ILog log)
{
    private DateTime _loadedAt = DateTime.MinValue;

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);

    public IReadOnlyList<AppEntry> Apps { get; private set; } = [];

    public event EventHandler? Changed;

    /// <summary>Recharge le catalogue s'il date de plus de cinq minutes (lecture sur un thread STA dédié).</summary>
    public Task RefreshAsync(bool force = false)
    {
        if (!force && DateTime.Now - _loadedAt < TimeSpan.FromMinutes(5)) return Task.CompletedTask;
        var done = new TaskCompletionSource();
        var thread = new Thread(() =>
        {
            try
            {
                var apps = AppCatalog.Build(ReadAppsFolder());
                System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
                {
                    Apps = apps;
                    _loadedAt = DateTime.Now;
                    Changed?.Invoke(this, EventArgs.Empty);
                });
            }
            catch (Exception ex)
            {
                log.Error("Lecture des applis installées impossible.", ex);
            }
            done.SetResult();
        }) { IsBackground = true, Name = "Catalogue des applis" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return done.Task;
    }

    private static IEnumerable<AppEntry> ReadAppsFolder()
    {
        var shellType = Type.GetTypeFromProgID("Shell.Application") ?? throw new InvalidOperationException("Shell.Application indisponible.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic folder = shell.NameSpace("shell:AppsFolder");
        var list = new List<AppEntry>();
        foreach (dynamic item in folder.Items())
        {
            string path = item.Path;
            string name = item.Name;
            list.Add(new AppEntry(Normalize(path), name));
        }
        return list;
    }

    /// <summary>« {GUID-dossier-connu}\Éditeur\appli.exe » → chemin réel, pour que le Dock reconnaisse l'appli ouverte.</summary>
    private static string Normalize(string path)
    {
        if (!path.StartsWith('{') || path.IndexOf('}') is not (> 0 and var end) || !Guid.TryParse(path[..(end + 1)], out var id)) return path;
        if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out var ptr) != 0) return path;
        try
        {
            var root = Marshal.PtrToStringUni(ptr)!;
            var full = Path.Combine(root, path[(end + 1)..].TrimStart('\\'));
            return File.Exists(full) ? full : path;
        }
        finally
        {
            Marshal.FreeCoTaskMem(ptr);
        }
    }
}
