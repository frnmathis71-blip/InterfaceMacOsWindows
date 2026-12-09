# Cahier des charges — Verger, interface façon macOS pour Windows

*9 décembre 2026 · Mathis — transcription du PDF « Cahier des charges — Interface macOS pour Windows ».*

## Contexte et objectifs

Le projet, baptisé **Verger**, vise une application Windows 11 qui donne au bureau
l'apparence et l'ergonomie de macOS, sans rien retirer à Windows. Elle s'ajoute par-dessus
le système : la quitter rend le bureau Windows d'origine, intact.

Objectifs :

1. Reproduire quatre éléments emblématiques de macOS, sur tous les écrans : la barre de menu
   en haut, le Dock en bas, un menu Démarrer façon Launchpad et des widgets sur le bureau.
2. Conserver les avantages de Windows : compatibilité des logiciels et des jeux, Explorateur,
   Alt+Tab, raccourcis Windows, multi-écran.
3. Rester réversible et sûr : aucune modification des fichiers système, de l'Explorateur ou du
   registre en dehors des réglages propres à l'application.
4. Rester léger : l'application tourne en permanence et ne doit pas ralentir le PC.

Utilisateur cible : un utilisateur de Windows 11 qui aime l'esthétique de macOS, à l'aise pour
installer Visual Studio et compiler un projet C#. Usage strictement personnel ; le code est
hébergé sur un dépôt GitHub privé.

## Périmètre

La V1 couvre la barre de menu, le Dock, le menu Démarrer perso, les widgets de bureau et un
panneau de réglages, sur tous les écrans. Le reste est repéré pour plus tard.

| Élément | Version | Remarque |
|---|---|---|
| Barre de menu en haut | V1 | Sur chaque écran ; appli active, horloge, Centre de contrôle |
| Dock en bas | V1 | Remplace visuellement la barre des tâches, qu'un bouton peut réafficher |
| Menu Démarrer perso | V1 | Ouvert par la touche Windows, remplace le menu Démarrer d'origine |
| Widgets de bureau | V1 | Horloge, météo, photo, musique, calendrier, batterie, processeur et mémoire, notes |
| Panneau de réglages | V1 | Activer ou désactiver chaque élément, thèmes |
| Icône de zone de notification | V1 | Menu rapide : réglages, barre Windows, pause, quitter |
| Spotlight (lanceur clavier) | V2 | Recherche d'applis et de fichiers |
| Mission Control et coins actifs | V2 | Vue de toutes les fenêtres |
| Boutons de fenêtre ronds façon macOS | Hors périmètre | Exige de modifier les autres applis, risque de stabilité |
| Remplacement de l'Explorateur ou du shell | Hors périmètre | Contraire à l'objectif de réversibilité |
| Icônes, polices et fonds Apple d'origine | Hors périmètre | Propriété d'Apple, non redistribuables |

## Exigences fonctionnelles

Chaque exigence porte un identifiant pour la recette. Priorité : **M** = indispensable en V1,
**S** = souhaitable.

### Barre de menu (BM)

| ID | Exigence | Priorité |
|---|---|---|
| BM-01 | Barre fixe en haut de chaque écran, hauteur 24 à 28 px, fond translucide flouté | M |
| BM-02 | Réserve sa bande d'écran : les fenêtres maximisées s'arrêtent dessous | M |
| BM-03 | Affiche à gauche un logo de menu (icône libre, pas la pomme Apple) ouvrant : À propos du PC, Paramètres, Veille, Redémarrer, Arrêter | M |
| BM-04 | Affiche le nom de l'application au premier plan, mis à jour en temps réel | M |
| BM-05 | Menus Fichier, Édition, Affichage génériques à côté du nom de l'appli : chaque entrée envoie le raccourci standard à l'appli active (Nouveau Ctrl+N, Ouvrir Ctrl+O, Enregistrer Ctrl+S, Imprimer Ctrl+P, Annuler Ctrl+Z, Rétablir Ctrl+Y, Couper Ctrl+X, Copier Ctrl+C, Coller Ctrl+V, Tout sélectionner Ctrl+A, Rechercher Ctrl+F, Zoom Ctrl+ +/−, Plein écran F11, Fermer la fenêtre Ctrl+W) | M |
| BM-06 | À droite : date et heure au format choisi, batterie, Wi-Fi, volume | M |
| BM-07 | Centre de contrôle au clic : Wi-Fi, Bluetooth, volume, luminosité, mode sombre, Ne pas déranger, lecture musicale | M |
| BM-08 | En plein écran (jeu, vidéo), la barre de cet écran se masque automatiquement | M |

### Dock (DK)

| ID | Exigence | Priorité |
|---|---|---|
| DK-01 | Dock centré en bas de l'écran principal, fond translucide flouté, coins arrondis | M |
| DK-02 | Applis épinglées + applis ouvertes, avec un point sous chaque appli ouverte | M |
| DK-03 | Grossissement des icônes au survol (effet loupe), réglable ou désactivable | M |
| DK-04 | Clic : lance l'appli, ou remet au premier plan sa fenêtre ; clic sur l'appli active : la réduit | M |
| DK-05 | Clic droit : Garder dans le Dock, Afficher dans l'Explorateur, liste des fenêtres, Quitter | M |
| DK-06 | Glisser-déposer pour réordonner et pour épingler une appli | S |
| DK-07 | Corbeille à droite d'un séparateur, glisser un fichier dessus le supprime | S |
| DK-08 | Masquage automatique optionnel, réapparition au survol du bord bas | M |
| DK-09 | Barre des tâches Windows masquée par défaut tant que l'appli tourne, restaurée à la fermeture | M |
| DK-10 | Pastilles de notification (badges) quand Windows les fournit | S |
| DK-11 | Bouton « Barre Windows », dans les réglages et dans le menu de l'icône de notification, qui réaffiche ou masque la barre des tâches Windows à la demande | M |
| DK-12 | Option pour afficher le Dock sur chaque écran plutôt que sur l'écran principal seul | S |

### Widgets de bureau (WG)

| ID | Exigence | Priorité |
|---|---|---|
| WG-01 | Widgets posés sur le bureau de n'importe quel écran, sous les fenêtres, jamais au-dessus | M |
| WG-02 | Horloge (grande, avec la date) | M |
| WG-03 | Météo de la ville choisie, via Open-Meteo | M |
| WG-04 | Cadre photo : une image ou un diaporama d'un dossier choisi | M |
| WG-05 | Musique en cours (titre, artiste, pochette, lecture/pause) via les contrôles média de Windows | S |
| WG-06 | Déplacement à la souris, positions mémorisées par écran, deux tailles par widget | M |
| WG-07 | Ajout et retrait de widgets depuis les réglages | M |
| WG-08 | Calendrier du mois, jour courant mis en avant | S |
| WG-09 | Batterie : niveau et charge en cours (PC portable) | S |
| WG-10 | Processeur et mémoire : utilisation en pourcentage, rafraîchie toutes les 2 s | S |
| WG-11 | Notes : bloc de texte libre, enregistré automatiquement | S |

### Menu Démarrer perso (MD)

| ID | Exigence | Priorité |
|---|---|---|
| MD-01 | La touche Windows seule ouvre le menu Démarrer perso au lieu de celui de Windows | M |
| MD-02 | Les raccourcis avec la touche Windows (Win+E, Win+D, Win+L, Win+Tab…) gardent leur effet d'origine | M |
| MD-03 | Grille plein écran façon Launchpad, fond flouté, toutes les applis installées avec leur icône | M |
| MD-04 | Champ de recherche actif dès l'ouverture : la grille se filtre à la frappe, Entrée lance la première appli | M |
| MD-05 | Applis épinglées en tête, réorganisables par glisser-déposer | M |
| MD-06 | Dossiers par catégorie (Jeux, Bureautique…), créés à la main | S |
| MD-07 | Accès rapide : Paramètres, Explorateur, Veille, Redémarrer, Arrêter | M |
| MD-08 | Échap ou clic dans le vide ferme le menu | M |
| MD-09 | S'ouvre sur l'écran où se trouve la souris | M |
| MD-10 | Icône dédiée dans le Dock pour l'ouvrir à la souris | S |
| MD-11 | Réglage pour rendre à la touche Windows son comportement d'origine | M |

### Réglages et système (RG)

| ID | Exigence | Priorité |
|---|---|---|
| RG-01 | Fenêtre de réglages façon Préférences Système : un onglet par élément | M |
| RG-02 | Activer ou désactiver indépendamment barre, Dock et widgets | M |
| RG-03 | Thèmes clair, sombre, automatique (suit Windows) | M |
| RG-04 | Lancement au démarrage de Windows, désactivable | M |
| RG-05 | Réglages enregistrés dans un fichier JSON lisible, exportable et importable | M |
| RG-06 | Icône dans la zone de notification : Réglages, Pause, Quitter | M |
| RG-07 | Raccourci d'urgence (ex. Ctrl+Alt+Maj+Q) qui quitte et restaure le bureau Windows | M |

## Exigences non fonctionnelles

L'appli doit être invisible côté performances et ne jamais laisser Windows dans un état cassé.

| ID | Domaine | Exigence mesurable |
|---|---|---|
| NF-01 | Performance | Mémoire < 150 Mo, processeur < 1 % au repos, < 5 % pendant une animation du Dock |
| NF-02 | Fluidité | Animations à 60 images/s sur un écran 60 Hz, sans saccade visible |
| NF-03 | Démarrage | Barre et Dock affichés moins de 3 s après l'ouverture de session |
| NF-04 | Réversibilité | Quitter l'appli, ou un plantage, restaure la barre des tâches et la zone de travail Windows |
| NF-05 | Sécurité | Aucun droit administrateur requis ; aucun fichier système, ni l'Explorateur, n'est modifié ou injecté |
| NF-06 | Sécurité | Aucune collecte de données ; seul appel réseau : la météo |
| NF-07 | Compatibilité | Windows 11 23H2 et suivants, x64 ; écrans 100 % à 200 % de mise à l'échelle |
| NF-08 | Multi-écran | Une barre de menu par écran ; branchement, retrait et changement de résolution d'un écran pris en compte sans redémarrer l'appli |
| NF-09 | Jeux | Rien ne s'affiche au-dessus d'une appli en plein écran exclusif |
| NF-10 | Robustesse | Une erreur dans un widget n'arrête ni la barre ni le Dock ; erreurs consignées dans un fichier journal |
| NF-11 | Accessibilité | Respecte le réglage Windows « Réduire les animations » et le contraste élevé |
| NF-12 | Langue | Interface en français, textes isolés dans des fichiers de ressources pour d'autres langues |

## Architecture et choix techniques

Une seule application C# / WPF sur .NET 10 (version LTS) regroupe l'interface et ses services ;
elle utilise les API de Windows sans jamais les modifier.

```
Interface   : Barre de menu (appli active, heure) · Dock (applis et loupe) · Réglages (fenêtre et icône) · Widgets (sur le bureau)
                    │                         │                          │                              │
Services    : Fenêtres (suivi, premier plan) · Lanceur (ouvrir, épingler) · Configuration (fichier JSON) · Météo et média (données des widgets)
                    │                         │                          │                              │
Windows 11  : API Win32 (AppBar, événements) · Shell Windows (lancement, icônes) · Dossier AppData (réglages, journal) · Médias, Internet (SMTC, Open-Meteo)
```

Chaque élément visible s'appuie sur un service interne, qui seul parle à Windows : on peut ainsi
désactiver un élément sans toucher aux autres.

| Besoin | Solution envisagée |
|---|---|
| Barre de menu qui réserve sa bande d'écran | API AppBar de Windows (SHAppBarMessage), une fenêtre par écran |
| Écrans branchés ou retirés | Écoute des changements d'affichage de Windows, barres recréées à la volée |
| Connaître l'appli active et les fenêtres ouvertes | Événements Windows (SetWinEventHook, EnumWindows) |
| Fond translucide flouté | Effets Acrylic/Mica via DwmSetWindowAttribute |
| Masquer ou réafficher la barre des tâches Windows | Masquage de la fenêtre de la barre, restaurée par le bouton, à la fermeture et en cas de plantage |
| Ouvrir le menu Démarrer perso avec la touche Windows | Hook clavier bas niveau (WH_KEYBOARD_LL), sans droits administrateur ; seule la touche Windows pressée seule est interceptée |
| Liste des applis installées | Raccourcis du menu Démarrer Windows et applis du Store (dossier shell:AppsFolder) |
| Icônes des applis en 256 px | API d'images du Shell Windows |
| Musique en cours | Contrôles média de Windows (Windows.Media.Control) |
| Météo | Open-Meteo, gratuit et sans clé |
| Processeur, mémoire, batterie | Compteurs de performance et API d'alimentation de Windows |
| Widgets sous les fenêtres | Fenêtres maintenues en bas de l'ordre d'affichage |
| Lancement au démarrage | Entrée Run de l'utilisateur, sans droits administrateur |
| Icône de notification | Bibliothèque H.NotifyIcon (open source) |
| Style Fluent des réglages | Bibliothèque WPF-UI (open source), optionnelle |
| Distribution | Exécutable portable ; pas d'installeur nécessaire pour un usage personnel |

Outils : Visual Studio 2026 Community, Git et GitHub pour l'historique du code.

## Design et charte visuelle

Le rendu s'inspire de macOS sans copier ses ressources : formes, transparences et animations
similaires, mais icônes, polices et fonds libres de droits. Le détail normatif (jetons de
couleur, typographies, espacements, composants) est dans [charte-graphique.md](charte-graphique.md).

- **Matière** : fonds translucides floutés (effet Acrylic/Mica de Windows 11), bordure fine de 1 px semi-transparente.
- **Formes** : coins arrondis de 12 à 18 px pour le Dock et les widgets, 8 px pour les menus.
- **Typographie** : Segoe UI Variable (fournie avec Windows) ou Inter (libre), 13 px dans la barre de menu.
- **Icônes** : vraies icônes des applis extraites en 256 px ; icônes système tirées d'un jeu libre (Fluent UI Icons, Phosphor).
- **Couleurs** : thème clair et sombre ; couleur d'accent reprise de Windows.
- **Animations** : ressorts courts (200 à 300 ms) pour l'apparition des menus, rebond au lancement d'une appli dans le Dock, loupe progressive au survol.
- **Maquettes** : réalisées le 9 décembre 2026, détaillées ci-dessous.

**Interdit** : logo Apple, polices San Francisco, icônes et fonds d'écran Apple, le nom « macOS » dans le nom de l'appli.

## Maquettes

Les six écrans de la V1 sont dans [`docs/maquettes/`](maquettes/) ; ils servent de référence
visuelle pour le développement et la recette.

| Écran | Fichier | Ce qu'il montre | Exigences couvertes |
|---|---|---|---|
| Bureau, sombre | `bureau-sombre.png` | Barre de menu, Dock avec effet loupe et points des applis ouvertes, sept widgets | BM-01 à 06, DK-01 à 05, DK-07, MD-10, WG-01 à 11 |
| Bureau, clair | `bureau-clair.png` | Le même bureau en thème clair | RG-03 |
| Menu Démarrer, sombre | `menu-demarrer-sombre.png` | Grille plein écran, recherche, applis épinglées, dossier Jeux, accès rapide | MD-03 à 07 |
| Menu Démarrer, clair | `menu-demarrer-clair.png` | Le même menu en thème clair | RG-03 |
| Barre de menu ouverte | `barre-de-menu-ouverte.png` | Menu Édition générique avec raccourcis, Centre de contrôle | BM-05, BM-07 |
| Réglages | `reglages.png` | Onglet Dock : taille, agrandissement, masquage, Dock par écran, bouton « Afficher la barre Windows » | RG-01, DK-03, DK-08, DK-11, DK-12 |

La météo, la musique et les notes affichées sont des exemples. Restent à maquetter : les autres
onglets des réglages et le menu de l'icône de notification.

## Planning, livrables et recette

La V1 se construit en sept étapes ; on ne passe à la suivante qu'une fois le jalon validé. Le
jalon « Sortie sûre » vient avant tout le reste : dès le socle, quitter ou faire planter l'appli
doit rendre un bureau Windows intact.

### Étapes

| N° | Étape | Branche | Contenu | Jalon de sortie |
|---|---|---|---|---|
| 1 | Cadrage | `etape-01-cadrage` | Maquettes, questions tranchées, structure de la solution, jetons de la charte graphique | Maquettes OK |
| 2 | Socle | `etape-02-socle` | Réglages (RG), écrans, journal, sortie sûre, icône de notification | Sortie sûre |
| 3 | Barre | `etape-03-barre` | BM-01 à BM-08 | Barre OK |
| 4 | Dock | `etape-04-dock` | DK-01 à DK-12 | Dock OK |
| 5 | Démarrer | `etape-05-demarrer` | MD-01 à MD-11 | Démarrer OK |
| 6 | Widgets | `etape-06-widgets` | WG-01 à WG-11 | Widgets OK |
| 7 | Recette | `etape-07-recette` | Tests NF-01 à NF-12, fiche de recette, version 1.0 | Version 1.0 |

### Livrables de la V1

1. Maquettes de la barre, du Dock, des widgets et des réglages, en clair et en sombre.
2. Code source sur un dépôt GitHub privé, avec un fichier README d'installation et de compilation.
3. Exécutable portable.
4. Fiche de recette remplie (tableau ci-dessous).

### Jalons

| Jalon | Critère de validation |
|---|---|
| Maquettes OK | Toutes les maquettes validées en clair et en sombre |
| Sortie sûre | Bouton « Barre Windows », quitter, tuer le processus ou redémarrer : la barre des tâches et la zone de travail reviennent à chaque fois (NF-04, DK-11, RG-07) |
| Barre OK | Toutes les exigences BM de priorité M validées sur deux écrans, y compris en plein écran (BM-08) |
| Dock OK | Toutes les exigences DK de priorité M validées, sur 100 % et 150 % de mise à l'échelle |
| Démarrer OK | Toutes les exigences MD de priorité M validées ; Win+E, Win+D et Win+L fonctionnent toujours (MD-02) |
| Widgets OK | Toutes les exigences WG de priorité M validées ; un widget en erreur n'arrête pas le reste (NF-10) |
| Version 1.0 | NF-01 à NF-12 mesurées, une semaine d'usage quotidien sans retour au bureau Windows forcé |

## Décisions

Les neuf points en suspens ont été tranchés le 9 décembre 2026 ; aucune question ne reste ouverte.

| Sujet | Décision |
|---|---|
| Nom | Verger |
| Usage | Personnel, code sur un dépôt GitHub privé, pas de licence publique |
| Multi-écran | Barre de menu et widgets sur chaque écran dès la V1 (BM-01, WG-01, NF-08) |
| Barre des tâches Windows | Masquée par défaut, bouton pour la réafficher (DK-11) |
| Centre de contrôle | Proposition : Wi-Fi, Bluetooth, volume, luminosité, mode sombre, Ne pas déranger, musique (BM-07) |
| Météo | Open-Meteo (WG-03) |
| Menus de la barre | Menus Fichier / Édition / Affichage génériques qui envoient les raccourcis standard (BM-05) |
| Widgets en plus | Calendrier, batterie, processeur et mémoire, notes (WG-08 à WG-11) |
| Touche Windows | Ouvre le menu Démarrer perso (MD-01) |
