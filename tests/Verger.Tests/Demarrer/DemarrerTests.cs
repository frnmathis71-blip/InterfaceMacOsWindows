using System.Xml.Linq;
using Verger.Core.Design;
using Verger.Core.Input;
using Verger.Core.Settings;
using Verger.Core.StartMenu;
using Verger.Core.SystemActions;
using Verger.Tests.Support;

namespace Verger.Tests.Demarrer;

public class ToucheWindowsTests
{
    private const int Win = KeyGesture.VkLWin, E = 'E', D = 'D', L = 'L', Tab = 0x09;

    /// <summary>Envoie chaque événement dans l'ordre et renvoie la décision du dernier.</summary>
    private static WinKeyDecision Press(WinKeyDetector d, params (int Vk, bool Up)[] events)
    {
        var decision = WinKeyDecision.PassThrough;
        foreach (var (vk, up) in events) decision = d.OnKey(vk, up, injected: false);
        return decision;
    }

    [Fact]
    public void MD01_la_touche_Windows_seule_ouvre_le_menu_de_Verger() =>
        Assert.Equal(WinKeyDecision.MaskAndOpenMenu, Press(new(), (Win, false), (Win, true)));

    [Theory]
    [InlineData(E)]
    [InlineData(D)]
    [InlineData(L)]
    [InlineData(Tab)]
    public void MD02_les_raccourcis_Windows_gardent_leur_effet(int key)
    {
        var detector = new WinKeyDetector();
        Assert.Equal(WinKeyDecision.PassThrough, detector.OnKey(Win, false, false));
        Assert.Equal(WinKeyDecision.PassThrough, detector.OnKey(key, false, false));
        Assert.Equal(WinKeyDecision.PassThrough, detector.OnKey(key, true, false));
        Assert.Equal(WinKeyDecision.PassThrough, detector.OnKey(Win, true, false)); // pas de menu après Win+touche
    }

    [Fact]
    public void Aucun_evenement_n_est_jamais_avale()
    {
        var detector = new WinKeyDetector();
        foreach (var (vk, up) in new[] { (Win, false), (E, false), (E, true), (Win, true), (Win, false) })
            Assert.Equal(WinKeyDecision.PassThrough, detector.OnKey(vk, up, false));
    }

    [Fact]
    public void Repetition_automatique_puis_relachement_seul()
    {
        var detector = new WinKeyDetector();
        Assert.Equal(WinKeyDecision.MaskAndOpenMenu, Press(detector, (Win, false), (Win, false), (Win, false), (Win, true)));
        // Un raccourci puis une pression seule : le menu s'ouvre à nouveau.
        Press(detector, (Win, false), (E, false), (E, true), (Win, true));
        Assert.Equal(WinKeyDecision.MaskAndOpenMenu, Press(detector, (KeyGesture.VkRWin, false), (KeyGesture.VkRWin, true)));
    }

    [Fact]
    public void Frappes_injectees_ignorees_et_clic_compte_comme_raccourci()
    {
        var detector = new WinKeyDetector();
        detector.OnKey(Win, false, false);
        detector.OnKey(WinKeyDetector.MaskKey, false, injected: true);
        Assert.Equal(WinKeyDecision.MaskAndOpenMenu, detector.OnKey(Win, true, false));
        detector.OnKey(Win, false, false);
        detector.OnMouseButton();
        Assert.Equal(WinKeyDecision.PassThrough, detector.OnKey(Win, true, false));
    }

    [Fact]
    public void MD11_reglage_pour_rendre_a_la_touche_son_comportement()
    {
        Assert.True(new VergerSettings().StartMenu.InterceptWindowsKey);
        var detector = new WinKeyDetector { Enabled = false };
        Assert.Equal(WinKeyDecision.PassThrough, Press(detector, (Win, false), (Win, true)));
        Assert.Contains("StartMenu.InterceptWindowsKey", File.ReadAllText(RepoPaths.Path("src", "Verger.App", "SettingsUi", "StartMenuPage.xaml")));
    }

    [Fact]
    public void La_touche_neutre_n_est_attribuee_a_rien() => Assert.Equal(0xE8, WinKeyDetector.MaskKey);
}

public class CatalogueEtRechercheTests
{
    private static readonly IReadOnlyList<AppEntry> Apps = AppCatalog.Build(
    [
        new("explorer", "Explorateur"), new("code", "Éditeur de code"), new("calc", "Calculatrice"),
        new("nav", "Navigateur"), new("mail", "Mail"), new("unins", "Désinstaller Navigateur"),
        new("readme", "Lisez-moi"), new("nav2", "Navigateur"), new("paint", "Paint"), new("", " "),
    ]);

    [Fact]
    public void MD03_toutes_les_applis_triees_a_la_francaise_sans_doublons_ni_desinstalleurs() =>
        Assert.Equal(["Calculatrice", "Éditeur de code", "Explorateur", "Mail", "Navigateur", "Paint"], Apps.Select(a => a.Name));

    [Theory]
    [InlineData("na", "Navigateur")]
    [InlineData("NAV", "Navigateur")]
    [InlineData("edi", "Éditeur de code")]
    [InlineData("éDi", "Éditeur de code")]
    [InlineData("code", "Éditeur de code")]
    [InlineData("edc", "Éditeur de code")]
    public void MD04_la_grille_se_filtre_a_la_frappe(string query, string first) =>
        Assert.Equal(first, AppSearch.Filter(Apps, query)[0].Name);

    [Fact]
    public void MD04_prefixe_avant_mot_avant_contenu_et_Entree_lance_la_premiere()
    {
        var results = AppSearch.Filter(Apps, "a").Select(a => a.Name).ToList();
        Assert.Equal("Paint", results[^1]);
        Assert.Equal("Calculatrice", AppSearch.First(Apps, "")!.Name);
        Assert.Empty(AppSearch.Filter(Apps, "zzz"));
        Assert.Null(AppSearch.First(Apps, "zzz"));
        Assert.Equal(Apps, AppSearch.Filter(Apps, "  "));
    }

    [Fact]
    public void Repliement_sans_accents_ni_majuscules() => Assert.Equal("editeur ecran", AppCatalog.Fold("Éditeur ÉCRAN"));
}

public class GrilleEtDossiersTests
{
    private static readonly IReadOnlyList<AppEntry> Apps = [.. Enumerable.Range(1, 40).Select(i => new AppEntry($"app{i}", $"Appli {i:00}"))];

    [Fact]
    public void MD05_MD06_epinglees_en_tete_puis_dossiers_puis_applis()
    {
        var s = new StartMenuSettings { PinnedApps = ["app3", "inconnue", "app1"], Folders = [new AppFolder { Name = "Jeux", Apps = ["app5", "app6"] }] };
        var content = Launchpad.Build(Apps, s);
        Assert.Equal(["app3", "app1"], content.Pinned.Select(a => a.Id));
        Assert.True(content.All[0].IsFolder);
        Assert.Equal("Jeux", content.All[0].Name);
        Assert.Equal(["app5", "app6"], content.All[0].FolderApps.Select(a => a.Id));
        Assert.DoesNotContain(content.All, t => t.App?.Id is "app5" or "app6");
        Assert.Equal(1 + 38, content.All.Count);
    }

    [Fact]
    public void MD03_pages_de_7_colonnes_sur_5_lignes()
    {
        var columns = (int)DesignTokens.Dimension("LaunchpadColumns");
        var rows = (int)DesignTokens.Dimension("LaunchpadRows");
        var pages = Launchpad.Pages(Apps, columns, rows);
        Assert.Equal([35, 5], pages.Select(p => p.Count));
        Assert.Single(Launchpad.Pages(Array.Empty<AppEntry>(), columns, rows));
    }

    [Fact]
    public void MD06_dossiers_crees_a_la_main()
    {
        var s = new StartMenuSettings();
        var jeux = StartMenuEdits.CreateFolder(s, "Jeux", "app1");
        var jeux2 = StartMenuEdits.CreateFolder(s, "Jeux", "app2");
        Assert.Equal("Jeux 2", jeux2.Name);
        StartMenuEdits.AddToFolder(s, "Jeux", "app2"); // déplacée : « Jeux 2 » se vide et disparaît
        Assert.Equal(["app1", "app2"], jeux.Apps);
        Assert.Single(s.Folders);
        StartMenuEdits.Rename(s, jeux, "  Bureautique ");
        Assert.Equal("Bureautique", jeux.Name);
        StartMenuEdits.Rename(s, jeux, " ");
        Assert.Equal("Bureautique", jeux.Name);
        StartMenuEdits.RemoveFromFolders(s, "app1");
        StartMenuEdits.RemoveFromFolders(s, "app2");
        Assert.Empty(s.Folders);
    }

    [Fact]
    public void MD05_epingler_et_desepingler()
    {
        var s = new StartMenuSettings();
        StartMenuEdits.TogglePin(s, "app1");
        StartMenuEdits.TogglePin(s, "app2");
        Assert.Equal(["app1", "app2"], s.PinnedApps);
        StartMenuEdits.TogglePin(s, "APP1");
        Assert.Equal(["app2"], s.PinnedApps);
    }
}

public class FenetreDuMenuDemarrerTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void MD07_acces_rapide_Parametres_Explorateur_Veille_Redemarrer_Arreter() =>
        Assert.Equal(["Paramètres", "Explorateur", "Veille", "Redémarrer", "Arrêter"], SystemActions.QuickAccess.Select(SystemActions.Label));

    [Fact]
    public void MD03_MD04_fenetre_conforme_a_la_charte()
    {
        var xaml = XDocument.Load(RepoPaths.Path("src", "Verger.App", "StartMenu", "StartMenuWindow.xaml"));
        Assert.Equal("{DynamicResource LaunchpadOverlayBrush}", xaml.Root!.Attribute("Background")!.Value);
        var text = xaml.ToString();
        Assert.Contains("{StaticResource LaunchpadSearchWidth}", text);
        Assert.Contains("{StaticResource LaunchpadSearchHeight}", text);
        Assert.Contains("{StaticResource LaunchpadColumnsInt}", text);
        Assert.Contains("StartMenu.Search", text);
        var tokens = XDocument.Load(RepoPaths.Path("src", "Verger.App", "Themes", "Tokens.xaml"));
        var columns = tokens.Root!.Elements().Single(e => e.Attribute(X + "Key")?.Value == "LaunchpadColumnsInt").Value;
        Assert.Equal(DesignTokens.Dimension("LaunchpadColumns"), double.Parse(columns));
    }

    [Fact]
    public void MD08_Echap_et_clic_dans_le_vide_ferment_le_menu()
    {
        var code = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "StartMenu", "StartMenuWindow.xaml.cs"));
        Assert.Contains("case Key.Escape:", code);
        Assert.Contains("OnBackgroundClick", code);
    }
}
