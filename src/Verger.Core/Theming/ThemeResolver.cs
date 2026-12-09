using Verger.Core.Design;
using Verger.Core.Settings;

namespace Verger.Core.Theming;

/// <summary>Ce que Windows indique sur l'apparence (lu par l'appli, injecté ici).</summary>
public readonly record struct SystemAppearance(bool AppsUseLightTheme, bool HighContrast, bool ReduceMotion);

/// <summary>Thème effectif : préférence de l'utilisateur, ou celui de Windows en automatique (RG-03, NF-11).</summary>
public readonly record struct ResolvedTheme(ThemeKind Kind, bool HighContrast, bool ReduceMotion);

public static class ThemeResolver
{
    public static ResolvedTheme Resolve(ThemePreference preference, SystemAppearance system)
    {
        var kind = preference switch
        {
            ThemePreference.Light => ThemeKind.Light,
            ThemePreference.Dark => ThemeKind.Dark,
            _ => system.AppsUseLightTheme ? ThemeKind.Light : ThemeKind.Dark,
        };
        return new ResolvedTheme(kind, system.HighContrast, system.ReduceMotion);
    }

    /// <summary>Nom du dictionnaire XAML à charger pour un thème.</summary>
    public static string ColorDictionary(ThemeKind kind) => kind == ThemeKind.Dark ? "Themes/Colors.Dark.xaml" : "Themes/Colors.Light.xaml";
}
