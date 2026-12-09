using System.Globalization;

namespace Verger.Core.Diagnostics;

/// <summary>Budgets de la recette (NF-01, NF-02, NF-03), vérifiés par l'appli elle-même et consignés dans le journal.</summary>
public static class PerformanceBudget
{
    /// <summary>NF-01 : mémoire maximale, en Mo.</summary>
    public const double MemoryMb = 150;

    /// <summary>NF-01 : processeur au repos, en % de la machine.</summary>
    public const double IdleCpuPercent = 1;

    /// <summary>NF-01 : processeur pendant une animation du Dock.</summary>
    public const double AnimationCpuPercent = 5;

    /// <summary>NF-02 : images par seconde visées sur un écran 60 Hz.</summary>
    public const int FrameRate = 60;

    /// <summary>NF-03 : barre et Dock affichés moins de 3 s après l'ouverture de session.</summary>
    public static readonly TimeSpan Startup = TimeSpan.FromSeconds(3);

    /// <summary>Intervalle des relevés de ressources.</summary>
    public static readonly TimeSpan SampleInterval = TimeSpan.FromMinutes(1);
}

/// <summary>Relevé de ressources du processus Verger.</summary>
public readonly record struct ResourceSample(DateTime At, long WorkingSetBytes, TimeSpan CpuTime);

/// <summary>Mesure d'une période entre deux relevés.</summary>
public sealed record ResourceReport(double MemoryMb, double CpuPercent, bool Animating)
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public double CpuBudget => Animating ? PerformanceBudget.AnimationCpuPercent : PerformanceBudget.IdleCpuPercent;

    public bool MemoryOk => MemoryMb < PerformanceBudget.MemoryMb;

    public bool CpuOk => CpuPercent < CpuBudget;

    public bool Ok => MemoryOk && CpuOk;

    /// <summary>Ligne du journal, reprise dans la fiche de recette.</summary>
    public string LogLine() => string.Format(French,
        "NF-01 : mémoire {0:0.0} Mo (budget {1:0} Mo), processeur {2:0.00} % (budget {3:0} % {4}) — {5}",
        MemoryMb, PerformanceBudget.MemoryMb, CpuPercent, CpuBudget, Animating ? "en animation" : "au repos", Ok ? "conforme" : "HORS BUDGET");
}

public static class ResourceMeter
{
    /// <summary>
    /// Processeur utilisé entre deux relevés, en % de toute la machine (temps processeur ÷ durée ÷ nombre de cœurs).
    /// </summary>
    public static ResourceReport Between(ResourceSample before, ResourceSample after, int processorCount, bool animating)
    {
        var elapsed = (after.At - before.At).TotalSeconds;
        var cpu = elapsed <= 0 ? 0 : (after.CpuTime - before.CpuTime).TotalSeconds / elapsed / Math.Max(1, processorCount) * 100;
        return new ResourceReport(after.WorkingSetBytes / 1024d / 1024d, Math.Clamp(cpu, 0, 100), animating);
    }

    /// <summary>NF-03 : durée entre le lancement du processus et l'affichage de la barre et du Dock.</summary>
    public static string StartupLine(TimeSpan elapsed) => string.Format(CultureInfo.GetCultureInfo("fr-FR"),
        "NF-03 : barre et Dock affichés en {0:0.00} s (budget {1:0} s) — {2}",
        elapsed.TotalSeconds, PerformanceBudget.Startup.TotalSeconds, elapsed < PerformanceBudget.Startup ? "conforme" : "HORS BUDGET");
}
