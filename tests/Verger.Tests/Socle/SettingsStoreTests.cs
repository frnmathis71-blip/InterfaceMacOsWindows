using Verger.Core.Logging;
using Verger.Core.Settings;
using Verger.Tests.Support;

namespace Verger.Tests.Socle;

/// <summary>RG-05 : réglages dans un fichier JSON lisible, exportable et importable.</summary>
public class SettingsStoreTests : IDisposable
{
    private readonly TempDir _dir = new();
    private readonly MemoryLog _log = new();
    private SettingsStore Store => new(_dir.File("reglages.json"), _log);

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Fichier_absent_donne_les_reglages_par_defaut()
    {
        var s = Store.Load();
        Assert.True(s.MenuBar.Enabled);
        Assert.True(s.Dock.Enabled);
        Assert.True(s.Widgets.Enabled);
        Assert.Equal(ThemePreference.Auto, s.Appearance.Theme);
        Assert.True(s.General.LaunchAtStartup);
        Assert.Equal("Ctrl+Alt+Shift+Q", s.General.EmergencyHotkey);
        Assert.True(s.Dock.HideWindowsTaskbar);
        Assert.True(s.StartMenu.InterceptWindowsKey);
        Assert.Equal(48, s.Dock.IconSize);
    }

    [Fact]
    public void Aller_retour_conserve_toutes_les_valeurs()
    {
        var s = new VergerSettings();
        s.Appearance.Theme = ThemePreference.Dark;
        s.Dock.AutoHide = true;
        s.Dock.PinnedApps.Add("Microsoft.Windows.Explorer");
        s.StartMenu.Folders.Add(new AppFolder { Name = "Jeux", Apps = ["steam"] });
        s.MenuBar.Enabled = false;
        Store.Save(s);
        var back = Store.Load();
        Assert.Equal(ThemePreference.Dark, back.Appearance.Theme);
        Assert.True(back.Dock.AutoHide);
        Assert.Equal(["Microsoft.Windows.Explorer"], back.Dock.PinnedApps);
        Assert.Equal("Jeux", back.StartMenu.Folders.Single().Name);
        Assert.False(back.MenuBar.Enabled);
        Assert.False(File.Exists(_dir.File("reglages.json.tmp")));
    }

    [Fact]
    public void Le_fichier_est_lisible_par_un_humain()
    {
        var json = SettingsStore.Serialize(new VergerSettings { StartMenu = { Folders = [new AppFolder { Name = "Bureautique" }] } });
        Assert.Contains("\n", json);
        Assert.Contains("\"theme\": \"Auto\"", json);
        Assert.Contains("\"position\": \"Bottom\"", json);
        Assert.Contains("Bureautique", json);
        Assert.DoesNotContain("\\u", json);
    }

    [Fact]
    public void Fichier_illisible_mis_de_cote_et_consigne()
    {
        File.WriteAllText(_dir.File("reglages.json"), "{ pas du json");
        var s = Store.Load();
        Assert.True(s.Dock.Enabled);
        Assert.True(File.Exists(_dir.File("reglages.json.illisible")));
        Assert.Contains(_log.Entries, e => e.StartsWith("ERREUR"));
    }

    [Fact]
    public void Les_valeurs_hors_bornes_sont_ramenees_dans_la_charte()
    {
        var s = SettingsStore.Parse("""{ "dock": { "iconSize": 500, "magnification": 9 }, "menuBar": { "clockFormat": "" } }""");
        Assert.Equal(96, s.Dock.IconSize);
        Assert.Equal(2.0, s.Dock.Magnification);
        Assert.Equal("ddd d MMM HH:mm", s.MenuBar.ClockFormat);
        Assert.NotNull(s.Widgets);
        Assert.Equal(1.0, SettingsStore.Parse("""{ "dock": { "magnification": 0 } }""").Dock.Magnification);
    }

    [Fact]
    public void Sections_absentes_completees_par_defaut()
    {
        var s = SettingsStore.Parse("""{ "general": null, "dock": { "pinnedApps": null } }""");
        Assert.NotNull(s.General);
        Assert.NotNull(s.Dock.PinnedApps);
    }

    [Fact]
    public void Export_puis_import_restitue_les_reglages()
    {
        var s = new VergerSettings();
        s.Dock.ShowOnAllScreens = true;
        var export = _dir.File("export.json");
        Store.Export(s, export);
        var imported = Store.Import(export);
        Assert.True(imported.Dock.ShowOnAllScreens);
        Assert.True(Store.Load().Dock.ShowOnAllScreens); // l'import est enregistré
    }

    [Fact]
    public void Import_d_un_fichier_invalide_refuse_sans_rien_ecraser()
    {
        var s = new VergerSettings();
        s.Dock.AutoHide = true;
        Store.Save(s);
        var bad = _dir.File("mauvais.json");
        File.WriteAllText(bad, "<html>");
        Assert.Throws<InvalidDataException>(() => Store.Import(bad));
        Assert.True(Store.Load().Dock.AutoHide);
    }

    [Fact]
    public void Version_plus_recente_refusee() =>
        Assert.Throws<InvalidDataException>(() => SettingsStore.Parse("""{ "version": 99 }"""));
}
