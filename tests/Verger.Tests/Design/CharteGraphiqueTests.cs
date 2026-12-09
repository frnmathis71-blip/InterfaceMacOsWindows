using System.Globalization;
using System.Text.RegularExpressions;
using Verger.Core.Design;
using Verger.Tests.Support;

namespace Verger.Tests.Design;

/// <summary>La charte (docs), les jetons C# et les dictionnaires XAML doivent rester identiques.</summary>
public class CharteGraphiqueTests
{
    private readonly CharteDocument _charte = CharteDocument.Load();

    private static void AssertSameColors(IReadOnlyDictionary<string, string> expected, IReadOnlyDictionary<string, string> actual)
    {
        Assert.Equal(expected.Keys.Order(), actual.Keys.Order());
        foreach (var (key, value) in expected)
            Assert.True(string.Equals(value, actual[key], StringComparison.OrdinalIgnoreCase), $"{key} : attendu {value}, trouvé {actual[key]}");
    }

    private static void AssertSameNumbers(IReadOnlyDictionary<string, double> expected, IReadOnlyDictionary<string, string> actual)
    {
        Assert.Equal(expected.Keys.Order(), actual.Keys.Order());
        foreach (var (key, value) in expected)
            Assert.True(Math.Abs(value - CharteDocument.Number(actual[key])) < 1e-9, $"{key} : attendu {value}, trouvé {actual[key]}");
    }

    [Fact]
    public void Couleurs_semantiques_conformes_a_la_charte() =>
        AssertSameColors(CharteDocument.TokenRows(_charte.Section("2.1")), DesignTokens.SemanticColors);

    [Fact]
    public void Couleurs_du_theme_sombre_conformes_a_la_charte() =>
        AssertSameColors(CharteDocument.TokenRows(_charte.Section("2.2")), DesignTokens.DarkColors);

    [Fact]
    public void Couleurs_du_theme_clair_conformes_a_la_charte() =>
        AssertSameColors(CharteDocument.TokenRows(_charte.Section("2.3")), DesignTokens.LightColors);

    [Fact]
    public void Les_deux_themes_definissent_les_memes_jetons() =>
        Assert.Equal(DesignTokens.DarkColors.Keys.Order(), DesignTokens.LightColors.Keys.Order());

    [Fact]
    public void Couleurs_de_tuiles_et_d_onglets_presentes_dans_la_charte()
    {
        var tuiles = _charte.Section("2.5");
        foreach (var color in DesignTokens.TileColors.Values)
            Assert.Contains($"`{color}`", tuiles);
        var composants = _charte.Section("7.");
        foreach (var (name, color) in DesignTokens.SettingsTabColors)
            Assert.Contains($"{name} `{color}`", composants.Replace("\n", " "));
    }

    [Fact]
    public void Typographie_conforme_a_la_charte()
    {
        AssertSameNumbers(DesignTokens.FontSizes, CharteDocument.TokenRows(_charte.Section("3.")));
        Assert.Contains($"`FontFamily` = `{DesignTokens.FontFamily}`", _charte.Section("3.").Replace("\n", " "));
        Assert.Contains($"`IconFontFamily` = `{DesignTokens.IconFontFamily}`", _charte.Section("3.").Replace("\n", " "));
    }

    [Fact]
    public void Espacements_conformes_a_la_charte()
    {
        var section = _charte.Section("4.");
        var scale = Regex.Matches(section, @"`(Space\d)` (\d+)").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        AssertSameNumbers(DesignTokens.Spacing, scale);
        AssertSameNumbers(DesignTokens.Dimensions, CharteDocument.TokenRows(section));
    }

    [Fact]
    public void Formes_conformes_a_la_charte() =>
        AssertSameNumbers(DesignTokens.Radii, CharteDocument.TokenRows(_charte.Section("5.")));

    [Fact]
    public void Animations_conformes_a_la_charte() =>
        AssertSameNumbers(DesignTokens.Animations, CharteDocument.TokenRows(_charte.Section("6.")));

    [Fact]
    public void Jetons_respectent_les_contraintes_du_cahier_des_charges()
    {
        Assert.InRange(DesignTokens.Dimension("MenuBarHeight"), 24, 28);           // BM-01
        Assert.InRange(DesignTokens.Radii["RadiusDock"], 12, 18);                    // Formes
        Assert.InRange(DesignTokens.Radii["RadiusWidget"], 12, 18);
        Assert.Equal(8, DesignTokens.Radii["RadiusMenu"]);
        Assert.Equal(1, DesignTokens.Radii["BorderThickness"]);
        Assert.Equal(13, DesignTokens.FontSizes["FontMenuBar"]);
        Assert.InRange(DesignTokens.Animations["DurationMenu"], 200, 300);           // ressorts courts
        Assert.InRange(DesignTokens.Animations["DurationLaunchpad"], 200, 300);
        Assert.StartsWith("Segoe UI Variable", DesignTokens.FontFamily);
        Assert.Contains("Inter", DesignTokens.FontFamily);
    }

    [Fact]
    public void Dimension_couvre_les_dimensions_et_l_echelle_d_espacement()
    {
        Assert.Equal(32, DesignTokens.Dimension("Space8"));
        Assert.Equal(28, DesignTokens.Dimension("MenuBarHeight"));
        Assert.Throws<KeyNotFoundException>(() => DesignTokens.Dimension("Inconnu"));
    }

    [Fact]
    public void Reduire_les_animations_annule_toutes_les_durees()
    {
        foreach (var key in DesignTokens.Animations.Keys.Where(k => k.StartsWith("Duration")))
        {
            Assert.Equal(TimeSpan.Zero, DesignTokens.AnimationDuration(key, reduceMotion: true));
            Assert.True(DesignTokens.AnimationDuration(key, reduceMotion: false) > TimeSpan.Zero);
        }
    }

    [Theory]
    [InlineData(48, 10.8)]
    [InlineData(80, 18)]
    public void Rayon_des_tuiles_proportionnel_a_la_taille(double size, double radius) =>
        Assert.Equal(radius, DesignTokens.IconCornerRadius(size));

    [Theory]
    [InlineData(ThemeKind.Light)]
    [InlineData(ThemeKind.Dark)]
    public void Contraste_du_texte_sur_les_fenetres_de_reglages(ThemeKind theme)
    {
        var colors = DesignTokens.ThemeColors(theme);
        foreach (var bg in new[] { "WindowContent", "CardBackground", "WindowSidebar" })
        {
            Assert.True(Contrast.Ratio(colors["TextPrimary"], colors[bg]) >= 7, $"TextPrimary sur {bg}");
            Assert.True(Contrast.Ratio(colors["TextSecondary"], colors[bg]) >= 4.5, $"TextSecondary sur {bg}");
        }
        Assert.True(Contrast.Ratio("#FFFFFF", DesignTokens.SemanticColors["Accent"]) >= 3, "Texte blanc sur Accent");
        Assert.True(Contrast.Ratio("#FFFFFF", DesignTokens.SemanticColors["AccentStrong"]) >= 4.5, "Texte blanc sur AccentStrong");
    }
}

/// <summary>Rapport de contraste WCAG 2.1 ; une couleur translucide est composée sur le fond.</summary>
internal static class Contrast
{
    public static double Ratio(string foreground, string background)
    {
        var bg = Parse(background);
        var fg = Blend(Parse(foreground), bg);
        var (l1, l2) = (Luminance(fg), Luminance(bg));
        return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
    }

    private static (double A, double R, double G, double B) Parse(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 6) hex = "FF" + hex;
        double C(int i) => int.Parse(hex.Substring(i, 2), NumberStyles.HexNumber) / 255.0;
        return (C(0), C(2), C(4), C(6));
    }

    private static (double A, double R, double G, double B) Blend((double A, double R, double G, double B) fg, (double A, double R, double G, double B) bg) =>
        (1, fg.R * fg.A + bg.R * (1 - fg.A), fg.G * fg.A + bg.G * (1 - fg.A), fg.B * fg.A + bg.B * (1 - fg.A));

    private static double Luminance((double A, double R, double G, double B) c)
    {
        static double Lin(double v) => v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }
}
