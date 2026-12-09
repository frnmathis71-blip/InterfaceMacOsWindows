using System.Text.RegularExpressions;
using Verger.Core.Localization;
using Verger.Tests.Support;

namespace Verger.Tests.Socle;

/// <summary>NF-12 : interface en français, textes isolés dans Strings.resx.</summary>
public partial class LocalisationTests
{
    [Fact]
    public void Toutes_les_cles_utilisees_existent()
    {
        var keys = Strings.Keys().ToHashSet();
        var used = RepoPaths.SourceFiles("src", ".cs", ".xaml")
            .SelectMany(f => UsedKey().Matches(File.ReadAllText(f)).Select(m => (File: Path.GetFileName(f), Key: m.Groups["key"].Value)))
            .ToList();
        Assert.NotEmpty(used);
        var missing = used.Where(u => !keys.Contains(u.Key)).Select(u => $"{u.File} : {u.Key}").ToList();
        Assert.True(missing.Count == 0, "Clés absentes :\n" + string.Join('\n', missing));
    }

    [Fact]
    public void Aucun_texte_affiche_ecrit_en_dur_dans_le_xaml()
    {
        var offenders = RepoPaths.SourceFiles(Path.Combine("src", "Verger.App"), ".xaml")
            .SelectMany(f => LiteralText().Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)} : {m.Value}"))
            .ToList();
        Assert.True(offenders.Count == 0, "Textes en dur :\n" + string.Join('\n', offenders));
    }

    [Fact]
    public void Textes_en_francais()
    {
        Assert.Equal("Quitter Verger", Strings.Get("Tray.Quit"));
        Assert.Equal("Version 1.2.3", Strings.Format("About.Version", "1.2.3"));
        Assert.Throws<KeyNotFoundException>(() => Strings.Get("Inexistant"));
    }

    [GeneratedRegex("""(Strings\.(Get|Format)\(\s*"|loc:Tr\s+)(?<key>[A-Za-z]+\.[A-Za-z0-9.]+)""")]
    private static partial Regex UsedKey();

    [GeneratedRegex(@"\b(Text|Content|Header|Title|ToolTip|Label|PlaceholderText)=""(?!\{)[^""]*\p{L}[^""]*""")]
    private static partial Regex LiteralText();
}
