using System.Diagnostics;
using System.Windows.Threading;
using Verger.Core.Diagnostics;
using Verger.Core.Logging;

namespace Verger.App.Services;

/// <summary>
/// NF-01 / NF-03 : Verger relève lui-même sa mémoire et son processeur chaque minute et consigne le résultat
/// dans le journal, ainsi que son temps de démarrage ; la fiche de recette reprend ces lignes.
/// </summary>
internal sealed class ResourceWatch : IDisposable
{
    private readonly ILog _log;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background) { Interval = PerformanceBudget.SampleInterval };
    private ResourceSample _last;

    public ResourceWatch(ILog log)
    {
        _log = log;
        _last = Sample();
        _timer.Tick += OnTick;
        _timer.Start();
    }

    /// <summary>Vrai pendant qu'une animation du Dock tourne (budget processeur de 5 % au lieu de 1 %).</summary>
    public static bool Animating { get; set; }

    /// <summary>Appelé une fois la barre et le Dock affichés et rendus.</summary>
    public void ReportStartup()
    {
        using var process = Process.GetCurrentProcess();
        _log.Info(ResourceMeter.StartupLine(DateTime.Now - process.StartTime));
    }

    private static ResourceSample Sample()
    {
        using var process = Process.GetCurrentProcess();
        return new ResourceSample(DateTime.UtcNow, process.WorkingSet64, process.TotalProcessorTime);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = Sample();
        var report = ResourceMeter.Between(_last, now, Environment.ProcessorCount, Animating);
        _last = now;
        if (report.Ok) _log.Info(report.LogLine());
        else _log.Error(report.LogLine());
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTick;
    }
}
