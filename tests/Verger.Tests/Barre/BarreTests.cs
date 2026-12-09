using System.Globalization;
using System.Xml.Linq;
using Verger.Core.Input;
using Verger.Core.MenuBar;
using Verger.Core.Screens;
using Verger.Core.SystemActions;
using Verger.Core.Windows;
using Verger.Tests.Support;

namespace Verger.Tests.Barre;

public class MenusGeneriquesTests
{
    [Theory]
    [InlineData("Nouveau", "Ctrl+N")]
    [InlineData("Ouvrir…", "Ctrl+O")]
    [InlineData("Enregistrer", "Ctrl+S")]
    [InlineData("Imprimer…", "Ctrl+P")]
    [InlineData("Annuler", "Ctrl+Z")]
    [InlineData("Rétablir", "Ctrl+Y")]
    [InlineData("Couper", "Ctrl+X")]
    [InlineData("Copier", "Ctrl+C")]
    [InlineData("Coller", "Ctrl+V")]
    [InlineData("Tout sélectionner", "Ctrl+A")]
    [InlineData("Rechercher", "Ctrl+F")]
    [InlineData("Zoom avant", "Ctrl++")]
    [InlineData("Zoom arrière", "Ctrl+−")]
    [InlineData("Plein écran", "F11")]
    [InlineData("Fermer la fenêtre", "Ctrl+W")]
    public void BM05_chaque_entree_envoie_le_raccourci_standard(string label, string shortcut)
    {
        var entry = GenericMenus.All.SelectMany(m => m.Entries).OfType<ShortcutEntry>().Single(e => e.Label == label);
        Assert.Equal(KeyGesture.Parse(shortcut), entry.Gesture);
    }

    [Fact]
    public void BM05_menus_Fichier_Edition_Affichage()
    {
        Assert.Equal(["Fichier", "Édition", "Affichage"], GenericMenus.All.Select(m => m.Title));
        var edit = GenericMenus.All[1].Entries.Select(e => e?.Label ?? "—");
        Assert.Equal(["Annuler", "Rétablir", "—", "Couper", "Copier", "Coller", "Tout sélectionner", "—", "Rechercher"], edit); // maquette
        Assert.Equal("Ctrl+C", GenericMenus.All[1].Entries[4]!.Gesture.ToString());
    }

    [Fact]
    public void Sequence_de_frappes_modificateurs_puis_touche_puis_relachement()
    {
        var strokes = KeyStrokes.For(KeyGesture.Parse("Ctrl+Shift+Z"));
        Assert.Equal(
        [
            new(KeyStrokes.VkControl, false), new(KeyStrokes.VkShift, false), new('Z', false),
            new('Z', true), new(KeyStrokes.VkShift, true), new(KeyStrokes.VkControl, true),
        ], strokes);
        Assert.Equal([new KeyStroke(0x7A, false), new KeyStroke(0x7A, true)], KeyStrokes.For(KeyGesture.Parse("F11")));
    }
}

public class MenuDuLogoTests
{
    [Fact]
    public void BM03_A_propos_Parametres_Veille_Redemarrer_Arreter()
    {
        var labels = SystemActions.LogoMenu.OfType<SystemAction>().Select(SystemActions.Label);
        Assert.Equal(["À propos de ce PC", "Paramètres", "Veille", "Redémarrer", "Arrêter"], labels);
    }

    [Fact]
    public void Actions_par_les_commandes_standard_sans_droits_administrateur()
    {
        Assert.Equal(new SystemCommand("ms-settings:about", ""), SystemActions.Command(SystemAction.AboutPc));
        Assert.Equal(new SystemCommand("shutdown.exe", "/r /t 0"), SystemActions.Command(SystemAction.Restart));
        Assert.Equal(new SystemCommand("shutdown.exe", "/s /t 0"), SystemActions.Command(SystemAction.ShutDown));
        Assert.Null(SystemActions.Command(SystemAction.Sleep)); // API SetSuspendState
        Assert.All(Enum.GetValues<SystemAction>(), a => Assert.False(string.IsNullOrWhiteSpace(SystemActions.Label(a))));
    }

    [Fact]
    public void Le_logo_est_libre_et_n_est_pas_une_pomme()
    {
        var tokens = XDocument.Load(RepoPaths.Path("src", "Verger.App", "Themes", "Tokens.xaml"));
        Assert.Contains(tokens.Root!.Elements(), e => e.Attributes().Any(a => a.Value == "VergerLogoGeometry"));
        var bar = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "MenuBar", "MenuBarWindow.xaml"));
        Assert.Contains("VergerLogoGeometry", bar);
    }
}

public class IndicateursTests
{
    [Fact]
    public void BM06_date_et_heure_au_format_par_defaut()
    {
        var text = StatusFormat.Clock(new DateTime(2026, 12, 9, 21, 40, 0), "ddd d MMM HH:mm");
        Assert.Equal("mer. 9 déc. 21:40", text); // maquette
    }

    [Fact]
    public void BM06_format_choisi_et_format_invalide()
    {
        var when = new DateTime(2026, 12, 9, 21, 40, 5);
        Assert.Equal("21:40:05", StatusFormat.Clock(when, "HH:mm:ss"));
        Assert.Equal("mercredi 9 décembre", StatusFormat.Clock(when, "dddd d MMMM"));
        Assert.Equal("mer. 9 déc. 21:40", StatusFormat.Clock(when, "%"));
    }

    [Fact]
    public void L_horloge_ne_se_reveille_qu_au_changement_de_minute()
    {
        Assert.Equal(TimeSpan.FromSeconds(55), StatusFormat.UntilNextMinute(new DateTime(2026, 12, 9, 21, 40, 5)));
        Assert.Equal(TimeSpan.FromMinutes(1), StatusFormat.UntilNextMinute(new DateTime(2026, 12, 9, 21, 40, 0)));
    }

    [Theory]
    [InlineData(86, "86 %")]
    [InlineData(100.4, "100 %")]
    [InlineData(-3, "0 %")]
    public void Pourcentage_a_la_francaise(double value, string text) => Assert.Equal(text, StatusFormat.Percent(value));

    [Fact]
    public void Pictogrammes_de_batterie_wifi_et_volume()
    {
        Assert.Equal("", Glyphs.Battery(100, false));
        Assert.Equal("", Glyphs.Battery(98, true));
        Assert.Equal("", Glyphs.Battery(81, false));
        Assert.Equal("", Glyphs.Battery(2, false));
        Assert.Equal(Glyphs.WifiOff, StatusFormat.WifiGlyph(false, 3));
        Assert.Equal(Glyphs.Wifi[3], StatusFormat.WifiGlyph(true, 7));
        Assert.Equal(Glyphs.VolumeMute, StatusFormat.VolumeGlyph(80, muted: true));
        Assert.Equal(Glyphs.VolumeMute, StatusFormat.VolumeGlyph(0, muted: false));
        Assert.Equal(Glyphs.Volume[1], StatusFormat.VolumeGlyph(30, muted: false));
        Assert.Equal(Glyphs.Volume[3], StatusFormat.VolumeGlyph(100, muted: false));
    }
}

public class AppliActiveTests
{
    private static WindowInfo W(string process, string cls, string title = "", string? description = null, PixelRect bounds = default) =>
        new(1, title, cls, 10, process, null, description, bounds);

    [Theory]
    [InlineData("explorer", "CabinetWClass", "", null, "Explorateur de fichiers")]
    [InlineData("explorer", "Progman", "", null, "Bureau")]
    [InlineData("chrome", "Chrome_WidgetWin_1", "Accueil", "Google Chrome", "Google Chrome")]
    [InlineData("notepad", "Notepad", "Sans titre", "", "Notepad")]
    [InlineData("ApplicationFrameHost", "ApplicationFrameWindow", "Calculatrice", "Application Frame Host", "Application Frame Host")]
    public void BM04_nom_de_l_appli_au_premier_plan(string process, string cls, string title, string? description, string expected) =>
        Assert.Equal(expected, AppNames.Resolve(W(process, cls, title, description)));

    [Fact]
    public void Appli_du_Store_sans_description_nommee_d_apres_son_titre() =>
        Assert.Equal("Calculatrice", AppNames.Resolve(W("ApplicationFrameHost", "ApplicationFrameWindow", "Mode standard – Calculatrice")));
}

public class PleinEcranEtBandeTests
{
    private static readonly ScreenInfo Main = new("A", new PixelRect(0, 0, 1920, 1080), new PixelRect(0, 28, 1920, 1052), 1, true);
    private static readonly ScreenInfo Second = new("B", new PixelRect(1920, 0, 2560, 1440), new PixelRect(1920, 42, 2560, 1398), 1.5, false);

    private static WindowInfo Window(PixelRect bounds, string cls = "UnityWndClass", bool minimized = false) =>
        new(5, "Jeu", cls, 3, "jeu", null, null, bounds, IsMinimized: minimized);

    [Fact]
    public void BM08_seule_la_barre_de_l_ecran_en_plein_ecran_se_masque()
    {
        var game = Window(new PixelRect(1920, 0, 2560, 1440));
        Assert.Equal(["B"], Fullscreen.ScreensToHide(game, [Main, Second]));
        Assert.Empty(Fullscreen.ScreensToHide(Window(new PixelRect(0, 28, 1920, 1052)), [Main, Second])); // simplement maximisée
        Assert.Empty(Fullscreen.ScreensToHide(Window(new PixelRect(0, 0, 1920, 1080), "Progman"), [Main])); // le bureau
        Assert.Empty(Fullscreen.ScreensToHide(Window(new PixelRect(0, 0, 1920, 1080), minimized: true), [Main]));
        Assert.Empty(Fullscreen.ScreensToHide(null, [Main]));
    }

    [Theory]
    [InlineData(1.0, 28)]
    [InlineData(1.5, 42)]
    [InlineData(2.0, 56)]
    [InlineData(1.25, 35)]
    public void BM01_hauteur_de_28_px_a_toutes_les_echelles(double scale, int pixels) =>
        Assert.Equal(pixels, MenuBarLayout.HeightPixels(scale));

    [Fact]
    public void BM02_bande_reservee_en_haut_de_chaque_ecran() =>
        Assert.Equal(new PixelRect(1920, 0, 2560, 42), MenuBarLayout.Band(Second));

    [Fact]
    public void BM01_la_fenetre_de_barre_suit_la_charte()
    {
        var xaml = XDocument.Load(RepoPaths.Path("src", "Verger.App", "MenuBar", "MenuBarWindow.xaml")).Root!;
        Assert.Equal("{StaticResource MenuBarHeight}", xaml.Attribute("Height")!.Value);
        Assert.Equal("{DynamicResource BarBackgroundBrush}", xaml.Attribute("Background")!.Value);
        Assert.Equal("True", xaml.Attribute("Topmost")!.Value);
        Assert.Equal("False", xaml.Attribute("ShowInTaskbar")!.Value);
    }
}

public class CentreDeControleTests
{
    [Fact]
    public void BM07_etats_affiches_en_francais()
    {
        var state = new ControlCenterState { WifiOn = true, WifiNetwork = "Maison", BluetoothOn = true, DarkMode = true };
        Assert.Equal("Maison", state.WifiSubtitle);
        Assert.Equal("Activé", state.BluetoothSubtitle);
        Assert.Equal("Désactivé", state.DoNotDisturbSubtitle);
        Assert.Equal("Activé", state.DarkModeSubtitle);
        Assert.Equal("Désactivé", (state with { WifiOn = false }).WifiSubtitle);
        Assert.Equal("Activé", (state with { WifiNetwork = null }).WifiSubtitle);
    }

    [Fact]
    public void BM07_curseurs_bornes_de_0_a_100()
    {
        Assert.Equal(100, ControlCenterState.ClampLevel(140));
        Assert.Equal(0, ControlCenterState.ClampLevel(-2));
        Assert.Equal(43, ControlCenterState.ClampLevel(42.6));
    }

    [Fact]
    public void BM07_musique_en_cours()
    {
        Assert.Equal("Artiste", new NowPlaying("Titre du morceau", "Artiste", true).Subtitle);
        Assert.Equal("Artiste inconnu", new NowPlaying("Titre", "", false).Subtitle);
    }

    [Fact]
    public void BM07_toutes_les_commandes_presentes_dans_la_fenetre()
    {
        var xaml = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "MenuBar", "ControlCenterWindow.xaml"));
        foreach (var key in new[] { "ControlCenter.Wifi", "ControlCenter.Bluetooth", "ControlCenter.Volume", "ControlCenter.Brightness", "ControlCenter.DarkMode", "ControlCenter.DoNotDisturb", "MediaTitle" })
            Assert.Contains(key, xaml);
        Assert.Contains("{StaticResource ControlCenterWidth}", xaml);
    }
}
