using System.Globalization;
using System.Text.RegularExpressions;
using Verger.Core.Design;
using Verger.Tests.Support;

namespace Verger.Tests.Design;

/// <summary>Les dictionnaires XAML de l'appli reprennent exactement les jetons, et seuls eux portent des valeurs brutes.</summary>
public partial class ThemeXamlTests
{
    [Theory]
    [InlineData("Colors.Dark.xaml", ThemeKind.Dark)]
    [InlineData("Colors.Light.xaml", ThemeKind.Light)]
    public void Dictionnaire_de_couleurs_identique_aux_jetons(string file, ThemeKind theme)
    {
        var colors = XamlResources.Values(XamlResources.Load("Themes", file), "Color");
        Assert.Equal(DesignTokens.ThemeColors(theme).OrderBy(p => p.Key), colors.OrderBy(p => p.Key));
        var brushes = XamlResources.Load("Themes", file).Root!.Elements().Count(e => e.Name.LocalName == "SolidColorBrush");
        Assert.Equal(colors.Count, brushes);
    }

    [Fact]
    public void Dictionnaire_de_jetons_identique_aux_jetons()
    {
        var doc = XamlResources.Load("Themes", "Tokens.xaml");
        var doubles = XamlResources.Values(doc, "Double");
        foreach (var (key, value) in DesignTokens.FontSizes.Concat(DesignTokens.Spacing).Concat(DesignTokens.Dimensions))
            Assert.Equal(value, double.Parse(doubles[key], CultureInfo.InvariantCulture));
        Assert.Equal(DesignTokens.Radii["RadiusIcon"], double.Parse(doubles["RadiusIconRatio"], CultureInfo.InvariantCulture));

        var radii = XamlResources.Values(doc, "CornerRadius");
        foreach (var key in new[] { "RadiusMenu", "RadiusTile", "RadiusWidget", "RadiusDock" })
            Assert.Equal(DesignTokens.Radii[key], double.Parse(radii[key], CultureInfo.InvariantCulture));
        Assert.Equal("1", XamlResources.Values(doc, "Thickness")["BorderThickness"]);

        var durations = XamlResources.Values(doc, "Duration");
        foreach (var (key, ms) in DesignTokens.Animations.Where(p => durations.ContainsKey(p.Key)))
            Assert.Equal(TimeSpan.FromMilliseconds(ms), TimeSpan.Parse(durations[key], CultureInfo.InvariantCulture));
        Assert.Equal(DesignTokens.Animations.Keys.Where(k => k.Contains("Duration")).Order(), durations.Keys.Order());

        var colors = XamlResources.Values(doc, "Color");
        foreach (var (key, value) in DesignTokens.SemanticColors)
            Assert.Equal(value, colors[key]);
        foreach (var (key, value) in DesignTokens.TileColors)
            Assert.Equal(value, colors["Tile" + key]);

        var fonts = XamlResources.Values(doc, "FontFamily");
        Assert.Equal(DesignTokens.FontFamily, fonts["FontFamily"]);
        Assert.Equal(DesignTokens.FontFamilyDisplay, fonts["FontFamilyDisplay"]);
        Assert.Equal(DesignTokens.IconFontFamily, fonts["IconFontFamily"]);
    }

    [Fact]
    public void Aucune_valeur_visuelle_codee_en_dur_hors_des_dictionnaires_de_theme()
    {
        var themes = RepoPaths.Path("src", "Verger.App", "Themes");
        var offenders = RepoPaths.SourceFiles(Path.Combine("src", "Verger.App"), ".xaml", ".cs")
            .Where(f => !f.StartsWith(themes, StringComparison.Ordinal))
            .SelectMany(f => File.ReadAllLines(f).Select((line, i) => (f, i, line)))
            .Where(x => HexColor().IsMatch(x.line) || FontFamilyLiteral().IsMatch(x.line))
            .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1} {x.line.Trim()}")
            .ToList();
        Assert.True(offenders.Count == 0, "Valeurs hors charte :\n" + string.Join('\n', offenders));
    }

    [GeneratedRegex("#[0-9A-Fa-f]{6}([0-9A-Fa-f]{2})?\\b")]
    private static partial Regex HexColor();

    [GeneratedRegex("FontFamily=\"(?!\\{)")]
    private static partial Regex FontFamilyLiteral();
}
