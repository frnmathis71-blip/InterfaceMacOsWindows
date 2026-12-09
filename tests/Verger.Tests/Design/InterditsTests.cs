using System.Xml.Linq;
using Verger.Tests.Support;

namespace Verger.Tests.Design;

/// <summary>Charte § 1 : pas de nom « macOS », pas de police San Francisco, pas de ressources Apple.</summary>
public class InterditsTests
{
    private static readonly string[] Forbidden = ["macOS", "San Francisco", "SF Pro", "SF Compact", "Apple Color", "AppleLogo"];

    [Fact]
    public void Aucun_terme_interdit_dans_le_code_source()
    {
        var offenders = RepoPaths.SourceFiles("src")
            .Where(f => !f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && !f.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
            .SelectMany(f => Forbidden.Where(term => File.ReadAllText(f).Contains(term, StringComparison.OrdinalIgnoreCase)).Select(t => $"{f} : {t}"))
            .ToList();
        Assert.True(offenders.Count == 0, string.Join('\n', offenders));
    }

    [Fact]
    public void Le_nom_de_l_application_est_Verger()
    {
        var csproj = XDocument.Load(RepoPaths.Path("src", "Verger.App", "Verger.App.csproj"));
        Assert.Equal("Verger", csproj.Descendants("AssemblyName").Single().Value);
        var props = XDocument.Load(RepoPaths.Path("Directory.Build.props"));
        Assert.Equal("Verger", props.Descendants("Product").Single().Value);
    }

    [Fact]
    public void L_application_ne_demande_pas_de_droits_administrateur()
    {
        var manifest = File.ReadAllText(RepoPaths.Path("src", "Verger.App", "app.manifest"));
        Assert.Contains("level=\"asInvoker\"", manifest);   // NF-05
        Assert.Contains("PerMonitorV2", manifest);          // NF-07 : 100 % à 200 %
    }
}
