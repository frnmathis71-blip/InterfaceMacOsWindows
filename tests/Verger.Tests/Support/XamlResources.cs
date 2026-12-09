using System.Xml.Linq;

namespace Verger.Tests.Support;

/// <summary>Lecture des dictionnaires de ressources XAML de Verger.App sans WPF.</summary>
public static class XamlResources
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    public static XDocument Load(params string[] relative) =>
        XDocument.Load(RepoPaths.Path(["src", "Verger.App", .. relative]));

    /// <summary>Valeurs textuelles des éléments d'un type donné (Color, sys:Double…), par clé.</summary>
    public static Dictionary<string, string> Values(XDocument doc, string localName) =>
        doc.Root!.Elements()
            .Where(e => e.Name.LocalName == localName && e.Attribute(X + "Key") is not null)
            .ToDictionary(e => e.Attribute(X + "Key")!.Value, e => e.Value.Trim());
}
