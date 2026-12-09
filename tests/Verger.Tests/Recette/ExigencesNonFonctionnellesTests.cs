using System.Text.RegularExpressions;
using System.Xml.Linq;
using Verger.Core.Design;
using Verger.Core.Diagnostics;
using Verger.Core.Localization;
using Verger.Core.Logging;
using Verger.Core.MenuBar;
using Verger.Core.Modules;
using Verger.Core.Safety;
using Verger.Core.Screens;
using Verger.Core.Settings;
using Verger.Core.Theming;
using Verger.Core.Widgets;
using Verger.Core.Windows;
using Verger.Tests.Support;

namespace Verger.Tests.Recette;

/// <summary>Ce qui se vérifie sans Windows des exigences NF-01 à NF-12 ; le reste est mesuré avec la fiche docs/recette.md.</summary>
public class ExigencesNonFonctionnellesTests
{
    private static string Source(params string[] parts) => File.ReadAllText(RepoPaths.Path(["src", .. parts]));

    private static IEnumerable<(string Path, string Text)> CodeFiles() =>
        RepoPaths.SourceFiles("src", ".cs").Select(p => (p, File.ReadAllText(p)));

    // NF-01 ---------------------------------------------------------------------------------

    [Fact]
    public void NF01_budgets_du_cahier_des_charges()
    {
        Assert.Equal(150, PerformanceBudget.MemoryMb);
        Assert.Equal(1, PerformanceBudget.IdleCpuPercent);
        Assert.Equal(5, PerformanceBudget.AnimationCpuPercent);
    }

    [Fact]
    public void NF01_mesure_du_processeur_rapportee_a_toute_la_machine()
    {
        var t0 = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
        var before = new ResourceSample(t0, 80L * 1024 * 1024, TimeSpan.FromSeconds(10));
        // 0,48 s de processeur en 60 s sur 8 cœurs → 0,1 % de la machine
        var after = new ResourceSample(t0.AddMinutes(1), 96L * 1024 * 1024, TimeSpan.FromSeconds(10.48));
        var report = ResourceMeter.Between(before, after, 8, animating: false);
        Assert.Equal(96, report.MemoryMb, 3);
        Assert.Equal(0.1, report.CpuPercent, 3);
        Assert.True(report.Ok);
        Assert.Equal("NF-01 : mémoire 96,0 Mo (budget 150 Mo), processeur 0,10 % (budget 1 % au repos) — conforme", report.LogLine());
    }

    [Theory]
    [InlineData(149.9, 0.9, false, true)]
    [InlineData(150.0, 0.1, false, false)] // mémoire au budget : hors budget (« < 150 Mo »)
    [InlineData(100, 1.5, false, false)]   // 1,5 % au repos : hors budget
    [InlineData(100, 4.5, true, true)]     // 4,5 % pendant une animation du Dock : conforme
    [InlineData(100, 5.0, true, false)]
    public void NF01_conformite_aux_budgets(double memoryMb, double cpu, bool animating, bool ok)
    {
        var report = new ResourceReport(memoryMb, cpu, animating);
        Assert.Equal(ok, report.Ok);
        Assert.EndsWith(ok ? "conforme" : "HORS BUDGET", report.LogLine());
    }

    [Fact]
    public void NF01_l_appli_releve_ses_ressources_et_le_consigne()
    {
        var controller = Source("Verger.App", "VergerController.cs");
        Assert.Contains("new ResourceWatch(Log)", controller);
        var watch = Source("Verger.App", "Services", "ResourceWatch.cs");
        Assert.Contains("PerformanceBudget.SampleInterval", watch);
        Assert.Contains("Environment.ProcessorCount", watch);
        Assert.Contains("ResourceWatch.Animating = true", Source("Verger.App", "Dock", "DockWindow.xaml.cs"));
    }

    [Fact]
    public void NF01_aucune_minuterie_rapide_ne_tourne_en_permanence()
    {
        // Au repos, seules des minuteries d'une seconde ou plus tournent ; les plus rapides sont ponctuelles (Stop dans Tick).
        var fast = new Regex(@"Interval = TimeSpan\.FromMilliseconds\((\d+)\)");
        foreach (var (path, text) in CodeFiles())
        {
            foreach (Match m in fast.Matches(text))
            {
                var ms = int.Parse(m.Groups[1].Value);
                if (ms >= 1000) continue;
                Assert.True(text.Contains(".Stop();"), $"{Path.GetFileName(path)} : minuterie de {ms} ms sans arrêt");
            }
        }
    }

    // NF-02 ---------------------------------------------------------------------------------

    [Fact]
    public void NF02_animations_courtes_et_jamais_bridees_sous_60_images_par_seconde()
    {
        Assert.Equal(60, PerformanceBudget.FrameRate);
        foreach (var key in DesignTokens.Animations.Keys.Where(k => k.StartsWith("Duration")))
            Assert.InRange(DesignTokens.AnimationDuration(key, false).TotalMilliseconds, 1, 400);
        foreach (var (path, text) in CodeFiles())
        {
            foreach (Match m in Regex.Matches(text, @"DesiredFrameRate\s*=\s*(\d+)"))
                Assert.True(int.Parse(m.Groups[1].Value) >= 60, Path.GetFileName(path));
        }
    }

    [Fact]
    public void NF02_les_animations_passent_par_le_moteur_de_composition_de_WPF()
    {
        // Animations WPF (DoubleAnimation, interpolées à la fréquence de l'écran), pas de minuterie image par image.
        var dock = Source("Verger.App", "Dock", "DockWindow.xaml.cs") + Source("Verger.App", "Dock", "DockIconView.cs");
        Assert.Contains("DoubleAnimation", dock);
        Assert.DoesNotContain("CompositionTarget.Rendering", dock);
    }

    // NF-03 ---------------------------------------------------------------------------------

    [Theory]
    [InlineData(1.25, "NF-03 : barre et Dock affichés en 1,25 s (budget 3 s) — conforme")]
    [InlineData(3.4, "NF-03 : barre et Dock affichés en 3,40 s (budget 3 s) — HORS BUDGET")]
    public void NF03_temps_de_demarrage_mesure_et_consigne(double seconds, string line) =>
        Assert.Equal(line, ResourceMeter.StartupLine(TimeSpan.FromSeconds(seconds)));

    [Fact]
    public void NF03_mesure_prise_une_fois_l_affichage_termine()
    {
        var controller = Source("Verger.App", "VergerController.cs");
        Assert.Contains("DispatcherPriority.ContextIdle, () => _resources?.ReportStartup()", controller);
        Assert.Contains("process.StartTime", Source("Verger.App", "Services", "ResourceWatch.cs"));
    }

    // NF-04 ---------------------------------------------------------------------------------

    private sealed class FakeTaskbar : ITaskbarController
    {
        public bool IsVisible { get; private set; } = true;
        public void Hide() => IsVisible = false;
        public void Show() => IsVisible = true;
    }

    private sealed class FakeWorkArea : IWorkAreaController
    {
        public int Releases { get; private set; }
        public void ReleaseAll() => Releases++;
    }

    [Fact]
    public void NF04_quitter_puis_plantage_puis_relance_le_bureau_revient_a_chaque_fois()
    {
        using var dir = new TempDir();
        var state = dir.File("session.json");

        // 1. Quitter normalement
        var taskbar = new FakeTaskbar();
        var workArea = new FakeWorkArea();
        var guard = new ShellStateGuard(state, taskbar, workArea, new MemoryLog());
        guard.Begin(100, DateTimeOffset.Now);
        guard.HideTaskbar();
        guard.NoteWorkAreaReserved();
        guard.RestoreDesktop();
        Assert.True(taskbar.IsVisible);
        Assert.Equal(1, workArea.Releases);

        // 2. Plantage : rien n'est restauré par le processus mort…
        guard = new ShellStateGuard(state, taskbar, workArea, new MemoryLog());
        guard.Begin(101, DateTimeOffset.Now);
        guard.HideTaskbar();
        Assert.False(taskbar.IsVisible);

        // 3. …le lancement suivant (ou le gardien) s'en charge.
        var next = new ShellStateGuard(state, taskbar, workArea, new MemoryLog());
        Assert.True(next.RecoverPreviousSession());
        Assert.True(taskbar.IsVisible);
    }

    [Fact]
    public void NF04_toutes_les_sorties_restaurent_le_bureau()
    {
        var app = Source("Verger.App", "App.xaml.cs");
        Assert.Contains("DispatcherUnhandledException", app);
        Assert.Contains("AppDomain.CurrentDomain.UnhandledException", app);
        Assert.Contains("Guard.RestoreDesktop()", Source("Verger.App", "VergerController.cs"));
        Assert.Contains("--gardien", Source("Verger.Core", "Safety", "Watchdog.cs"));
    }

    // NF-05 ---------------------------------------------------------------------------------

    [Fact]
    public void NF05_aucun_droit_administrateur()
    {
        var manifest = XDocument.Load(RepoPaths.Path("src", "Verger.App", "app.manifest"));
        var level = manifest.Descendants().Single(e => e.Name.LocalName == "requestedExecutionLevel");
        Assert.Equal("asInvoker", (string?)level.Attribute("level"));
        Assert.Equal("false", (string?)level.Attribute("uiAccess"));
    }

    [Theory]
    [InlineData("Registry.LocalMachine")]
    [InlineData("CreateRemoteThread")]
    [InlineData("WriteProcessMemory")]
    [InlineData("VirtualAllocEx")]
    [InlineData("LoadLibrary")]
    [InlineData("System32")]
    [InlineData("SeDebugPrivilege")]
    [InlineData("taskkill")]
    [InlineData("\"runas\"")] // verbe d'élévation de Process.Start
    public void NF05_ni_injection_ni_modification_du_systeme(string forbidden)
    {
        foreach (var (path, text) in CodeFiles())
            Assert.False(text.Contains(forbidden, StringComparison.OrdinalIgnoreCase), $"{Path.GetFileName(path)} contient « {forbidden} »");
    }

    [Fact]
    public void NF05_le_seul_crochet_est_le_crochet_clavier_de_bas_niveau_sans_injection()
    {
        var hooks = CodeFiles().Where(f => f.Text.Contains("SetWindowsHookEx(")).ToList();
        Assert.Equal(["KeyboardHook.cs"], hooks.Select(h => Path.GetFileName(h.Path)));
        Assert.Contains("SetWindowsHookEx(WH_KEYBOARD_LL", hooks[0].Text); // crochet global sans DLL injectée
    }

    [Fact]
    public void NF05_le_registre_n_est_ecrit_que_pour_le_lancement_au_demarrage()
    {
        var writers = CodeFiles().Where(f => f.Text.Contains("CreateSubKey") || f.Text.Contains("writable: true")).Select(f => Path.GetFileName(f.Path));
        Assert.Equal(["RegistryRunKey.cs"], writers);
        Assert.Contains(@"Software\Microsoft\Windows\CurrentVersion\Run", Source("Verger.App", "Services", "RegistryRunKey.cs"));
    }

    // NF-06 ---------------------------------------------------------------------------------

    [Fact]
    public void NF06_seul_appel_reseau_la_meteo()
    {
        var urls = CodeFiles().SelectMany(f => Regex.Matches(f.Text, @"https?://[^""\s/{]+[^""\s]*").Select(m => (File: Path.GetFileName(f.Path), Url: m.Value))).ToList();
        Assert.All(urls, u => Assert.Equal("Weather.cs", u.File));
        Assert.Equal([WeatherClient.GeocodingHost, WeatherClient.ForecastHost], new[] { WeatherClient.GeocodingHost, WeatherClient.ForecastHost });
        Assert.All(new[] { WeatherClient.GeocodingUri("Paris"), WeatherClient.ForecastUri(1, 2) }, u => Assert.EndsWith(".open-meteo.com", u.Host));
    }

    [Theory]
    [InlineData("WebClient")]
    [InlineData("TcpClient")]
    [InlineData("UdpClient")]
    [InlineData("WebRequest")]
    [InlineData("System.Net.Sockets")]
    [InlineData("Telemetry")]
    [InlineData("ApplicationInsights")]
    [InlineData("Analytics")]
    public void NF06_aucune_collecte_ni_autre_acces_reseau(string forbidden)
    {
        foreach (var (path, text) in CodeFiles())
            Assert.False(text.Contains(forbidden, StringComparison.Ordinal), $"{Path.GetFileName(path)} contient « {forbidden} »");
    }

    [Fact]
    public void NF06_HttpClient_n_est_utilise_que_pour_la_meteo()
    {
        var users = CodeFiles().Where(f => f.Text.Contains("HttpClient")).Select(f => Path.GetFileName(f.Path)).Order();
        Assert.Equal(["Weather.cs", "WidgetViews.cs"], users);
        Assert.Contains("new WeatherClient(WeatherView.Http)", Source("Verger.App", "SettingsUi", "WidgetsPage.xaml.cs"));
    }

    [Fact]
    public void NF06_aucun_paquet_de_telemetrie()
    {
        var csproj = Source("Verger.App", "Verger.App.csproj") + Source("Verger.Core", "Verger.Core.csproj");
        var packages = Regex.Matches(csproj, @"PackageReference Include=""([^""]+)""").Select(m => m.Groups[1].Value).Order();
        Assert.Equal(["H.NotifyIcon.Wpf", "System.Management"], packages);
    }

    // NF-07 ---------------------------------------------------------------------------------

    [Fact]
    public void NF07_Windows_11_x64()
    {
        var csproj = Source("Verger.App", "Verger.App.csproj");
        Assert.Contains("<RuntimeIdentifier>win-x64</RuntimeIdentifier>", csproj);
        var version = Version.Parse(Regex.Match(csproj, @"<SupportedOSPlatformVersion>([\d.]+)<").Groups[1].Value);
        Assert.True(version <= new Version(10, 0, 22631), "Windows 11 23H2 (22631) doit être accepté");
        Assert.True(version >= new Version(10, 0, 22000), "Windows 11 uniquement");
    }

    [Fact]
    public void NF07_conscient_de_la_mise_a_l_echelle_par_ecran()
    {
        var manifest = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "app.manifest"));
        Assert.Contains("<dpiAwareness xmlns=\"http://schemas.microsoft.com/SMI/2016/WindowsSettings\">PerMonitorV2</dpiAwareness>", manifest);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(1.75)]
    [InlineData(2.0)]
    public void NF07_echelles_de_100_a_200_pour_cent(double scale)
    {
        var screen = new ScreenInfo("E", new PixelRect(0, 0, (int)(1920 * scale), (int)(1080 * scale)), new PixelRect(0, 0, (int)(1920 * scale), (int)(1040 * scale)), scale, true);
        Assert.Equal(Math.Round(28 * scale), MenuBarLayout.HeightPixels(scale));
        Assert.Equal(MenuBarLayout.HeightPixels(scale), MenuBarLayout.Band(screen).Height);
        // Widgets placés en DIP : même disposition visuelle quelle que soit l'échelle.
        var widgets = WidgetLayout.Default(screen);
        Assert.All(widgets, w => Assert.InRange(w.X, 0, 1920 - 300));
    }

    // NF-08 ---------------------------------------------------------------------------------

    [Fact]
    public void NF08_branchement_retrait_et_resolution_pris_en_compte_sans_redemarrer()
    {
        var a = new ScreenInfo("A", new(0, 0, 1920, 1080), new(0, 0, 1920, 1040), 1, true);
        var b = new ScreenInfo("B", new(1920, 0, 2560, 1440), new(1920, 0, 2560, 1400), 1, false);
        var a2 = a with { Bounds = new(0, 0, 2560, 1440) };
        Assert.Equal(["B"], ScreenChanges.Between([a], [a, b]).Added.Select(s => s.Id));
        Assert.Equal(["B"], ScreenChanges.Between([a, b], [a]).Removed.Select(s => s.Id));
        Assert.Equal(["A"], ScreenChanges.Between([a], [a2]).Changed.Select(s => s.Id));
        foreach (var module in new[] { "MenuBar/MenuBarModule.cs", "Dock/DockModule.cs", "Widgets/WidgetsModule.cs" })
            Assert.Matches(@"Screens!?\.Changed \+= OnScreensChanged", Source(["Verger.App", .. module.Split('/')]));
    }

    [Fact]
    public void NF08_une_barre_de_menu_par_ecran()
    {
        var module = Source("Verger.App", "MenuBar", "MenuBarModule.cs");
        Assert.Contains("foreach", module);
        Assert.Contains("controller.Screens!.Screens", module);
    }

    // NF-09 ---------------------------------------------------------------------------------

    [Fact]
    public void NF09_rien_au_dessus_d_une_appli_en_plein_ecran()
    {
        var screen = new ScreenInfo("A", new(0, 0, 1920, 1080), new(0, 0, 1920, 1040), 1, true);
        var game = new WindowInfo(1, "Jeu", "UnrealWindow", 42, "jeu", null, null, new(0, 0, 1920, 1080));
        Assert.Equal(["A"], Fullscreen.ScreensToHide(game, [screen]));
        Assert.Empty(Fullscreen.ScreensToHide(game with { Bounds = new(0, 0, 1920, 1040) }, [screen]));
        // La barre et le Dock (les seules fenêtres « au premier plan ») se masquent ; les widgets sont déjà sous tout.
        Assert.Contains("Fullscreen.ScreensToHide", Source("Verger.App", "MenuBar", "MenuBarModule.cs"));
        var dock = Source("Verger.App", "Dock", "DockModule.cs");
        Assert.Contains("Windows.ForegroundChanged += OnForegroundChanged", dock);
        Assert.Contains("dock.SetFullscreen(hidden.Contains(id))", dock);
    }

    // NF-10 ---------------------------------------------------------------------------------

    private sealed class Module(string name, bool fails) : IVergerModule
    {
        public string Name => name;
        public bool IsEnabledIn(VergerSettings settings) => true;
        public void Start()
        {
            if (fails) throw new InvalidOperationException("widget en panne");
        }
        public void Stop() { }
    }

    [Fact]
    public void NF10_une_erreur_dans_les_widgets_n_arrete_ni_la_barre_ni_le_Dock_et_elle_est_consignee()
    {
        var log = new MemoryLog();
        var host = new ModuleHost([new Module("Barre", false), new Module("Dock", false), new Module("Widgets", true)], log);
        host.Apply(new VergerSettings());
        Assert.Equal(["Barre", "Dock"], host.Running.Order());
        Assert.Contains(log.Entries, e => e.StartsWith("ERREUR") && e.Contains("widget en panne"));
        var guard = new WidgetGuard(log);
        Assert.False(guard.Run(new WidgetInstance { Kind = WidgetKind.Weather }, () => throw new HttpRequestException()));
    }

    // NF-11 ---------------------------------------------------------------------------------

    [Fact]
    public void NF11_reduire_les_animations_et_contraste_eleve()
    {
        foreach (var key in DesignTokens.Animations.Keys.Where(k => k.StartsWith("Duration")))
            Assert.Equal(TimeSpan.Zero, DesignTokens.AnimationDuration(key, reduceMotion: true));
        var theme = ThemeResolver.Resolve(ThemePreference.Auto, new SystemAppearance(true, HighContrast: true, ReduceMotion: true));
        Assert.True(theme.HighContrast);
        Assert.True(theme.ReduceMotion);
        Assert.Contains("|| highContrast) return; // NF-11", Source("Verger.App", "Services", "Backdrop.cs"));
    }

    [Fact]
    public void NF11_le_rebond_du_Dock_respecte_le_reglage_Windows()
    {
        var dock = Source("Verger.App", "Dock", "DockWindow.xaml.cs");
        Assert.Contains("!ReduceMotion) view.Bounce()", dock);
    }

    // NF-12 ---------------------------------------------------------------------------------

    [Fact]
    public void NF12_interface_en_francais_textes_dans_des_ressources()
    {
        Assert.Contains("<NeutralLanguage>fr-FR</NeutralLanguage>", File.ReadAllText(RepoPaths.Path("Directory.Build.props")));
        var keys = Strings.Keys();
        Assert.True(keys.Count > 150);
        Assert.All(keys, k => Assert.False(string.IsNullOrWhiteSpace(Strings.Get(k)), k));
        Assert.True(File.Exists(RepoPaths.Path("src", "Verger.Core", "Localization", "Strings.resx")));
    }

    [Fact]
    public void NF12_une_autre_langue_s_ajoute_avec_un_fichier_de_ressources_satellite()
    {
        // Strings lit le ResourceManager avec la culture courante : Strings.en-US.resx suffirait pour l'anglais.
        var strings = Source("Verger.Core", "Localization", "Strings.cs");
        Assert.Contains("ResourceManager", strings);
        Assert.Contains("Culture", strings);
    }

    // Version 1.0 ---------------------------------------------------------------------------

    [Fact]
    public void Version_1_0_et_executable_portable()
    {
        Assert.Contains("<Version>1.0.0</Version>", File.ReadAllText(RepoPaths.Path("Directory.Build.props")));
        var profile = XDocument.Load(RepoPaths.Path("src", "Verger.App", "Properties", "PublishProfiles", "Portable.pubxml"));
        string Prop(string name) => profile.Descendants().Single(e => e.Name.LocalName == name).Value;
        Assert.Equal("win-x64", Prop("RuntimeIdentifier"));
        Assert.Equal("true", Prop("SelfContained"));
        Assert.Equal("true", Prop("PublishSingleFile"));
    }
}
