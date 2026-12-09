using Verger.Core.Design;
using Verger.Core.Input;
using Verger.Core.Logging;
using Verger.Core.Modules;
using Verger.Core.Screens;
using Verger.Core.Settings;
using Verger.Core.Startup;
using Verger.Core.Theming;
using Verger.Core.Tray;
using Verger.Tests.Support;

namespace Verger.Tests.Socle;

public class ThemeResolverTests
{
    [Theory]
    [InlineData(ThemePreference.Auto, true, ThemeKind.Light)]
    [InlineData(ThemePreference.Auto, false, ThemeKind.Dark)]
    [InlineData(ThemePreference.Light, false, ThemeKind.Light)]
    [InlineData(ThemePreference.Dark, true, ThemeKind.Dark)]
    public void Theme_clair_sombre_ou_automatique(ThemePreference pref, bool windowsLight, ThemeKind expected) =>
        Assert.Equal(expected, ThemeResolver.Resolve(pref, new SystemAppearance(windowsLight, false, false)).Kind);

    [Fact]
    public void Contraste_eleve_et_animations_reduites_transmis()
    {
        var r = ThemeResolver.Resolve(ThemePreference.Dark, new SystemAppearance(true, true, true));
        Assert.True(r.HighContrast);
        Assert.True(r.ReduceMotion);
    }

    [Fact]
    public void Dictionnaires_de_couleurs_existants()
    {
        foreach (var kind in Enum.GetValues<ThemeKind>())
            Assert.True(File.Exists(RepoPaths.Path(["src", "Verger.App", .. ThemeResolver.ColorDictionary(kind).Split('/')])));
    }
}

public class FileLogTests : IDisposable
{
    private readonly TempDir _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Les_erreurs_sont_consignees_avec_l_exception()
    {
        var log = new FileLog(_dir.File("sous/verger.log"), clock: () => new DateTimeOffset(2026, 12, 9, 21, 40, 0, TimeSpan.Zero));
        log.Error("Widget météo en échec", new InvalidOperationException("réseau"));
        var text = File.ReadAllText(log.FilePath);
        Assert.Contains("2026-12-09 21:40:00.000", text);
        Assert.Contains("[ERREUR] Widget météo en échec", text);
        Assert.Contains("réseau", text);
    }

    [Fact]
    public void Rotation_quand_le_journal_depasse_la_taille_maximale()
    {
        var log = new FileLog(_dir.File("verger.log"), maxBytes: 100);
        for (var i = 0; i < 10; i++) log.Info(new string('x', 40));
        Assert.True(File.Exists(_dir.File("verger.log.1")));
        Assert.True(new FileInfo(_dir.File("verger.log")).Length < 300);
    }

    [Fact]
    public void Le_journal_ne_leve_jamais()
    {
        File.WriteAllText(_dir.File("fichier"), "");
        var log = new FileLog(Path.Combine(_dir.File("fichier"), "impossible.log"));
        log.Error("rien");
    }
}

public class KeyGestureTests
{
    [Theory]
    [InlineData("Ctrl+Alt+Shift+Q", KeyModifiers.Ctrl | KeyModifiers.Alt | KeyModifiers.Shift, 'Q')]
    [InlineData("Ctrl+Alt+Maj+Q", KeyModifiers.Ctrl | KeyModifiers.Alt | KeyModifiers.Shift, 'Q')]
    [InlineData("ctrl+n", KeyModifiers.Ctrl, 'N')]
    [InlineData("Win+E", KeyModifiers.Win, 'E')]
    [InlineData("F11", KeyModifiers.None, 0x7A)]
    [InlineData("Ctrl++", KeyModifiers.Ctrl, KeyGesture.VkPlus)]
    [InlineData("Ctrl+−", KeyModifiers.Ctrl, KeyGesture.VkMinus)]
    public void Lecture_des_raccourcis(string text, KeyModifiers modifiers, int key) =>
        Assert.Equal(new KeyGesture(modifiers, key), KeyGesture.Parse(text));

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+")]
    [InlineData("Hyper+Q")]
    [InlineData("F30")]
    public void Raccourcis_invalides_refuses(string text) => Assert.False(KeyGesture.TryParse(text, out _));

    [Theory]
    [InlineData("Ctrl+Alt+Shift+Q", "Ctrl+Alt+Maj+Q")]
    [InlineData("F11", "F11")]
    [InlineData("Ctrl++", "Ctrl++")]
    [InlineData("Win+Tab", "Win+Tab")]
    [InlineData("Ctrl+Espace", "Ctrl+Espace")]
    public void Affichage_en_francais(string text, string shown) => Assert.Equal(shown, KeyGesture.Parse(text).ToString());
}

public class ScreenChangesTests
{
    private static ScreenInfo S(string id, int left, int width = 1920, double scale = 1, bool primary = false) =>
        new(id, new PixelRect(left, 0, width, 1080), new PixelRect(left, 0, width, 1040), scale, primary);

    [Fact]
    public void Branchement_retrait_et_changement_de_resolution_detectes()
    {
        var before = new[] { S("\\\\.\\DISPLAY1", 0, primary: true), S("\\\\.\\DISPLAY2", 1920) };
        var after = new[] { S("\\\\.\\DISPLAY1", 0, 2560, primary: true), S("\\\\.\\DISPLAY3", 2560, scale: 1.5) };
        var changes = ScreenChanges.Between(before, after);
        Assert.Equal("\\\\.\\DISPLAY3", changes.Added.Single().Id);
        Assert.Equal("\\\\.\\DISPLAY2", changes.Removed.Single().Id);
        Assert.Equal("\\\\.\\DISPLAY1", changes.Changed.Single().Id);
        Assert.False(changes.IsEmpty);
    }

    [Fact]
    public void Aucun_changement()
    {
        var screens = new[] { S("A", 0, primary: true) };
        Assert.True(ScreenChanges.Between(screens, screens).IsEmpty);
    }

    [Fact]
    public void Ecran_sous_la_souris_ou_principal()
    {
        var screens = new[] { S("A", 0, primary: true), S("B", 1920) };
        Assert.Equal("B", ScreenChanges.At(screens, 2000, 10).Id);
        Assert.Equal("A", ScreenChanges.At(screens, 10, 10).Id);
        Assert.Equal("A", ScreenChanges.At(screens, -500, 10).Id);
    }
}

public class StartupRegistrationTests
{
    private sealed class FakeRunKey : IRunKey
    {
        public Dictionary<string, string> Values { get; } = [];
        public string? Get(string name) => Values.GetValueOrDefault(name);
        public void Set(string name, string command) => Values[name] = command;
        public void Delete(string name) => Values.Remove(name);
    }

    [Fact]
    public void Lancement_au_demarrage_active_puis_desactive()
    {
        var key = new FakeRunKey();
        var startup = new StartupRegistration(key);
        startup.Apply(true, @"C:\Outils\Verger\Verger.exe");
        Assert.Equal("\"C:\\Outils\\Verger\\Verger.exe\" --demarrage", key.Values["Verger"]);
        Assert.True(startup.IsEnabled(@"C:\Outils\Verger\Verger.exe"));
        startup.Apply(false, @"C:\Outils\Verger\Verger.exe");
        Assert.Empty(key.Values);
    }

    [Fact]
    public void Chemin_mis_a_jour_si_l_executable_a_bouge()
    {
        var key = new FakeRunKey { Values = { ["Verger"] = "\"D:\\ancien\\Verger.exe\" --demarrage" } };
        new StartupRegistration(key).Apply(true, @"C:\nouveau\Verger.exe");
        Assert.Contains("nouveau", key.Values["Verger"]);
    }
}

public class ModuleHostTests
{
    private sealed class FakeModule(string name, Func<VergerSettings, bool> enabled, bool failOnStart = false) : IVergerModule
    {
        public string Name { get; } = name;
        public int Starts { get; private set; }
        public int Stops { get; private set; }
        public bool IsEnabledIn(VergerSettings settings) => enabled(settings);
        public void Start()
        {
            Starts++;
            if (failOnStart) throw new InvalidOperationException("panne");
        }
        public void Stop() => Stops++;
    }

    [Fact]
    public void Barre_Dock_et_widgets_activables_independamment()
    {
        var bar = new FakeModule("Barre", s => s.MenuBar.Enabled);
        var dock = new FakeModule("Dock", s => s.Dock.Enabled);
        var widgets = new FakeModule("Widgets", s => s.Widgets.Enabled);
        var host = new ModuleHost([bar, dock, widgets], new MemoryLog());
        var settings = new VergerSettings();
        host.Apply(settings);
        Assert.Equal(3, host.Running.Count);
        settings.Dock.Enabled = false;
        host.Apply(settings);
        Assert.Equal(["Barre", "Widgets"], host.Running.Order());
        Assert.Equal(1, dock.Stops);
        Assert.Equal(1, bar.Starts); // les autres ne sont pas redémarrés
    }

    [Fact]
    public void Un_module_en_panne_n_empeche_pas_les_autres()
    {
        var log = new MemoryLog();
        var broken = new FakeModule("Widgets", _ => true, failOnStart: true);
        var bar = new FakeModule("Barre", _ => true);
        var host = new ModuleHost([broken, bar], log);
        host.Apply(new VergerSettings());
        Assert.Equal(["Barre"], host.Running);
        Assert.Contains(log.Entries, e => e.Contains("Widgets") && e.Contains("panne"));
    }

    [Fact]
    public void Pause_arrete_tout_et_reprise_relance()
    {
        var bar = new FakeModule("Barre", _ => true);
        var host = new ModuleHost([bar], new MemoryLog());
        var settings = new VergerSettings();
        host.Apply(settings);
        host.Pause(settings);
        Assert.True(host.IsPaused);
        Assert.Empty(host.Running);
        host.Resume(settings);
        Assert.Equal(2, bar.Starts);
        host.StopAll();
        Assert.Equal(2, bar.Stops);
    }
}

public class TrayAndTabsTests
{
    [Fact]
    public void Menu_de_notification_Reglages_Barre_Windows_Pause_Quitter()
    {
        var items = TrayMenu.Build(taskbarVisible: false, paused: false);
        Assert.Equal([TrayCommand.OpenSettings, TrayCommand.ToggleTaskbar, TrayCommand.TogglePause, TrayCommand.Quit], items.Select(i => i.Command));
        Assert.Equal("Afficher la barre Windows", items[1].Label);
        Assert.Equal("Pause", items[2].Label);
        var other = TrayMenu.Build(taskbarVisible: true, paused: true);
        Assert.Equal("Masquer la barre Windows", other[1].Label);
        Assert.Equal("Reprendre", other[2].Label);
    }

    [Fact]
    public void Onglets_de_reglages_dans_l_ordre_de_la_maquette()
    {
        var tabs = SettingsTabs.All();
        Assert.Equal(["Général", "Apparence", "Barre de menu", "Dock", "Menu Démarrer", "Widgets", "Raccourcis clavier", "À propos de Verger"], tabs.Select(t => t.Title));
        Assert.Equal("#3B82F6", tabs.Single(t => t.Id == "Dock").Color);
        Assert.All(tabs, t => Assert.Contains(t.Color, DesignTokens.SettingsTabColors.Values));
    }
}
