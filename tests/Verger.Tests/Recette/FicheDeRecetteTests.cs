using System.Text.RegularExpressions;
using Verger.Tests.Support;

namespace Verger.Tests.Recette;

/// <summary>Livrable 4 : la fiche de recette couvre chaque exigence du cahier des charges et ne cite que des tests réels.</summary>
public partial class FicheDeRecetteTests
{
    private static readonly string Cahier = File.ReadAllText(RepoPaths.Path("docs", "cahier-des-charges.md"));
    private static readonly string Fiche = File.ReadAllText(RepoPaths.Path("docs", "recette.md"));

    [GeneratedRegex(@"^\| ((?:RG|BM|DK|MD|WG|NF)-\d\d) \|", RegexOptions.Multiline)]
    private static partial Regex RequirementRow();

    [GeneratedRegex(@"^\| ((?:RG|BM|DK|MD|WG|NF)-\d\d) \| (.*?) \| ([MS]) \| (.*?) \| (.*?) \| (.*?) \| (.*?) \|$", RegexOptions.Multiline)]
    private static partial Regex FicheRow();

    private static string TestSources() =>
        string.Concat(Directory.EnumerateFiles(RepoPaths.Path("tests", "Verger.Tests"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));

    [Fact]
    public void Chaque_exigence_du_cahier_a_sa_ligne_dans_la_fiche()
    {
        var expected = RequirementRow().Matches(Cahier).Select(m => m.Groups[1].Value).ToHashSet();
        var listed = FicheRow().Matches(Fiche).Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(61, expected.Count);
        Assert.Equal(expected.Order(), listed.Order());
        Assert.Equal(listed.Count, listed.Distinct().Count());
    }

    [Fact]
    public void Chaque_ligne_cite_des_classes_de_tests_qui_existent()
    {
        var sources = TestSources();
        foreach (Match row in FicheRow().Matches(Fiche))
        {
            var classes = Regex.Matches(row.Groups[4].Value, "`(\\w+)`").Select(m => m.Groups[1].Value).ToList();
            Assert.True(classes.Count > 0, $"{row.Groups[1].Value} : aucun test cité");
            foreach (var name in classes)
                Assert.True(Regex.IsMatch(sources, $@"\bclass {name}\b"), $"{row.Groups[1].Value} : classe de test « {name} » introuvable");
        }
    }

    [Fact]
    public void Chaque_ligne_decrit_un_controle_manuel_a_cocher()
    {
        foreach (Match row in FicheRow().Matches(Fiche))
        {
            Assert.False(string.IsNullOrWhiteSpace(row.Groups[6].Value), row.Groups[1].Value);
            Assert.Contains(row.Groups[7].Value.Trim(), new[] { "☐", "✅", "❌" });
        }
    }

    [Fact]
    public void Les_priorites_reprennent_celles_du_cahier()
    {
        var priorities = Regex.Matches(Cahier, @"^\| ((?:RG|BM|DK|MD|WG)-\d\d) \| .*? \| ([MS]) \|$", RegexOptions.Multiline)
            .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        foreach (Match row in FicheRow().Matches(Fiche))
            if (priorities.TryGetValue(row.Groups[1].Value, out var p)) Assert.Equal(p, row.Groups[3].Value);
    }

    [Fact]
    public void Les_mesures_NF01_a_NF03_et_les_jalons_figurent_dans_la_fiche()
    {
        foreach (var text in new[] { "< 150 Mo", "< 1 %", "< 5 %", "< 3 s", "60 sur un écran 60 Hz", "Version 1.0", "Sortie sûre" })
            Assert.Contains(text, Fiche);
    }

    [Fact]
    public void Les_tests_marques_d_une_exigence_renvoient_a_une_exigence_du_cahier()
    {
        var known = RequirementRow().Matches(Cahier).Select(m => m.Groups[1].Value.Replace("-", "")).ToHashSet();
        foreach (Match m in Regex.Matches(TestSources(), @"void ((?:RG|BM|DK|MD|WG|NF)\d\d)_"))
            Assert.Contains(m.Groups[1].Value, known);
    }
}
