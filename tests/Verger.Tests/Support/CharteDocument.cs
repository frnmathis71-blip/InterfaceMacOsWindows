using System.Globalization;
using System.Text.RegularExpressions;

namespace Verger.Tests.Support;

/// <summary>Lecture des tableaux de jetons de docs/charte-graphique.md.</summary>
public sealed partial class CharteDocument
{
    public string Text { get; }

    private CharteDocument(string text) => Text = text;

    public static CharteDocument Load() =>
        new(File.ReadAllText(RepoPaths.Path("docs", "charte-graphique.md")));

    /// <summary>Texte d'une section, depuis son titre jusqu'au titre suivant de niveau égal ou supérieur.</summary>
    public string Section(string heading)
    {
        var lines = Text.Split('\n');
        var start = Array.FindIndex(lines, l => l.TrimStart('#', ' ').StartsWith(heading, StringComparison.Ordinal) && l.StartsWith('#'));
        if (start < 0) throw new InvalidOperationException($"Section « {heading} » introuvable.");
        var level = lines[start].TakeWhile(c => c == '#').Count();
        var end = start + 1;
        while (end < lines.Length && !(lines[end].StartsWith('#') && lines[end].TakeWhile(c => c == '#').Count() <= level))
            end++;
        return string.Join('\n', lines[start..end]);
    }

    /// <summary>Lignes « | `Jeton` | valeur | … » d'une section.</summary>
    public static Dictionary<string, string> TokenRows(string section) =>
        TokenRow().Matches(section).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.Trim());

    /// <summary>Premier nombre d'une cellule (« 200 ms » → 200, « 0.225 × taille » → 0.225).</summary>
    public static double Number(string cell) =>
        double.Parse(NumberPattern().Match(cell).Value, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^\|\s*`(\w+)`\s*\|\s*`?([^|`]+?)`?\s*\|", RegexOptions.Multiline)]
    private static partial Regex TokenRow();

    [GeneratedRegex(@"\d+(\.\d+)?")]
    private static partial Regex NumberPattern();
}
