using System.Globalization;
using System.Resources;

namespace Verger.Core.Localization;

/// <summary>Textes de l'interface, isolés dans Strings.resx (NF-12). Le français est la langue neutre.</summary>
public static class Strings
{
    private static readonly ResourceManager Manager = new("Verger.Core.Localization.Strings", typeof(Strings).Assembly);

    /// <summary>Langue de l'interface ; null = langue de Windows.</summary>
    public static CultureInfo? Culture { get; set; }

    public static string Get(string key) =>
        Manager.GetString(key, Culture) ?? throw new KeyNotFoundException($"Texte « {key} » absent de Strings.resx.");

    public static string Format(string key, params object[] args) =>
        string.Format(Culture ?? CultureInfo.CurrentUICulture, Get(key), args);

    /// <summary>Toutes les clés de la langue neutre.</summary>
    public static IReadOnlyCollection<string> Keys()
    {
        var set = Manager.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: true)!;
        return [.. set.Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key)];
    }
}
