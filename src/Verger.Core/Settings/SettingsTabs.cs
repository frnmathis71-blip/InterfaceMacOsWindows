using Verger.Core.Design;
using Verger.Core.Localization;

namespace Verger.Core.Settings;

/// <summary>Un onglet de la fenêtre de réglages (RG-01).</summary>
public sealed record SettingsTab(string Id, string Title, string Color);

public static class SettingsTabs
{
    /// <summary>Identifiant d'onglet → nom de la pastille dans la charte (§ 7), dans l'ordre de la maquette.</summary>
    private static readonly (string Id, string CharteName)[] Order =
    [
        ("General", "Général"), ("Appearance", "Apparence"), ("MenuBar", "Barre de menu"), ("Dock", "Dock"),
        ("StartMenu", "Menu Démarrer"), ("Widgets", "Widgets"), ("Shortcuts", "Raccourcis clavier"), ("About", "À propos de Verger"),
    ];

    public static IReadOnlyList<string> Ids { get; } = [.. Order.Select(o => o.Id)];

    /// <summary>Onglets dans l'ordre de la maquette, avec leur pastille de couleur (charte § 7).</summary>
    public static IReadOnlyList<SettingsTab> All()
    {
        return [.. Order.Select(o => new SettingsTab(o.Id, Strings.Get("Tab." + o.Id), DesignTokens.SettingsTabColors[o.CharteName]))];
    }
}
