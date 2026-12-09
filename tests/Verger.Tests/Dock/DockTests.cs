using System.Xml.Linq;
using Verger.Core.Dock;
using Verger.Core.Screens;
using Verger.Core.Settings;
using Verger.Core.Windows;
using Verger.Tests.Support;

namespace Verger.Tests.Dock;

public class LoupeTests
{
    [Fact]
    public void DK03_courbe_cos_carre_de_la_charte()
    {
        Assert.Equal(2.0, Magnification.Scale(0, 2.0), 6);
        Assert.Equal(1.5, Magnification.Scale(1.5, 2.0), 6);   // cos²(π/4) = 0,5
        Assert.Equal(1.0, Magnification.Scale(3, 2.0), 6);     // au-delà de la portée de 3 icônes
        Assert.Equal(Magnification.Scale(-1, 1.8), Magnification.Scale(1, 1.8), 9);
    }

    [Fact]
    public void DK03_loupe_desactivable()
    {
        Assert.All(Magnification.Scales(10, 100, 48, 8, 1.0), s => Assert.Equal(1.0, s));
        Assert.All(Magnification.Scales(10, null, 48, 8, 2.0), s => Assert.Equal(1.0, s));
    }

    [Fact]
    public void DK03_grossissement_maximal_sous_le_pointeur_et_decroissant()
    {
        // Centre de l'icône 2 : marge 8 + 2 × (48 + 8) + 24 = 144.
        var scales = Magnification.Scales(7, 144, 48, 8, 2.0);
        Assert.Equal(2.0, scales[2], 6);
        Assert.True(scales[1] > scales[0] && scales[3] > scales[4] && scales[4] > scales[5]);
        Assert.Equal(1.0, scales[6], 6);
    }
}

public class ModeleDuDockTests
{
    private static WindowInfo W(int handle, string exe, string title = "Fenêtre", bool tool = false, nint owner = 0, bool minimized = false) =>
        new(handle, title, "Classe", 100 + handle, Path.GetFileNameWithoutExtension(exe), exe, null, new PixelRect(0, 0, 800, 600), true, minimized, tool, owner);

    private static string? Name(string id) => id.EndsWith("chrome.exe") ? "Navigateur" : null;

    [Fact]
    public void DK02_epinglees_puis_ouvertes_avec_un_point_sous_les_ouvertes()
    {
        var pinned = new List<string> { @"C:\Apps\Explorer.exe", @"C:\Apps\chrome.exe" };
        var windows = new[] { W(1, @"c:\apps\chrome.exe"), W(2, @"C:\Apps\code.exe"), W(3, @"C:\Apps\chrome.exe", "Onglet 2") };
        var items = DockModel.Build(pinned, windows, Name);
        var apps = items.Where(i => i.Kind == DockItemKind.App).ToList();
        Assert.Equal([@"c:\apps\explorer.exe", @"c:\apps\chrome.exe", @"c:\apps\code.exe"], apps.Select(a => a.Id));
        Assert.False(apps[0].ShowIndicator);
        Assert.True(apps[1].ShowIndicator);
        Assert.Equal(2, apps[1].Windows.Count);
        Assert.Equal("Navigateur", apps[1].Name);
        Assert.False(apps[2].IsPinned);
        Assert.Equal([DockItemKind.Separator, DockItemKind.StartMenu, DockItemKind.Trash], items.TakeLast(3).Select(i => i.Kind)); // MD-10, DK-07
    }

    [Fact]
    public void Fenetres_outils_possedees_ou_sans_titre_exclues()
    {
        var windows = new[] { W(1, "a.exe", tool: true), W(2, "b.exe", owner: 9), W(3, "c.exe", title: ""), W(4, "d.exe") };
        var apps = DockModel.Build([], windows, _ => null).Where(i => i.Kind == DockItemKind.App);
        Assert.Equal(["d.exe"], apps.Select(a => a.Id));
    }

    [Theory]
    [InlineData(0, "")]
    [InlineData(3, "3")]
    [InlineData(150, "99+")]
    public void DK10_pastilles(int count, string text) => Assert.Equal(text, DockModel.BadgeText(count));
}

public class ClicDuDockTests
{
    private static WindowInfo W(int handle, bool minimized = false) =>
        new(handle, "Doc", "C", 1, "app", "app.exe", null, default, true, minimized);

    private static DockItem App(params WindowInfo[] windows) => new(DockItemKind.App, "app.exe", "App", true, windows);

    [Fact]
    public void DK04_lance_active_ou_reduit()
    {
        Assert.Equal(DockClickAction.Launch, DockClick.Decide(App(), 0));
        Assert.Equal(DockClickAction.Activate, DockClick.Decide(App(W(5)), 99));
        Assert.Equal(DockClickAction.Minimize, DockClick.Decide(App(W(5)), 5));
        Assert.Equal(DockClickAction.Activate, DockClick.Decide(App(W(5, minimized: true)), 5));
        Assert.Equal(DockClickAction.OpenStartMenu, DockClick.Decide(new DockItem(DockItemKind.StartMenu, DockModel.StartMenuId, "", true, []), 0));
        Assert.Equal(DockClickAction.OpenTrash, DockClick.Decide(new DockItem(DockItemKind.Trash, DockModel.TrashId, "", true, []), 0));
    }

    [Fact]
    public void Fenetre_ramenee_la_plus_recente_non_reduite()
    {
        Assert.Equal(7, DockClick.Target(App(W(6, minimized: true), W(7)))!.Handle);
        Assert.Equal(6, DockClick.Target(App(W(6, minimized: true)))!.Handle);
    }
}

public class MenuContextuelDuDockTests
{
    [Fact]
    public void DK05_liste_des_fenetres_garder_afficher_quitter()
    {
        var path = Path.Combine(Path.GetTempPath(), "app.exe");
        var item = new DockItem(DockItemKind.App, path, "App", false,
            [new WindowInfo(1, "Rapport.docx", "C", 1, "app", path, null, default)]);
        var labels = DockContextMenu.Build(item).Select(e => e?.Label ?? "—");
        Assert.Equal(["Rapport.docx", "—", "Garder dans le Dock", "Afficher dans l'Explorateur", "—", "Quitter"], labels);
    }

    [Fact]
    public void Appli_epinglee_fermee_peut_etre_retiree()
    {
        var item = new DockItem(DockItemKind.App, "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", "Calculatrice", true, []);
        Assert.Equal(["Retirer du Dock"], DockContextMenu.Build(item).Select(e => e!.Label));
        Assert.Equal(DockMenuCommand.EmptyTrash, DockContextMenu.Build(new DockItem(DockItemKind.Trash, DockModel.TrashId, "", true, [])).Single()!.Command);
    }
}

public class EpinglageTests
{
    [Fact]
    public void DK06_epingler_retirer_reordonner()
    {
        var pinned = new List<string> { "a", "b", "c" };
        PinnedApps.Pin(pinned, "d", 1);
        Assert.Equal(["a", "d", "b", "c"], pinned);
        PinnedApps.Pin(pinned, "B");
        Assert.Equal(4, pinned.Count); // pas de doublon
        PinnedApps.Move(pinned, "c", 0);
        Assert.Equal(["c", "a", "d", "b"], pinned);
        PinnedApps.Move(pinned, "nouvelle", 99);
        Assert.Equal("nouvelle", pinned[^1]);
        PinnedApps.Unpin(pinned, "A");
        Assert.DoesNotContain("a", pinned);
    }

    [Theory]
    [InlineData("jeu.exe", true)]
    [InlineData("Outil.LNK", true)]
    [InlineData("photo.png", false)]
    public void DK06_seuls_programmes_et_raccourcis_s_epinglent(string file, bool ok) => Assert.Equal(ok, PinnedApps.CanPin(file));

    [Fact]
    public void DK07_la_corbeille_refuse_les_racines_et_les_chemins_relatifs()
    {
        var doc = Path.Combine(Path.GetTempPath(), "verger", "doc.txt");
        Assert.True(Trash.Accepts([doc]));
        Assert.False(Trash.Accepts([]));
        Assert.False(Trash.Accepts([Path.GetPathRoot(doc)!]));
        Assert.False(Trash.Accepts(["doc.txt"]));
    }
}

public class DispositionDuDockTests
{
    private static readonly ScreenInfo Main = new("A", new PixelRect(0, 0, 1920, 1080), default, 1, true);
    private static readonly ScreenInfo Second = new("B", new PixelRect(1920, 0, 2560, 1440), default, 1.5, false);

    [Fact]
    public void DK01_DK12_ecran_principal_ou_chaque_ecran()
    {
        Assert.Equal(["A"], DockLayout.Screens([Second, Main], everyScreen: false).Select(s => s.Id));
        Assert.Equal(["B", "A"], DockLayout.Screens([Second, Main], everyScreen: true).Select(s => s.Id));
    }

    [Fact]
    public void Dimensions_issues_des_jetons()
    {
        Assert.Equal(68, DockLayout.Thickness(48));              // 48 + 2 × 8 + 4
        Assert.Equal(2 * 8 + 3 * 48 + 1 * (1 + 8) + 3 * 8, DockLayout.Length(4, 1, 48));
        Assert.True(DockLayout.WindowThickness(48, 2.0) >= DockLayout.Thickness(48) + 48);
    }

    [Fact]
    public void Bande_reservee_selon_la_position_et_l_echelle()
    {
        Assert.Equal(new PixelRect(1920, 1440 - 114, 2560, 114), DockLayout.ReservedBand(Second, DockPosition.Bottom, 48)); // (68 + 8) × 1,5
        Assert.Equal(new PixelRect(0, 0, 76, 1080), DockLayout.ReservedBand(Main, DockPosition.Left, 48));
        Assert.Equal(new PixelRect(1920 - 76, 0, 76, 1080), DockLayout.ReservedBand(Main, DockPosition.Right, 48));
    }

    [Fact]
    public void DK01_le_dock_suit_la_charte()
    {
        var plate = XDocument.Load(RepoPaths.Path("src", "Verger.App", "Dock", "DockWindow.xaml")).Descendants().Single(e => e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml"))?.Value == "Plate");
        Assert.Equal("{DynamicResource DockBackgroundBrush}", plate.Attribute("Background")!.Value);
        Assert.Equal("{StaticResource RadiusDock}", plate.Attribute("CornerRadius")!.Value);
        Assert.Equal("{StaticResource BorderThickness}", plate.Attribute("BorderThickness")!.Value);
    }
}

public class MasquageAutomatiqueTests
{
    private static readonly DateTime T0 = new(2026, 12, 9, 21, 40, 0);

    [Fact]
    public void DK08_se_masque_apres_le_depart_du_pointeur_et_revient_au_bord()
    {
        var state = new AutoHideState(TimeSpan.FromMilliseconds(500));
        Assert.False(state.Update(true, false, false, false, T0));
        Assert.True(state.Visible);
        Assert.True(state.Update(true, false, false, false, T0.AddMilliseconds(600)));
        Assert.False(state.Visible);
        Assert.True(state.Update(true, pointerAtEdge: true, false, false, T0.AddSeconds(2)));
        Assert.True(state.Visible);
    }

    [Fact]
    public void DK08_reste_affiche_au_survol_menu_ouvert_ou_option_desactivee()
    {
        var state = new AutoHideState(TimeSpan.Zero);
        state.Update(true, false, pointerOverDock: true, false, T0);
        state.Update(true, false, pointerOverDock: true, false, T0.AddSeconds(5));
        Assert.True(state.Visible);
        state.Update(true, false, false, menuOpen: true, T0.AddSeconds(6));
        Assert.True(state.Visible);
        state.Update(false, false, false, false, T0.AddSeconds(9));
        Assert.True(state.Visible);
    }

    [Fact]
    public void DK09_DK11_barre_Windows_masquee_par_defaut_et_reglages_du_dock()
    {
        var s = new VergerSettings().Dock;
        Assert.True(s.HideWindowsTaskbar);
        Assert.False(s.AutoHide);
        Assert.False(s.ShowOnAllScreens);
        Assert.Equal(DockPosition.Bottom, s.Position);
        var page = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "SettingsUi", "DockPage.xaml"));
        foreach (var key in new[] { "Dock.Size", "Dock.Magnification", "Dock.AutoHide", "Dock.AllScreens", "Dock.AnimateLaunch", "Dock.Position", "TaskbarButton" })
            Assert.Contains(key, page);
    }
}
