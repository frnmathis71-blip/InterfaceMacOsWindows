# Charte graphique — Verger

Document normatif. Toutes les valeurs ci-dessous sont relevées sur les maquettes du
9 décembre 2026 (`docs/maquettes/`) et sur la section « Design et charte visuelle » du
[cahier des charges](cahier-des-charges.md). Le code ne doit utiliser **que** ces jetons :
ils sont reproduits dans `src/Verger.Core/Design/DesignTokens.cs` et dans les dictionnaires
de ressources `src/Verger.App/Themes/*.xaml`, et des tests vérifient que les trois sources
restent identiques.

Unités : pixels logiques WPF (1 px = 1/96 pouce, mis à l'échelle par Windows de 100 % à 200 %).
Couleurs : `#RRGGBB`, ou `#AARRGGBB` quand une opacité est indiquée.

## 1. Principes

- **Matière** : fonds translucides floutés (Acrylic/Mica de Windows 11 via
  `DwmSetWindowAttribute`), bordure fine de **1 px** semi-transparente sur toute surface flottante.
- **Inspiration, pas copie** : formes, transparences et animations proches de macOS, mais
  icônes, polices et fonds libres de droits.
- **Interdits** : logo Apple (pomme), polices San Francisco, icônes et fonds d'écran Apple,
  le mot « macOS » dans le nom de l'application ou dans un texte affiché.
- **Logo Verger** : un fruit stylisé (cercle + tige + feuille) dessiné en vecteur, monochrome,
  couleur du texte principal. Ce n'est jamais une pomme croquée.

## 2. Couleurs

### 2.1 Accent et couleurs sémantiques (identiques en clair et en sombre)

| Jeton | Valeur | Usage |
|---|---|---|
| `Accent` | `#3B82F6` | Couleur d'accent par défaut, remplacée par l'accent Windows quand il est disponible ; sélection de menu, onglet actif, curseurs, icônes actives du Centre de contrôle, jauge processeur |
| `AccentStrong` | `#2563EB` | Bouton principal (« Afficher la barre Windows ») |
| `TextOnAccent` | `#FFFFFF` | Texte et pictogrammes posés sur `Accent`, `AccentStrong` ou une tuile de couleur |
| `Danger` | `#E5483D` | Jour courant du calendrier, titre du mois, suppression |
| `Warning` | `#E7A217` | Titre du widget Notes |
| `Success` | `#22C55E` | Interrupteur activé, jauge batterie |
| `Memory` | `#A855F7` | Jauge mémoire |
| `ToggleOff` | `#D0D0D5` | Interrupteur désactivé |
| `WindowClose` | `#FF5F57` | Bouton fermer (fenêtre de réglages uniquement) |
| `WindowMinimize` | `#FEBC2E` | Bouton réduire (fenêtre de réglages uniquement) |
| `WindowZoom` | `#28C840` | Bouton agrandir (fenêtre de réglages uniquement) |

### 2.2 Thème sombre

| Jeton | Valeur | Usage |
|---|---|---|
| `BarBackground` | `#CC191B29` | Barre de menu (80 %) |
| `SurfaceBackground` | `#B31C1D2B` | Widgets (70 %) |
| `DockBackground` | `#B31B1924` | Dock (70 %) |
| `MenuBackground` | `#F2262631` | Menus déroulants, info-bulles, Centre de contrôle (95 %) |
| `TileBackground` | `#3D3D47` | Tuiles du Centre de contrôle |
| `TrackBackground` | `#464352` | Fond des jauges et des curseurs |
| `PlaceholderBackground` | `#45424E` | Cadre photo vide |
| `TextPrimary` | `#FFFFFF` | Texte principal |
| `TextSecondary` | `#B3FFFFFF` | Texte secondaire (70 %) |
| `Border` | `#26FFFFFF` | Bordure 1 px (15 %) |
| `Separator` | `#33FFFFFF` | Séparateurs (20 %) |
| `WindowSidebar` | `#232330` | Barre latérale des réglages |
| `WindowContent` | `#1C1C26` | Contenu des réglages |
| `CardBackground` | `#2A2A36` | Cartes des réglages |
| `LaunchpadOverlay` | `#99000000` | Voile sous le flou du menu Démarrer (60 %) |
| `SliderFill` | `#F5F5F7` | Remplissage des curseurs du Centre de contrôle |

### 2.3 Thème clair

| Jeton | Valeur | Usage |
|---|---|---|
| `BarBackground` | `#CCDEEBF8` | Barre de menu (80 %) |
| `SurfaceBackground` | `#B3E2EDF8` | Widgets (70 %) |
| `DockBackground` | `#B3D2CED9` | Dock (70 %) |
| `MenuBackground` | `#F2F5F5F7` | Menus déroulants, info-bulles, Centre de contrôle (95 %) |
| `TileBackground` | `#FFFFFF` | Tuiles du Centre de contrôle |
| `TrackBackground` | `#CED4DB` | Fond des jauges et des curseurs |
| `PlaceholderBackground` | `#C2BFC8` | Cadre photo vide |
| `TextPrimary` | `#1D1D1F` | Texte principal |
| `TextSecondary` | `#6C6C70` | Texte secondaire |
| `Border` | `#1F000000` | Bordure 1 px (12 %) |
| `Separator` | `#1F000000` | Séparateurs (12 %) |
| `WindowSidebar` | `#F2F2F4` | Barre latérale des réglages |
| `WindowContent` | `#FFFFFF` | Contenu des réglages |
| `CardBackground` | `#F5F5F7` | Cartes des réglages |
| `LaunchpadOverlay` | `#66FFFFFF` | Voile sous le flou du menu Démarrer (40 %) |
| `SliderFill` | `#3B82F6` | Remplissage des curseurs du Centre de contrôle |

### 2.4 Contraste élevé (NF-11)

Quand Windows est en contraste élevé, Verger abandonne la translucidité et les jetons ci-dessus
et n'utilise que les couleurs système (`SystemColors.WindowBrush`, `WindowTextBrush`,
`HighlightBrush`, `HighlightTextBrush`).

### 2.5 Tuiles d'icônes génériques

Les vraies icônes des applis (256 px) sont toujours prioritaires. Quand une appli n'en fournit
pas, ou pour les éléments propres à Verger, on dessine une tuile de couleur avec un pictogramme
Fluent UI Icons blanc :

| Tuile | Couleur | Tuile | Couleur |
|---|---|---|---|
| Fichiers / Explorateur | `#3B82F6` | Photos | `#A855F7` |
| Navigateur | `#F97316` | Terminal | `#1F2937` |
| Musique | `#EC4899` | Réglages | `#6B7280` |
| Messages | `#22C55E` | Menu Démarrer (Dock) | `#6366F1` |
| Mail | `#2563EB` | Corbeille (sombre / clair) | `#4E4D57` / `#A1A1AA` |
| Calendrier | `#E5483D` | Dossier (menu Démarrer) | `TileBackground` |

## 3. Typographie

Famille : **Segoe UI Variable** (fournie avec Windows), repli **Inter**, puis Segoe UI.
Jeton `FontFamily` = `Segoe UI Variable Text, Inter, Segoe UI`. Grands chiffres : `Segoe UI
Variable Display, Inter, Segoe UI`. Pictogrammes système : police **Segoe Fluent Icons** (jeu Fluent
UI de Windows 11), repli Segoe MDL2 Assets ; jeton `IconFontFamily` = `Segoe Fluent Icons, Segoe MDL2 Assets`,
taille `FontIcon` (16 px, 13 px dans la barre de menu).

| Jeton | Taille | Graisse | Usage |
|---|---|---|---|
| `FontMenuBar` | 13 | Regular (nom de l'appli : SemiBold) | Barre de menu, menus déroulants |
| `FontCaption` | 11 | Regular | Jours du calendrier, prévisions, étiquettes de jauge |
| `FontBody` | 13 | Regular | Corps des widgets, Centre de contrôle, info-bulles du Dock |
| `FontLabel` | 12 | Medium | Noms d'applis sous les icônes du menu Démarrer |
| `FontTitle` | 15 | SemiBold | Titres de widgets, titres de tuiles |
| `FontSearch` | 15 | Regular | Champ de recherche du menu Démarrer |
| `FontSettingsBody` | 14 | Regular | Lignes de réglages |
| `FontSettingsSection` | 17 | SemiBold | Sous-titres des réglages |
| `FontSettingsTitle` | 26 | Bold | Titre de l'onglet de réglages |
| `FontTemperature` | 40 | Regular | Température du widget Météo |
| `FontClock` | 64 | SemiBold | Heure du widget Horloge |
| `FontIcon` | 16 | Regular | Pictogrammes Segoe Fluent Icons |

## 4. Espacements et dimensions

Échelle d'espacement (multiples de 4) : `Space1` 4, `Space2` 8, `Space3` 12, `Space4` 16,
`Space5` 20, `Space6` 24, `Space8` 32.

| Jeton | Valeur | Remarque |
|---|---|---|
| `MenuBarHeight` | 28 | BM-01 (24 à 28 px) |
| `MenuBarPaddingX` | 12 | Marge horizontale de la barre |
| `MenuBarItemSpacing` | 16 | Écart entre menus et entre indicateurs |
| `MenuItemHeight` | 24 | Entrée de menu déroulant |
| `MenuPadding` | 6 | Marge intérieure des menus |
| `DockIconSize` | 48 | Taille par défaut (réglable de `DockIconSizeMin` à `DockIconSizeMax`) |
| `DockIconSizeMin` | 32 | |
| `DockIconSizeMax` | 96 | |
| `DockMagnificationMax` | 2.0 | Facteur de grossissement maximal (curseur « Maximal ») |
| `DockMagnificationDefault` | 1.5 | Facteur par défaut |
| `DockMagnificationRange` | 3 | Nombre d'icônes de part et d'autre affectées par la loupe |
| `DockPadding` | 8 | Marge intérieure du Dock |
| `DockItemSpacing` | 8 | Écart entre icônes |
| `DockBottomMargin` | 8 | Écart entre le Dock et le bord bas |
| `DockIndicatorSize` | 4 | Point des applis ouvertes |
| `DockAutoHideRevealZone` | 2 | Bande du bord bas qui fait réapparaître le Dock |
| `WidgetMargin` | 32 | Écart des widgets au bord de l'écran |
| `WidgetGap` | 16 | Écart entre widgets |
| `WidgetPadding` | 20 | Marge intérieure des widgets |
| `WidgetWidthSmall` | 300 | Petite taille (WG-06) |
| `WidgetWidthLarge` | 420 | Grande taille (WG-06) |
| `LaunchpadIconSize` | 80 | Icônes du menu Démarrer |
| `LaunchpadColumns` | 7 | Colonnes de la grille |
| `LaunchpadRows` | 5 | Lignes par page (hors épinglées) |
| `LaunchpadSearchWidth` | 420 | Champ de recherche |
| `LaunchpadSearchHeight` | 40 | |
| `SettingsWidth` | 1000 | Fenêtre de réglages |
| `SettingsHeight` | 650 | |
| `SettingsSidebarWidth` | 220 | |
| `SettingsRowHeight` | 48 | Ligne de réglage |
| `ControlCenterWidth` | 320 | Centre de contrôle |
| `ControlHeight` | 32 | Contrôle segmenté, champ de saisie, bouton secondaire |
| `ButtonHeight` | 40 | Bouton principal |
| `ToggleWidth` | 40 | Interrupteur |
| `ToggleHeight` | 24 | Interrupteur (pastille de 20) |
| `TabBadgeSize` | 24 | Pastille d'onglet des réglages (rayon 6) |

## 5. Formes

| Jeton | Rayon | Usage |
|---|---|---|
| `RadiusMenu` | 8 | Menus déroulants, info-bulles, boutons, champs (cahier : 8 px pour les menus) |
| `RadiusTile` | 12 | Tuiles du Centre de contrôle, cartes de réglages, cadre photo |
| `RadiusWidget` | 16 | Widgets (cahier : 12 à 18 px) |
| `RadiusDock` | 18 | Dock (cahier : 12 à 18 px) |
| `RadiusIcon` | 0.225 × taille | Tuiles d'icônes (« squircle » approché) |
| `BorderThickness` | 1 | Bordure de toute surface flottante |

## 6. Animations

Toutes les animations sont coupées (durée 0) quand le réglage Windows « Réduire les
animations » est actif (NF-11), et visent 60 images/s (NF-02).

| Jeton | Valeur | Usage |
|---|---|---|
| `DurationMenu` | 200 ms | Apparition des menus et du Centre de contrôle (ressort court) |
| `DurationLaunchpad` | 250 ms | Ouverture et fermeture du menu Démarrer |
| `DurationDockHide` | 300 ms | Masquage automatique du Dock |
| `DurationMagnify` | 120 ms | Lissage de la loupe du Dock |
| `DockBounceHeight` | 24 px | Hauteur du rebond au lancement |
| `DockBounceDuration` | 600 ms | Durée d'un rebond (deux rebonds maximum) |
| `SpringDamping` | 0.7 | Amortissement des ressorts |

Courbe de la loupe (DK-03) : pour une icône à la distance `d` (en largeurs d'icône) du
pointeur, le facteur vaut `1 + (M − 1) × cos²(π·d / (2·R))` si `d < R`, sinon 1, avec `M` le
grossissement réglé et `R` = `DockMagnificationRange`.

## 7. Composants

- **Barre de menu** (BM) : hauteur 28, fond `BarBackground` flouté, bordure basse 1 px `Border`.
  À gauche : logo Verger, nom de l'appli active en SemiBold, puis Fichier, Édition, Affichage.
  À droite : Wi-Fi, volume, batterie (`86 %` + pictogramme), bouton Centre de contrôle,
  date et heure (`mer. 9 déc. 21:40` par défaut).
- **Menu déroulant** : fond `MenuBackground`, rayon 8, bordure 1 px, ombre douce, entrées de 24 px,
  raccourci aligné à droite en `TextSecondary`, entrée survolée sur fond `Accent` texte blanc,
  séparateurs `Separator` de 1 px.
- **Centre de contrôle** (BM-07) : largeur 320, fond `MenuBackground`, rayon 16, tuiles
  `TileBackground` rayon 12 ; tuiles doubles Wi-Fi/Bluetooth et Ne pas déranger/Mode sombre
  avec rond d'icône 28 px (`Accent` si actif), curseurs Luminosité et Volume pleine largeur
  (remplissage blanc en sombre, `Accent` en clair), tuile musique en bas.
- **Dock** (DK) : fond `DockBackground` flouté, rayon 18, bordure 1 px, icônes 48 px espacées
  de 8, point de 4 px sous les applis ouvertes, séparateur vertical 1 px avant l'icône Menu
  Démarrer et la Corbeille, info-bulle au-dessus de l'icône survolée (fond `MenuBackground`, rayon 8,
  `FontBody`). Pastille de notification (DK-10) : fond `Danger`, hauteur 18, rayon 9, texte `FontCaption`
  SemiBold `TextOnAccent`, au coin haut droit de l'icône ; « 99+ » au-delà de 99. Rebond au lancement :
  deux rebonds de `DockBounceHeight` en `DockBounceDuration`.
- **Widget** : fond `SurfaceBackground` flouté, rayon 16, bordure 1 px, marge intérieure 20,
  titre `FontTitle`. Jauges : hauteur 6, rayon 3, fond `TrackBackground`.
- **Menu Démarrer** (MD) : plein écran, flou + `LaunchpadOverlay`, champ de recherche centré
  (420 × 40, rayon 8, pictogramme loupe), section « Épinglées » puis séparateur puis
  « Toutes les applications », grille de 7 colonnes, points de pagination, barre d'accès rapide
  en bas (rayon 16) : Paramètres, Explorateur, Veille, Redémarrer, Arrêter.
- **Réglages** (RG-01) : barre latérale 220 (`WindowSidebar`) avec pastilles d'onglet 24 px
  rayon 6, onglet actif sur fond `Accent` texte blanc SemiBold ; contenu `WindowContent`,
  titre `FontSettingsTitle`, lignes de 48 px groupées dans des cartes `CardBackground` rayon 12,
  interrupteurs (`Success` / `ToggleOff`), curseurs `Accent`, contrôle segmenté, bouton
  principal `AccentStrong` rayon 8 texte blanc SemiBold. Onglets : Général, Apparence, Barre de
  menu, Dock, Menu Démarrer, Widgets, Raccourcis clavier, À propos de Verger.

Couleurs des pastilles d'onglet : Général `#6B7280`, Apparence `#111827`, Barre de menu
`#0EA5E9`, Dock `#3B82F6`, Menu Démarrer `#6366F1`, Widgets `#F97316`, Raccourcis clavier
`#10B981`, À propos de Verger `#A855F7`.
