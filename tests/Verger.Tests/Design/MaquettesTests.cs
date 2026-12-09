using Verger.Tests.Support;

namespace Verger.Tests.Design;

/// <summary>Jalon « Maquettes OK » : les six maquettes de la V1, en clair et en sombre, sont présentes et référencées.</summary>
public class MaquettesTests
{
    public static TheoryData<string> Maquettes => new()
    {
        "bureau-sombre.png", "bureau-clair.png", "menu-demarrer-sombre.png",
        "menu-demarrer-clair.png", "barre-de-menu-ouverte.png", "reglages.png",
    };

    [Theory]
    [MemberData(nameof(Maquettes))]
    public void Maquette_presente_et_referencee(string file)
    {
        var path = RepoPaths.Path("docs", "maquettes", file);
        Assert.True(File.Exists(path), path);
        var header = File.ReadAllBytes(path).Take(8).ToArray();
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, header);
        Assert.Contains($"`{file}`", File.ReadAllText(RepoPaths.Path("docs", "cahier-des-charges.md")));
    }

    [Fact]
    public void Le_cahier_des_charges_decrit_sept_etapes()
    {
        var text = File.ReadAllText(RepoPaths.Path("docs", "cahier-des-charges.md"));
        for (var n = 1; n <= 7; n++)
            Assert.Contains($"`etape-{n:00}-", text);
    }
}
