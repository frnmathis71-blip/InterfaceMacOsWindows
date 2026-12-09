using System.Net;
using Verger.Core.Design;
using Verger.Core.Logging;
using Verger.Core.Screens;
using Verger.Core.Settings;
using Verger.Core.Widgets;
using Verger.Tests.Support;

namespace Verger.Tests.Widgets;

internal static class Ecrans
{
    public static readonly ScreenInfo Principal = new("\\\\.\\DISPLAY1", new(0, 0, 1920, 1080), new(0, 0, 1920, 1040), 1, true);
    public static readonly ScreenInfo Second150 = new("\\\\.\\DISPLAY2", new(1920, 0, 2880, 1620), new(1920, 0, 2880, 1580), 1.5, false);
}

public class DispositionDesWidgetsTests
{
    [Fact]
    public void WG01_la_disposition_par_defaut_reprend_les_sept_widgets_de_la_maquette()
    {
        var widgets = WidgetLayout.Default(Ecrans.Principal);
        Assert.Equal(7, widgets.Count);
        Assert.Equal([WidgetKind.Clock, WidgetKind.Weather, WidgetKind.Calendar, WidgetKind.Music, WidgetKind.System, WidgetKind.Notes, WidgetKind.Photo],
            widgets.Select(w => w.Kind));
        Assert.All(widgets, w => Assert.Equal(Ecrans.Principal.Id, w.ScreenId));
        Assert.Equal(7, widgets.Select(w => w.Id).Distinct().Count());
    }

    [Fact]
    public void Les_widgets_par_defaut_respectent_les_marges_de_la_charte()
    {
        var widgets = WidgetLayout.Default(Ecrans.Principal);
        var margin = DesignTokens.Dimension("WidgetMargin");
        var left = widgets.Where(w => w.X < 960).ToList();
        var right = widgets.Where(w => w.X >= 960).ToList();
        Assert.All(left, w => Assert.Equal(margin, w.X));
        Assert.All(right, w => Assert.Equal(1920 - margin - DesignTokens.Dimension("WidgetWidthSmall"), w.X));
        // sous la barre de menu, et sans chevauchement vertical dans une colonne
        foreach (var column in new[] { left, right })
        {
            Assert.Equal(DesignTokens.Dimension("MenuBarHeight") + margin, column[0].Y);
            for (var i = 1; i < column.Count; i++)
            {
                var previous = column[i - 1];
                Assert.Equal(previous.Y + WidgetLayout.Height(previous.Kind, previous.Size) + DesignTokens.Dimension("WidgetGap"), column[i].Y);
            }
        }
    }

    [Theory]
    [InlineData(WidgetSize.Small, 300)]
    [InlineData(WidgetSize.Large, 420)]
    public void WG06_deux_tailles_par_widget(WidgetSize size, double width) => Assert.Equal(width, WidgetLayout.Width(size));

    [Fact]
    public void WG06_la_grande_taille_garde_les_proportions()
    {
        foreach (var kind in WidgetLayout.Catalog)
            Assert.True(WidgetLayout.Height(kind, WidgetSize.Large) > WidgetLayout.Height(kind, WidgetSize.Small));
    }

    [Fact]
    public void WG06_position_memorisee_pour_l_ecran_ou_le_widget_est_pose()
    {
        var widget = new WidgetInstance { Kind = WidgetKind.Clock, ScreenId = Ecrans.Principal.Id, X = 32, Y = 64 };
        WidgetLayout.Move(widget, Ecrans.Second150.Id, 400.4, 250.6);
        Assert.Equal((Ecrans.Second150.Id, 400d, 251d), (widget.ScreenId, widget.X, widget.Y));
        var (screen, x, y) = WidgetLayout.Place(widget, [Ecrans.Principal, Ecrans.Second150]);
        Assert.Equal((Ecrans.Second150, 400d, 251d), (screen, x, y));
    }

    [Fact]
    public void WG01_ecran_debranche_le_widget_revient_sur_l_ecran_principal_sans_perdre_sa_position()
    {
        var widget = new WidgetInstance { Kind = WidgetKind.Clock, ScreenId = Ecrans.Second150.Id, X = 1700, Y = 900 };
        var (screen, x, y) = WidgetLayout.Place(widget, [Ecrans.Principal]);
        Assert.Same(Ecrans.Principal, screen);
        Assert.Equal(1920 - 300, x); // ramené dans l'écran
        Assert.InRange(y, 0, 1080 - WidgetLayout.Height(WidgetKind.Clock, WidgetSize.Small));
        Assert.Equal((1700d, 900d), (widget.X, widget.Y)); // la position mémorisée reste intacte
        Assert.Same(Ecrans.Second150, WidgetLayout.Place(widget, [Ecrans.Principal, Ecrans.Second150]).Screen);
    }

    [Fact]
    public void Ecran_a_150_pour_cent_les_positions_sont_en_DIP()
    {
        var widget = new WidgetInstance { Kind = WidgetKind.Notes, ScreenId = Ecrans.Second150.Id, X = 5000, Y = 10 };
        var (_, x, _) = WidgetLayout.Place(widget, [Ecrans.Principal, Ecrans.Second150]);
        Assert.Equal(2880 / 1.5 - 300, x);
    }

    [Fact]
    public void WG07_un_widget_ajoute_se_place_sous_les_autres()
    {
        var widgets = WidgetLayout.Default(Ecrans.Principal);
        var added = WidgetLayout.Add(widgets, WidgetKind.Battery, Ecrans.Principal);
        Assert.Equal(8, widgets.Count);
        Assert.Equal(DesignTokens.Dimension("WidgetMargin"), added.X);
        var calendar = widgets.Single(w => w.Kind == WidgetKind.Calendar);
        Assert.Equal(calendar.Y + WidgetLayout.Height(WidgetKind.Calendar, WidgetSize.Small) + DesignTokens.Dimension("WidgetGap"), added.Y);
    }

    [Fact]
    public void WG07_le_premier_widget_d_un_bureau_vide_se_place_sous_la_barre()
    {
        var widgets = new List<WidgetInstance>();
        var added = WidgetLayout.Add(widgets, WidgetKind.Clock, Ecrans.Principal);
        Assert.Equal(DesignTokens.Dimension("MenuBarHeight") + DesignTokens.Dimension("WidgetMargin"), added.Y);
    }

    [Fact]
    public void Le_catalogue_compte_huit_widgets_tous_nommes_en_francais()
    {
        Assert.Equal(8, WidgetLayout.Catalog.Count);
        Assert.Equal(["Horloge", "Météo", "Photo", "Musique", "Calendrier", "Batterie", "Système", "Notes"], WidgetLayout.Catalog.Select(WidgetLayout.Title));
    }
}

public class ReglagesDesWidgetsTests
{
    [Fact]
    public void Les_widgets_et_leurs_positions_sont_enregistres_et_relus()
    {
        using var dir = new TempDir();
        var store = new SettingsStore(dir.File("reglages.json"), new MemoryLog());
        var settings = new VergerSettings();
        settings.Widgets.Instances = WidgetLayout.Default(Ecrans.Principal);
        settings.Widgets.Instances[0].Size = WidgetSize.Large;
        WidgetLayout.Move(settings.Widgets.Instances[1], Ecrans.Second150.Id, 120, 80);
        settings.Widgets.NotesText = "Acheter du pain\nAppeler Léa";
        settings.Widgets.WeatherCity = "Lyon";
        store.Save(settings);

        var json = File.ReadAllText(dir.File("reglages.json"));
        Assert.Contains("\"kind\": \"Clock\"", json); // lisible à la main
        Assert.Contains("\"size\": \"Large\"", json);

        var read = store.Load().Widgets;
        Assert.Equal(7, read.Instances!.Count);
        Assert.Equal(WidgetSize.Large, read.Instances[0].Size);
        Assert.Equal((Ecrans.Second150.Id, 120d, 80d), (read.Instances[1].ScreenId, read.Instances[1].X, read.Instances[1].Y));
        Assert.Equal("Acheter du pain\nAppeler Léa", read.NotesText);
        Assert.Equal("Lyon", read.WeatherCity);
    }

    [Fact]
    public void Au_premier_lancement_aucun_widget_n_est_encore_pose()
    {
        // null → le module pose la disposition de la maquette ; une liste vide = l'utilisateur a tout retiré.
        Assert.Null(new VergerSettings().Widgets.Instances);
    }

    [Fact]
    public void L_intervalle_du_diaporama_est_borne()
    {
        var settings = SettingsStore.Parse("""{ "widgets": { "photoIntervalSeconds": 1 } }""");
        Assert.Equal(5, settings.Widgets.PhotoIntervalSeconds);
        settings = SettingsStore.Parse("""{ "widgets": { "photoIntervalSeconds": 999999 } }""");
        Assert.Equal(3600, settings.Widgets.PhotoIntervalSeconds);
    }

    [Fact]
    public void WG07_la_page_Widgets_permet_d_ajouter_de_retirer_et_de_choisir_la_taille()
    {
        var page = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "SettingsUi", "WidgetsPage.xaml.cs"));
        Assert.Contains("WidgetLayout.Add(", page);
        Assert.Contains("Instances.Remove(", page);
        Assert.Contains("WidgetSize.Large", page);
        var xaml = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "SettingsUi", "WidgetsPage.xaml"));
        Assert.Contains("Widgets.City", xaml);
        Assert.Contains("Widgets.PhotoPath", xaml);
    }
}

public class HorlogeEtCalendrierTests
{
    [Fact]
    public void WG02_horloge_et_date_en_francais()
    {
        var now = new DateTime(2026, 12, 9, 7, 5, 0);
        Assert.Equal("07:05", ClockText.Time(now));
        Assert.Equal("Mercredi 9 décembre", ClockText.Date(now));
    }

    [Fact]
    public void WG08_decembre_2026_commence_un_mardi()
    {
        var month = CalendarMonth.Build(2026, 12, new DateOnly(2026, 12, 9));
        Assert.Equal("Décembre 2026", month.Title);
        Assert.Equal(["L", "M", "M", "J", "V", "S", "D"], month.DayHeaders);
        Assert.Equal([null, 1, 2, 3, 4, 5, 6], month.Weeks[0]);
        Assert.Equal(5, month.Weeks.Count);
        Assert.Equal([28, 29, 30, 31, null, null, null], month.Weeks[^1]);
        Assert.Equal(9, month.Today);
    }

    [Fact]
    public void WG08_le_jour_courant_n_est_mis_en_avant_que_dans_son_mois()
    {
        Assert.Null(CalendarMonth.Build(2026, 11, new DateOnly(2026, 12, 9)).Today);
        Assert.Null(CalendarMonth.Build(2025, 12, new DateOnly(2026, 12, 9)).Today);
    }

    [Theory]
    [InlineData(2026, 2, 5)]  // février 2026 commence un dimanche
    [InlineData(2021, 2, 4)]  // février 2021 : du lundi 1er au dimanche 28
    [InlineData(2026, 3, 6)]  // mars 2026 : commence un dimanche, 31 jours
    public void WG08_nombre_de_semaines(int year, int month, int minWeeks)
    {
        var m = CalendarMonth.Build(year, month, new DateOnly(2026, 12, 9));
        Assert.True(m.Weeks.Count >= minWeeks);
        Assert.All(m.Weeks, w => Assert.Equal(7, w.Count));
        Assert.Equal(DateTime.DaysInMonth(year, month), m.Weeks.SelectMany(w => w).Count(d => d is not null));
    }

    [Fact]
    public void WG08_fevrier_2021_tient_en_quatre_semaines_et_mars_2026_en_six()
    {
        Assert.Equal(4, CalendarMonth.Build(2021, 2, default).Weeks.Count);
        Assert.Equal(6, CalendarMonth.Build(2026, 3, default).Weeks.Count);
    }
}

public class SystemeEtBatterieTests
{
    [Fact]
    public void WG10_rafraichissement_toutes_les_deux_secondes() => Assert.Equal(TimeSpan.FromSeconds(2), SystemMetrics.RefreshInterval);

    [Fact]
    public void WG10_utilisation_du_processeur_entre_deux_releves()
    {
        // 1 000 de temps total (noyau 600 dont 300 d'inactivité + utilisateur 400) → 70 % d'activité
        Assert.Equal(70, SystemMetrics.CpuPercent((1000, 2000, 3000), (1300, 2600, 3400)), 3);
        Assert.Equal(0, SystemMetrics.CpuPercent((1, 1, 1), (1, 1, 1)));
    }

    [Fact]
    public void WG10_memoire_en_go_a_la_francaise()
    {
        const ulong Gb = 1024UL * 1024 * 1024;
        Assert.Equal("6,6 / 16 Go", SystemMetrics.Memory((ulong)(6.6 * Gb), 16 * Gb));
    }

    [Theory]
    [InlineData(false, false, "Pas de batterie")]
    [InlineData(true, true, "En charge")]
    [InlineData(true, false, "Sur batterie")]
    public void WG09_etat_de_la_batterie(bool hasBattery, bool charging, string expected) =>
        Assert.Equal(expected, SystemMetrics.BatteryState(hasBattery, charging));

    [Fact]
    public void Les_jauges_suivent_la_charte()
    {
        var controls = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "Themes", "Controls.xaml"));
        Assert.Contains("x:Key=\"WidgetGauge\"", controls);
        Assert.Contains("<Setter Property=\"Height\" Value=\"6\" />", controls);
        Assert.Contains("TrackBackgroundBrush", controls);
        var views = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "Widgets", "WidgetViews.cs"));
        Assert.Contains("Gauge(\"AccentBrush\")", views);   // processeur
        Assert.Contains("Gauge(\"MemoryBrush\")", views);   // mémoire
        Assert.Contains("Gauge(\"SuccessBrush\")", views);  // batterie
        Assert.Contains("\"Widget.Notes\", \"WarningBrush\"", views);
        Assert.Contains("\"DangerBrush\"", views);          // jour courant du calendrier
    }

    [Fact]
    public void La_carte_de_widget_suit_la_charte()
    {
        var doc = XamlResources.Load("Themes", "Controls.xaml");
        var card = doc.Descendants().Single(e => e.Name.LocalName == "Style" && (string?)e.Attribute(System.Xml.Linq.XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml")) == "WidgetCard");
        var setters = card.Elements().ToDictionary(e => (string)e.Attribute("Property")!, e => (string)e.Attribute("Value")!);
        Assert.Equal("{DynamicResource SurfaceBackgroundBrush}", setters["Background"]);
        Assert.Equal("{StaticResource RadiusWidget}", setters["CornerRadius"]);
        Assert.Equal("{StaticResource BorderThickness}", setters["BorderThickness"]);
        var padding = XamlResources.Values(doc, "Thickness")["WidgetPaddingThickness"];
        Assert.Equal(DesignTokens.Dimension("WidgetPadding").ToString(), padding);
    }
}

public class PhotoEtNotesTests
{
    [Fact]
    public void WG04_diaporama_des_images_d_un_dossier_triees_par_nom()
    {
        using var dir = new TempDir();
        foreach (var name in new[] { "b.JPG", "a.png", "notes.txt", "c.webp" }) File.WriteAllBytes(dir.File(name), [0]);
        var show = Slideshow.From(dir.Root);
        Assert.Equal(["a.png", "b.JPG", "c.webp"], show.Images.Select(Path.GetFileName));
        Assert.Equal("a.png", Path.GetFileName(show.Current));
        Assert.Equal("b.JPG", Path.GetFileName(show.Next()));
        show.Next();
        Assert.Equal("a.png", Path.GetFileName(show.Next())); // reprend au début
    }

    [Fact]
    public void WG04_une_image_seule()
    {
        using var dir = new TempDir();
        File.WriteAllBytes(dir.File("vacances.jpg"), [0]);
        var show = Slideshow.From(dir.File("vacances.jpg"));
        Assert.Single(show.Images);
        Assert.Equal(show.Current, show.Next());
    }

    [Theory]
    [InlineData("")]
    [InlineData("C:\\introuvable\\dossier")]
    public void WG04_rien_a_afficher(string path)
    {
        var show = Slideshow.From(path);
        Assert.Null(show.Current);
        Assert.Null(show.Next());
    }

    [Fact]
    public void WG11_les_notes_sont_enregistrees_une_seconde_apres_la_derniere_frappe()
    {
        var t0 = new DateTime(2026, 12, 9, 10, 0, 0);
        var save = new NotesAutoSave(TimeSpan.FromSeconds(1));
        Assert.Null(save.Due(t0));
        save.Changed("A", t0);
        save.Changed("Ab", t0.AddMilliseconds(600));
        Assert.Null(save.Due(t0.AddMilliseconds(1200)));    // frappe trop récente
        Assert.Equal("Ab", save.Due(t0.AddMilliseconds(1700)));
        Assert.Null(save.Due(t0.AddSeconds(5)));             // déjà enregistré
    }

    [Fact]
    public void WG11_rien_n_est_perdu_a_la_fermeture()
    {
        var save = new NotesAutoSave(TimeSpan.FromSeconds(1));
        Assert.Null(save.Flush());
        save.Changed("Dernière idée", DateTime.Now);
        Assert.Equal("Dernière idée", save.Flush());
        Assert.Null(save.Flush());
    }
}

public class MeteoTests
{
    private const string Reponse = """
    {
      "current": { "time": "2026-12-09T14:00", "temperature_2m": 18.4, "weather_code": 2 },
      "hourly": {
        "time": ["2026-12-09T13:00","2026-12-09T14:00","2026-12-09T15:00","2026-12-09T16:00","2026-12-09T17:00","2026-12-09T18:00","2026-12-09T19:00"],
        "temperature_2m": [17.9, 18.4, 19.2, 18.6, 17.4, 16.0, 15.1]
      },
      "daily": { "temperature_2m_max": [21.3], "temperature_2m_min": [12.6] }
    }
    """;

    [Fact]
    public void WG03_lecture_de_la_reponse_Open_Meteo()
    {
        var report = WeatherClient.Parse("Paris", Reponse);
        Assert.Equal(("Paris", 18, 21, 13), (report.City, report.Temperature, report.Max, report.Min));
        Assert.Equal("Éclaircies", report.Description);
        Assert.Equal("Max 21° Min 13°", report.MaxMin);
        Assert.Equal(["15h", "16h", "17h", "18h"], report.Hours.Select(h => h.Hour));
        Assert.Equal([19, 19, 17, 16], report.Hours.Select(h => h.Temperature));
    }

    [Theory]
    [InlineData(0, "Ensoleillé")]
    [InlineData(3, "Nuageux")]
    [InlineData(45, "Brouillard")]
    [InlineData(53, "Bruine")]
    [InlineData(63, "Pluie")]
    [InlineData(81, "Pluie")]
    [InlineData(73, "Neige")]
    [InlineData(95, "Orage")]
    public void WG03_codes_meteo_en_francais(int code, string expected)
    {
        Assert.Equal(expected, WeatherCodes.Description(code));
        Assert.False(string.IsNullOrEmpty(WeatherCodes.Glyph(code)));
    }

    [Fact]
    public void WG03_seuls_la_ville_ou_ses_coordonnees_partent_vers_Open_Meteo()
    {
        var geo = WeatherClient.GeocodingUri(" Saint-Étienne ");
        Assert.Equal("https", geo.Scheme);
        Assert.Equal(WeatherClient.GeocodingHost, geo.Host);
        Assert.Contains("name=Saint-%C3%89tienne", geo.Query);
        var forecast = WeatherClient.ForecastUri(48.8534, 2.3488);
        Assert.Equal(WeatherClient.ForecastHost, forecast.Host);
        Assert.Contains("latitude=48.8534&longitude=2.3488", forecast.Query); // point décimal quelle que soit la langue
        Assert.DoesNotContain("key", forecast.Query, StringComparison.OrdinalIgnoreCase); // sans clé
    }

    [Fact]
    public async Task WG03_geocodage_puis_prevision_avec_un_faux_serveur()
    {
        var handler = new FauxServeur(uri => uri.Host == WeatherClient.GeocodingHost
            ? """{ "results": [ { "name": "Lyon", "latitude": 45.75, "longitude": 4.85 } ] }"""
            : Reponse);
        var client = new WeatherClient(new HttpClient(handler));
        var place = await client.FindCityAsync("lyon");
        Assert.Equal(new GeoLocation("Lyon", 45.75, 4.85), place);
        var report = await client.ForecastAsync(place!.Name, place.Latitude, place.Longitude);
        Assert.Equal("Lyon", report.City);
        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, u => Assert.EndsWith("open-meteo.com", u.Host));
    }

    [Fact]
    public async Task WG03_ville_introuvable()
    {
        var client = new WeatherClient(new HttpClient(new FauxServeur(_ => """{ "generationtime_ms": 0.5 }""")));
        Assert.Null(await client.FindCityAsync("Xyzzyville"));
        Assert.Null(await client.FindCityAsync("  "));
    }

    private sealed class FauxServeur(Func<Uri, string> answer) : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer(request.RequestUri!)) });
        }
    }
}

public class IsolationDesWidgetsTests
{
    [Fact]
    public void NF10_un_widget_en_erreur_n_arrete_pas_les_autres()
    {
        var log = new MemoryLog();
        var guard = new WidgetGuard(log);
        var widgets = WidgetLayout.Default(Ecrans.Principal);
        var updated = new List<WidgetKind>();
        foreach (var w in widgets)
            guard.Run(w, () =>
            {
                if (w.Kind == WidgetKind.Weather) throw new HttpRequestException("réseau coupé");
                updated.Add(w.Kind);
            });
        Assert.Equal(6, updated.Count);
        var weather = widgets.Single(w => w.Kind == WidgetKind.Weather);
        Assert.True(guard.HasError(weather.Id));
        Assert.Equal("Widget momentanément indisponible", guard.Error(weather.Id));
        Assert.Contains(log.Entries, e => e.StartsWith("ERREUR Widget Weather") && e.Contains("réseau coupé"));
        Assert.All(widgets.Where(w => w != weather), w => Assert.False(guard.HasError(w.Id)));
    }

    [Fact]
    public async Task NF10_le_widget_se_retablit_au_rafraichissement_suivant()
    {
        var guard = new WidgetGuard(new MemoryLog());
        var widget = new WidgetInstance { Kind = WidgetKind.Weather };
        Assert.False(await guard.RunAsync(widget, () => throw new TimeoutException()));
        Assert.True(guard.HasError(widget.Id));
        Assert.True(await guard.RunAsync(widget, () => Task.CompletedTask));
        Assert.False(guard.HasError(widget.Id));
    }

    [Fact]
    public void Le_module_Widgets_est_enregistre_et_passe_par_le_garde()
    {
        var catalog = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "Modules", "ModuleCatalog.cs"));
        Assert.Contains("new Widgets.WidgetsModule(controller)", catalog);
        var module = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "Widgets", "WidgetsModule.cs"));
        Assert.Contains("_guard.Run(window.Widget, () => window.View.Tick(now))", module);
        Assert.Contains("_guard.Run(window.Widget, () => window.View.Measure(now))", module);
        Assert.Contains("_guard.RunAsync(window.Widget, window.View.LoadAsync)", module);
    }

    [Fact]
    public void WG01_les_widgets_restent_sous_les_fenetres()
    {
        var window = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "Widgets", "WidgetWindow.cs"));
        Assert.Contains("WM_WINDOWPOSCHANGING", window);
        Assert.Contains("pos.hwndInsertAfter = Native.HWND_BOTTOM", window);
        Assert.DoesNotContain("Topmost = true", window);
    }
}
