using System.Text.RegularExpressions;
using Verger.Core.Dock;
using Verger.Core.Logging;
using Verger.Core.Modules;
using Verger.Core.Settings;
using Verger.Tests.Support;

namespace Verger.Tests.Correctifs;

/// <summary>Premier lancement sur Windows : barre des tâches masquée, mais ni barre, ni Dock, ni widgets.</summary>
public class DemarrageTests
{
    private static readonly string[] ThemeOrder = ["Themes/Tokens.xaml", "Themes/Colors.Dark.xaml", "Themes/Controls.xaml"];

    private static string AppFile(string relative) => File.ReadAllText(RepoPaths.Path(["src", "Verger.App", .. relative.Split('/')]));

    [Fact]
    public void Aucune_ressource_statique_n_est_utilisee_avant_d_etre_definie()
    {
        // StaticResource ne voit que ce qui précède : une référence en avant fait échouer le chargement des thèmes.
        var defined = new HashSet<string>();
        var problems = new List<string>();
        foreach (var file in ThemeOrder)
        {
            var text = AppFile(file);
            foreach (Match m in Regex.Matches(text, @"x:Key=""([^""]+)""|\{StaticResource ([^}\s]+)\}"))
            {
                if (m.Groups[1].Success) defined.Add(m.Groups[1].Value);
                else if (!defined.Contains(m.Groups[2].Value)) problems.Add($"{file} : {m.Groups[2].Value}");
            }
        }
        Assert.Empty(problems);
    }

    [Fact]
    public void Toutes_les_ressources_utilisees_par_les_fenetres_existent()
    {
        var defined = ThemeOrder.Append("App.xaml").SelectMany(f => Regex.Matches(AppFile(f), @"x:Key=""([^""]+)""").Select(m => m.Groups[1].Value)).ToHashSet();
        var missing = new List<string>();
        foreach (var path in RepoPaths.SourceFiles(Path.Combine("src", "Verger.App"), ".xaml", ".cs"))
        {
            var text = File.ReadAllText(path);
            var local = Regex.Matches(text, @"x:Key=""([^""]+)""").Select(m => m.Groups[1].Value).ToHashSet();
            var used = Regex.Matches(text, @"\{(?:Static|Dynamic)Resource ([^}\s]+)\}").Select(m => m.Groups[1].Value)
                .Concat(Regex.Matches(text, @"SetResourceReference\([^,]+,\s*""([^""]+)""\)").Select(m => m.Groups[1].Value));
            missing.AddRange(used.Where(k => !defined.Contains(k) && !local.Contains(k)).Select(k => $"{Path.GetFileName(path)} : {k}"));
        }
        Assert.Empty(missing);
    }

    private sealed class SavingModule(ModuleHost?[] host, VergerSettings settings) : IVergerModule
    {
        public int Starts { get; private set; }
        public string Name => "Widgets";
        public bool IsEnabledIn(VergerSettings s) => true;
        public void Start()
        {
            Starts++;
            host[0]!.Apply(settings); // comme Commit() pendant le démarrage du module Widgets
        }
        public void Stop() { }
    }

    private sealed class CountingModule(string name) : IVergerModule
    {
        public int Starts { get; private set; }
        public string Name => name;
        public bool IsEnabledIn(VergerSettings s) => true;
        public void Start() => Starts++;
        public void Stop() { }
    }

    [Fact]
    public void Un_module_qui_enregistre_les_reglages_en_demarrant_ne_demarre_qu_une_fois()
    {
        var settings = new VergerSettings();
        var slot = new ModuleHost?[1];
        var widgets = new SavingModule(slot, settings);
        var dock = new CountingModule("Dock");
        slot[0] = new ModuleHost([widgets, dock], new MemoryLog());
        slot[0]!.Apply(settings);
        Assert.Equal(1, widgets.Starts);
        Assert.Equal(1, dock.Starts);
        Assert.Equal(["Dock", "Widgets"], slot[0]!.Running.Order());
    }

    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(false, true, false, false)] // Dock en panne : la barre des tâches reste
    [InlineData(true, true, true, false)]   // pause
    [InlineData(true, false, false, false)] // option désactivée
    public void La_barre_des_taches_n_est_masquee_que_si_le_Dock_est_affiche(bool dockRunning, bool hideOption, bool paused, bool hide)
    {
        var settings = new VergerSettings();
        settings.Dock.HideWindowsTaskbar = hideOption;
        Assert.Equal(hide, TaskbarPolicy.ShouldHide(settings, dockRunning, paused));
    }

    [Fact]
    public void Masquage_decide_apres_le_demarrage_des_modules()
    {
        var controller = AppFile("VergerController.cs");
        Assert.True(controller.IndexOf("Modules.Apply(Settings);\n        ApplyTaskbarPolicy();", StringComparison.Ordinal) >= 0
            || controller.IndexOf("Modules.Apply(Settings);\r\n        ApplyTaskbarPolicy();", StringComparison.Ordinal) >= 0);
        Assert.Contains("Modules.IsRunning(m => m is Dock.DockModule)", controller);
        Assert.Contains("KeepTaskbarWithoutDock();", controller);
    }

    [Fact]
    public void Un_echec_au_demarrage_est_signale_a_l_ecran()
    {
        var app = AppFile("App.xaml.cs");
        Assert.Contains("public App()", app);
        Assert.Contains("ShowStartupError()", app);
        Assert.Contains("_log.Error(\"Démarrage impossible.\", ex);", app);
    }
}
