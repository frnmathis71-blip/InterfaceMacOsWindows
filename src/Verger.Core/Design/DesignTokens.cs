namespace Verger.Core.Design;

/// <summary>Thème visuel effectivement appliqué.</summary>
public enum ThemeKind
{
    Light,
    Dark,
}

/// <summary>
/// Jetons de la charte graphique (docs/charte-graphique.md). Seule source de valeurs visuelles
/// côté code ; des tests vérifient qu'ils correspondent au document et aux dictionnaires XAML.
/// </summary>
public static class DesignTokens
{
    public const string FontFamily = "Segoe UI Variable Text, Inter, Segoe UI";
    public const string FontFamilyDisplay = "Segoe UI Variable Display, Inter, Segoe UI";
    public const string IconFontFamily = "Segoe Fluent Icons, Segoe MDL2 Assets";

    /// <summary>Accent et couleurs sémantiques, identiques dans les deux thèmes (§ 2.1).</summary>
    public static IReadOnlyDictionary<string, string> SemanticColors { get; } = new Dictionary<string, string>
    {
        ["Accent"] = "#3B82F6",
        ["AccentStrong"] = "#2563EB",
        ["TextOnAccent"] = "#FFFFFF",
        ["Danger"] = "#E5483D",
        ["Warning"] = "#E7A217",
        ["Success"] = "#22C55E",
        ["Memory"] = "#A855F7",
        ["ToggleOff"] = "#D0D0D5",
        ["WindowClose"] = "#FF5F57",
        ["WindowMinimize"] = "#FEBC2E",
        ["WindowZoom"] = "#28C840",
    };

    /// <summary>Couleurs du thème sombre (§ 2.2).</summary>
    public static IReadOnlyDictionary<string, string> DarkColors { get; } = new Dictionary<string, string>
    {
        ["BarBackground"] = "#CC191B29",
        ["SurfaceBackground"] = "#B31C1D2B",
        ["DockBackground"] = "#B31B1924",
        ["MenuBackground"] = "#F2262631",
        ["TileBackground"] = "#3D3D47",
        ["TrackBackground"] = "#464352",
        ["PlaceholderBackground"] = "#45424E",
        ["TextPrimary"] = "#FFFFFF",
        ["TextSecondary"] = "#B3FFFFFF",
        ["Border"] = "#26FFFFFF",
        ["Separator"] = "#33FFFFFF",
        ["WindowSidebar"] = "#232330",
        ["WindowContent"] = "#1C1C26",
        ["CardBackground"] = "#2A2A36",
        ["LaunchpadOverlay"] = "#99000000",
        ["SliderFill"] = "#F5F5F7",
    };

    /// <summary>Couleurs du thème clair (§ 2.3).</summary>
    public static IReadOnlyDictionary<string, string> LightColors { get; } = new Dictionary<string, string>
    {
        ["BarBackground"] = "#CCDEEBF8",
        ["SurfaceBackground"] = "#B3E2EDF8",
        ["DockBackground"] = "#B3D2CED9",
        ["MenuBackground"] = "#F2F5F5F7",
        ["TileBackground"] = "#FFFFFF",
        ["TrackBackground"] = "#CED4DB",
        ["PlaceholderBackground"] = "#C2BFC8",
        ["TextPrimary"] = "#1D1D1F",
        ["TextSecondary"] = "#6C6C70",
        ["Border"] = "#1F000000",
        ["Separator"] = "#1F000000",
        ["WindowSidebar"] = "#F2F2F4",
        ["WindowContent"] = "#FFFFFF",
        ["CardBackground"] = "#F5F5F7",
        ["LaunchpadOverlay"] = "#66FFFFFF",
        ["SliderFill"] = "#3B82F6",
    };

    /// <summary>Tuiles d'icônes génériques (§ 2.5).</summary>
    public static IReadOnlyDictionary<string, string> TileColors { get; } = new Dictionary<string, string>
    {
        ["Files"] = "#3B82F6",
        ["Browser"] = "#F97316",
        ["Music"] = "#EC4899",
        ["Messages"] = "#22C55E",
        ["Mail"] = "#2563EB",
        ["Calendar"] = "#E5483D",
        ["Photos"] = "#A855F7",
        ["Terminal"] = "#1F2937",
        ["Settings"] = "#6B7280",
        ["Launchpad"] = "#6366F1",
        ["TrashDark"] = "#4E4D57",
        ["TrashLight"] = "#A1A1AA",
    };

    /// <summary>Pastilles des onglets de réglages (§ 7).</summary>
    public static IReadOnlyDictionary<string, string> SettingsTabColors { get; } = new Dictionary<string, string>
    {
        ["Général"] = "#6B7280",
        ["Apparence"] = "#111827",
        ["Barre de menu"] = "#0EA5E9",
        ["Dock"] = "#3B82F6",
        ["Menu Démarrer"] = "#6366F1",
        ["Widgets"] = "#F97316",
        ["Raccourcis clavier"] = "#10B981",
        ["À propos de Verger"] = "#A855F7",
    };

    /// <summary>Tailles de police (§ 3).</summary>
    public static IReadOnlyDictionary<string, double> FontSizes { get; } = new Dictionary<string, double>
    {
        ["FontMenuBar"] = 13,
        ["FontCaption"] = 11,
        ["FontBody"] = 13,
        ["FontLabel"] = 12,
        ["FontTitle"] = 15,
        ["FontSearch"] = 15,
        ["FontSettingsBody"] = 14,
        ["FontSettingsSection"] = 17,
        ["FontSettingsTitle"] = 26,
        ["FontTemperature"] = 40,
        ["FontClock"] = 64,
        ["FontIcon"] = 16,
    };

    /// <summary>Échelle d'espacement (§ 4).</summary>
    public static IReadOnlyDictionary<string, double> Spacing { get; } = new Dictionary<string, double>
    {
        ["Space1"] = 4,
        ["Space2"] = 8,
        ["Space3"] = 12,
        ["Space4"] = 16,
        ["Space5"] = 20,
        ["Space6"] = 24,
        ["Space8"] = 32,
    };

    /// <summary>Dimensions (§ 4).</summary>
    public static IReadOnlyDictionary<string, double> Dimensions { get; } = new Dictionary<string, double>
    {
        ["MenuBarHeight"] = 28,
        ["MenuBarPaddingX"] = 12,
        ["MenuBarItemSpacing"] = 16,
        ["MenuItemHeight"] = 24,
        ["MenuPadding"] = 6,
        ["DockIconSize"] = 48,
        ["DockIconSizeMin"] = 32,
        ["DockIconSizeMax"] = 96,
        ["DockMagnificationMax"] = 2.0,
        ["DockMagnificationDefault"] = 1.5,
        ["DockMagnificationRange"] = 3,
        ["DockPadding"] = 8,
        ["DockItemSpacing"] = 8,
        ["DockBottomMargin"] = 8,
        ["DockIndicatorSize"] = 4,
        ["DockAutoHideRevealZone"] = 2,
        ["WidgetMargin"] = 32,
        ["WidgetGap"] = 16,
        ["WidgetPadding"] = 20,
        ["WidgetWidthSmall"] = 300,
        ["WidgetWidthLarge"] = 420,
        ["LaunchpadIconSize"] = 80,
        ["LaunchpadColumns"] = 7,
        ["LaunchpadRows"] = 5,
        ["LaunchpadSearchWidth"] = 420,
        ["LaunchpadSearchHeight"] = 40,
        ["SettingsWidth"] = 1000,
        ["SettingsHeight"] = 650,
        ["SettingsSidebarWidth"] = 220,
        ["SettingsRowHeight"] = 48,
        ["ControlCenterWidth"] = 320,
        ["ControlHeight"] = 32,
        ["ButtonHeight"] = 40,
        ["ToggleWidth"] = 40,
        ["ToggleHeight"] = 24,
        ["TabBadgeSize"] = 24,
    };

    /// <summary>Rayons et bordure (§ 5). RadiusIcon est un ratio de la taille d'icône.</summary>
    public static IReadOnlyDictionary<string, double> Radii { get; } = new Dictionary<string, double>
    {
        ["RadiusMenu"] = 8,
        ["RadiusTile"] = 12,
        ["RadiusWidget"] = 16,
        ["RadiusDock"] = 18,
        ["RadiusIcon"] = 0.225,
        ["BorderThickness"] = 1,
    };

    /// <summary>Animations (§ 6). Durées en millisecondes, hauteurs en px, amortissement sans unité.</summary>
    public static IReadOnlyDictionary<string, double> Animations { get; } = new Dictionary<string, double>
    {
        ["DurationMenu"] = 200,
        ["DurationLaunchpad"] = 250,
        ["DurationDockHide"] = 300,
        ["DurationMagnify"] = 120,
        ["DockBounceHeight"] = 24,
        ["DockBounceDuration"] = 600,
        ["SpringDamping"] = 0.7,
    };

    public static IReadOnlyDictionary<string, string> ThemeColors(ThemeKind theme) =>
        theme == ThemeKind.Dark ? DarkColors : LightColors;

    /// <summary>Dimension ou pas d'espacement (§ 4).</summary>
    public static double Dimension(string key) =>
        Dimensions.TryGetValue(key, out var value) ? value
        : Spacing.TryGetValue(key, out var space) ? space
        : throw new KeyNotFoundException($"Jeton « {key} » absent de la charte (§ 4).");

    /// <summary>Durée d'animation effective : 0 quand « Réduire les animations » est actif (NF-11).</summary>
    public static TimeSpan AnimationDuration(string key, bool reduceMotion) =>
        reduceMotion ? TimeSpan.Zero : TimeSpan.FromMilliseconds(Animations[key]);

    /// <summary>Rayon d'une tuile d'icône pour une taille donnée (§ 5).</summary>
    public static double IconCornerRadius(double iconSize) => Math.Round(iconSize * Radii["RadiusIcon"], 2);
}
