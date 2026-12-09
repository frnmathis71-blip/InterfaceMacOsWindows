# Fiche de recette — Verger 1.0

Livrable 4 du cahier des charges. Une ligne par exigence : le test automatique qui la couvre, puis le
contrôle à faire à la main sur un PC Windows 11.

## État au 9 décembre 2026

- **Tests automatiques : 294 réussis, 0 échec** (`scripts/test.sh` ; `dotnet test Verger.slnx -c Release` sous Windows).
  Ils couvrent la logique, la cohérence charte ↔ code ↔ XAML, la sortie sûre et les contrôles de sécurité
  possibles sur le code.
- **Contrôles manuels : à faire.** L'appli a été compilée et testée hors de Windows : rien de ce qui
  demande un vrai bureau Windows (fenêtres, deux écrans, mises à l'échelle, plein écran, mesures du
  processeur et de la mémoire) n'a encore été vérifié. Cochez la colonne « Manuel » au fil de la recette.
- **Jalon Version 1.0** : il demande aussi une semaine d'usage quotidien sans retour forcé au bureau Windows.

Légende : ✅ vérifié · ☐ à vérifier · ❌ en échec (noter le problème sous le tableau).

## Préparer la recette

1. Publier l'exécutable portable : `dotnet publish src/Verger.App -c Release -p:PublishProfile=Portable`
   (le fichier produit est `publish\Verger.exe`).
2. Le copier où l'on veut et le lancer, sans droits administrateur.
3. Garder ouvert le journal `%LOCALAPPDATA%\Verger\verger.log` (Réglages › À propos de Verger › Ouvrir le journal).
4. Sortie d'urgence à tout moment : **Ctrl+Alt+Maj+Q**.


## Réglages (RG)

| Exigence | Description | Prio. | Tests automatiques | Auto | Contrôle manuel sur Windows | Manuel |
|---|---|---|---|---|---|---|
| RG-01 | Fenêtre de réglages façon Préférences Système : un onglet par élément | M | `TrayAndTabsTests` | ✅ | Ouvrir les réglages depuis l'icône de notification : 8 onglets, comme `reglages.png` | ☐ |
| RG-02 | Activer ou désactiver indépendamment barre, Dock et widgets | M | `ModuleHostTests` | ✅ | Désactiver puis réactiver la barre, le Dock, les widgets : chacun disparaît et revient seul | ☐ |
| RG-03 | Thèmes clair, sombre, automatique (suit Windows) | M | `ThemeResolverTests` | ✅ | Clair, sombre, automatique ; en automatique, changer le thème de Windows | ☐ |
| RG-04 | Lancement au démarrage de Windows, désactivable | M | `StartupRegistrationTests` | ✅ | Cocher, redémarrer la session : Verger se lance ; décocher, redémarrer : il ne se lance plus | ☐ |
| RG-05 | Réglages enregistrés dans un fichier JSON lisible, exportable et importable | M | `SettingsStoreTests` | ✅ | Exporter, modifier un réglage, importer : la valeur d'origine revient ; ouvrir `reglages.json` dans le Bloc-notes | ☐ |
| RG-06 | Icône dans la zone de notification : Réglages, Pause, Quitter | M | `TrayAndTabsTests` | ✅ | Menu de l'icône : Réglages, Barre Windows, Pause, Quitter | ☐ |
| RG-07 | Raccourci d'urgence (ex. Ctrl+Alt+Maj+Q) qui quitte et restaure le bureau Windows | M | `KeyGestureTests`, `ShellStateGuardTests` | ✅ | Ctrl+Alt+Maj+Q : Verger quitte, barre des tâches et zone de travail reviennent | ☐ |

## Barre de menu (BM)

| Exigence | Description | Prio. | Tests automatiques | Auto | Contrôle manuel sur Windows | Manuel |
|---|---|---|---|---|---|---|
| BM-01 | Barre fixe en haut de chaque écran, hauteur 24 à 28 px, fond translucide flouté | M | `PleinEcranEtBandeTests` | ✅ | Barre sur chaque écran, 28 px, translucide floutée, à 100 % et 150 % | ☐ |
| BM-02 | Réserve sa bande d'écran : les fenêtres maximisées s'arrêtent dessous | M | `PleinEcranEtBandeTests` | ✅ | Maximiser une fenêtre : son bord haut s'arrête sous la barre | ☐ |
| BM-03 | Affiche à gauche un logo de menu (icône libre, pas la pomme Apple) ouvrant : À propos du PC, Paramètres, Veille, Redémarrer, Arrêter | M | `MenuDuLogoTests` | ✅ | Logo : À propos du PC, Paramètres, Veille, Redémarrer, Arrêter | ☐ |
| BM-04 | Affiche le nom de l'application au premier plan, mis à jour en temps réel | M | `AppliActiveTests` | ✅ | Passer d'une appli à l'autre : le nom suit en temps réel | ☐ |
| BM-05 | Menus Fichier, Édition, Affichage génériques à côté du nom de l'appli : chaque entrée envoie le raccourci standard à l'appli active (Nouveau Ctrl+N, Ouvrir Ctrl+O, Enregistrer Ctrl+S, Imprimer Ctrl+P, Annuler Ctrl+Z, Rétablir Ctrl+Y, Couper Ctrl+X, Copier Ctrl+C, Coller Ctrl+V, Tout sélectionner Ctrl+A, Rechercher Ctrl+F, Zoom Ctrl+ +/−, Plein écran F11, Fermer la fenêtre Ctrl+W) | M | `MenusGeneriquesTests` | ✅ | Dans le Bloc-notes : Fichier › Nouveau, Édition › Coller, Affichage › Zoom… agissent | ☐ |
| BM-06 | À droite : date et heure au format choisi, batterie, Wi-Fi, volume | M | `IndicateursTests` | ✅ | Date et heure, batterie (portable), Wi-Fi, volume à droite | ☐ |
| BM-07 | Centre de contrôle au clic : Wi-Fi, Bluetooth, volume, luminosité, mode sombre, Ne pas déranger, lecture musicale | M | `CentreDeControleTests` | ✅ | Centre de contrôle : Wi-Fi, Bluetooth, volume, luminosité, mode sombre, Ne pas déranger, musique | ☐ |
| BM-08 | En plein écran (jeu, vidéo), la barre de cet écran se masque automatiquement | M | `PleinEcranEtBandeTests` | ✅ | Vidéo YouTube en plein écran sur un écran : sa barre se masque, l'autre reste | ☐ |

## Dock (DK)

| Exigence | Description | Prio. | Tests automatiques | Auto | Contrôle manuel sur Windows | Manuel |
|---|---|---|---|---|---|---|
| DK-01 | Dock centré en bas de l'écran principal, fond translucide flouté, coins arrondis | M | `DispositionDuDockTests` | ✅ | Dock centré en bas, translucide, coins arrondis, comme `bureau-sombre.png` | ☐ |
| DK-02 | Applis épinglées + applis ouvertes, avec un point sous chaque appli ouverte | M | `ModeleDuDockTests` | ✅ | Ouvrir une appli non épinglée : elle apparaît avec un point | ☐ |
| DK-03 | Grossissement des icônes au survol (effet loupe), réglable ou désactivable | M | `LoupeTests` | ✅ | Survol : effet loupe ; réglage de 1× (désactivé) à 2× | ☐ |
| DK-04 | Clic : lance l'appli, ou remet au premier plan sa fenêtre ; clic sur l'appli active : la réduit | M | `ClicDuDockTests` | ✅ | Clic : lance, ramène au premier plan, réduit l'appli active | ☐ |
| DK-05 | Clic droit : Garder dans le Dock, Afficher dans l'Explorateur, liste des fenêtres, Quitter | M | `MenuContextuelDuDockTests` | ✅ | Clic droit : Garder dans le Dock, Afficher dans l'Explorateur, fenêtres, Quitter | ☐ |
| DK-06 | Glisser-déposer pour réordonner et pour épingler une appli | S | `EpinglageTests` | ✅ | Glisser une icône pour réordonner ; glisser un .exe pour l'épingler | ☐ |
| DK-07 | Corbeille à droite d'un séparateur, glisser un fichier dessus le supprime | S | `EpinglageTests` | ✅ | Glisser un fichier sur la Corbeille : il part dans la Corbeille de Windows | ☐ |
| DK-08 | Masquage automatique optionnel, réapparition au survol du bord bas | M | `MasquageAutomatiqueTests` | ✅ | Masquage automatique : le Dock part et revient au survol du bord bas | ☐ |
| DK-09 | Barre des tâches Windows masquée par défaut tant que l'appli tourne, restaurée à la fermeture | M | `MasquageAutomatiqueTests`, `ShellStateGuardTests` | ✅ | Au lancement, barre des tâches masquée ; à la fermeture, elle revient | ☐ |
| DK-10 | Pastilles de notification (badges) quand Windows les fournit | S | `ModeleDuDockTests` | ✅ | Message non lu (Courrier, Teams…) : pastille rouge sur l'icône | ☐ |
| DK-11 | Bouton « Barre Windows », dans les réglages et dans le menu de l'icône de notification, qui réaffiche ou masque la barre des tâches Windows à la demande | M | `MasquageAutomatiqueTests`, `ShellStateGuardTests` | ✅ | Bouton « Barre Windows » dans les réglages et le menu de l'icône | ☐ |
| DK-12 | Option pour afficher le Dock sur chaque écran plutôt que sur l'écran principal seul | S | `DispositionDuDockTests` | ✅ | Option « sur chaque écran » : un Dock par écran | ☐ |

## Menu Démarrer (MD)

| Exigence | Description | Prio. | Tests automatiques | Auto | Contrôle manuel sur Windows | Manuel |
|---|---|---|---|---|---|---|
| MD-01 | La touche Windows seule ouvre le menu Démarrer perso au lieu de celui de Windows | M | `ToucheWindowsTests` | ✅ | Touche Windows seule : menu de Verger, pas celui de Windows | ☐ |
| MD-02 | Les raccourcis avec la touche Windows (Win+E, Win+D, Win+L, Win+Tab…) gardent leur effet d'origine | M | `ToucheWindowsTests` | ✅ | Win+E, Win+D, Win+L, Win+Tab : effet d'origine, sans menu de Verger | ☐ |
| MD-03 | Grille plein écran façon Launchpad, fond flouté, toutes les applis installées avec leur icône | M | `CatalogueEtRechercheTests`, `GrilleEtDossiersTests` | ✅ | Grille plein écran floutée, toutes les applis avec leur icône, comme `menu-demarrer-sombre.png` | ☐ |
| MD-04 | Champ de recherche actif dès l'ouverture : la grille se filtre à la frappe, Entrée lance la première appli | M | `CatalogueEtRechercheTests` | ✅ | Taper « bloc » puis Entrée : le Bloc-notes se lance | ☐ |
| MD-05 | Applis épinglées en tête, réorganisables par glisser-déposer | M | `GrilleEtDossiersTests` | ✅ | Épingler, désépingler, réordonner les épinglées | ☐ |
| MD-06 | Dossiers par catégorie (Jeux, Bureautique…), créés à la main | S | `GrilleEtDossiersTests` | ✅ | Créer un dossier « Jeux » et y ranger deux applis | ☐ |
| MD-07 | Accès rapide : Paramètres, Explorateur, Veille, Redémarrer, Arrêter | M | `FenetreDuMenuDemarrerTests` | ✅ | Barre d'accès rapide : Paramètres, Explorateur, Veille, Redémarrer, Arrêter | ☐ |
| MD-08 | Échap ou clic dans le vide ferme le menu | M | `FenetreDuMenuDemarrerTests` | ✅ | Échap, ou clic dans le vide : le menu se ferme | ☐ |
| MD-09 | S'ouvre sur l'écran où se trouve la souris | M | `ScreenChangesTests` | ✅ | Souris sur le 2ᵉ écran, touche Windows : le menu s'ouvre sur cet écran | ☐ |
| MD-10 | Icône dédiée dans le Dock pour l'ouvrir à la souris | S | `ModeleDuDockTests` | ✅ | Icône Menu Démarrer du Dock : ouvre le menu | ☐ |
| MD-11 | Réglage pour rendre à la touche Windows son comportement d'origine | M | `ToucheWindowsTests` | ✅ | Décocher l'interception : la touche Windows ouvre le menu de Windows | ☐ |

## Widgets (WG)

| Exigence | Description | Prio. | Tests automatiques | Auto | Contrôle manuel sur Windows | Manuel |
|---|---|---|---|---|---|---|
| WG-01 | Widgets posés sur le bureau de n'importe quel écran, sous les fenêtres, jamais au-dessus | M | `DispositionDesWidgetsTests`, `IsolationDesWidgetsTests` | ✅ | Widgets sur les deux écrans, toujours derrière les fenêtres (même après un clic dessus) | ☐ |
| WG-02 | Horloge (grande, avec la date) | M | `HorlogeEtCalendrierTests` | ✅ | Grande horloge et date en français | ☐ |
| WG-03 | Météo de la ville choisie, via Open-Meteo | M | `MeteoTests` | ✅ | Choisir « Lyon » dans les réglages : la météo de Lyon s'affiche | ☐ |
| WG-04 | Cadre photo : une image ou un diaporama d'un dossier choisi | M | `PhotoEtNotesTests` | ✅ | Choisir un dossier de photos : diaporama à l'intervalle réglé | ☐ |
| WG-05 | Musique en cours (titre, artiste, pochette, lecture/pause) via les contrôles média de Windows | S | `CentreDeControleTests` | ✅ | Lancer de la musique (Spotify, Groove…) : titre, artiste, pochette, lecture/pause | ☐ |
| WG-06 | Déplacement à la souris, positions mémorisées par écran, deux tailles par widget | M | `DispositionDesWidgetsTests` | ✅ | Déplacer un widget sur le 2ᵉ écran, relancer Verger : il y revient ; petite et grande taille | ☐ |
| WG-07 | Ajout et retrait de widgets depuis les réglages | M | `DispositionDesWidgetsTests`, `ReglagesDesWidgetsTests` | ✅ | Ajouter puis retirer un widget depuis les réglages | ☐ |
| WG-08 | Calendrier du mois, jour courant mis en avant | S | `HorlogeEtCalendrierTests` | ✅ | Calendrier du mois, jour courant en rouge | ☐ |
| WG-09 | Batterie : niveau et charge en cours (PC portable) | S | `SystemeEtBatterieTests` | ✅ | Portable : niveau de batterie et « En charge » au branchement | ☐ |
| WG-10 | Processeur et mémoire : utilisation en pourcentage, rafraîchie toutes les 2 s | S | `SystemeEtBatterieTests` | ✅ | Processeur et mémoire qui bougent toutes les 2 s | ☐ |
| WG-11 | Notes : bloc de texte libre, enregistré automatiquement | S | `PhotoEtNotesTests` | ✅ | Taper une note, quitter Verger, relancer : la note est là | ☐ |

## Exigences non fonctionnelles (NF)

| Exigence | Description | Prio. | Tests automatiques | Auto | Contrôle manuel sur Windows | Manuel |
|---|---|---|---|---|---|---|
| NF-01 | Performance : Mémoire < 150 Mo, processeur < 1 % au repos, < 5 % pendant une animation du Dock | M | `ExigencesNonFonctionnellesTests` | ✅ | Lire les lignes « NF-01 » du journal après 1 h d'usage ; Gestionnaire des tâches en contrôle | ☐ |
| NF-02 | Fluidité : Animations à 60 images/s sur un écran 60 Hz, sans saccade visible | M | `ExigencesNonFonctionnellesTests` | ✅ | Survol du Dock et ouverture du menu Démarrer sur un écran 60 Hz : pas de saccade visible | ☐ |
| NF-03 | Démarrage : Barre et Dock affichés moins de 3 s après l'ouverture de session | M | `ExigencesNonFonctionnellesTests` | ✅ | Ouvrir une session : lire la ligne « NF-03 » du journal | ☐ |
| NF-04 | Réversibilité : Quitter l'appli, ou un plantage, restaure la barre des tâches et la zone de travail Windows | M | `ExigencesNonFonctionnellesTests`, `ShellStateGuardTests` | ✅ | Quitter ; tuer `Verger.exe` dans le Gestionnaire des tâches ; redémarrer le PC : bureau intact à chaque fois | ☐ |
| NF-05 | Sécurité : Aucun droit administrateur requis ; aucun fichier système, ni l'Explorateur, n'est modifié ou injecté | M | `ExigencesNonFonctionnellesTests` | ✅ | Lancer depuis un compte standard, sans invite UAC | ☐ |
| NF-06 | Sécurité : Aucune collecte de données ; seul appel réseau : la météo | M | `ExigencesNonFonctionnellesTests` | ✅ | Pare-feu ou Moniteur de ressources : seules des connexions vers *.open-meteo.com | ☐ |
| NF-07 | Compatibilité : Windows 11 23H2 et suivants, x64 ; écrans 100 % à 200 % de mise à l'échelle | M | `ExigencesNonFonctionnellesTests` | ✅ | Windows 11 23H2 x64, écrans à 100 %, 150 % et 200 % | ☐ |
| NF-08 | Multi-écran : Une barre de menu par écran ; branchement, retrait et changement de résolution d'un écran pris en compte sans redémarrer l'appli | M | `ExigencesNonFonctionnellesTests`, `ScreenChangesTests` | ✅ | Brancher, débrancher un écran, changer sa résolution : barre, Dock et widgets suivent sans redémarrer | ☐ |
| NF-09 | Jeux : Rien ne s'affiche au-dessus d'une appli en plein écran exclusif | M | `ExigencesNonFonctionnellesTests` | ✅ | Jeu en plein écran exclusif : ni barre, ni Dock, ni widget par-dessus | ☐ |
| NF-10 | Robustesse : Une erreur dans un widget n'arrête ni la barre ni le Dock ; erreurs consignées dans un fichier journal | M | `ExigencesNonFonctionnellesTests`, `IsolationDesWidgetsTests`, `ModuleHostTests` | ✅ | Couper le réseau : le widget Météo affiche « momentanément indisponible », le reste fonctionne ; erreur dans `verger.log` | ☐ |
| NF-11 | Accessibilité : Respecte le réglage Windows « Réduire les animations » et le contraste élevé | M | `ExigencesNonFonctionnellesTests` | ✅ | Activer « Effets d'animation » = non et le contraste élevé : plus d'animation, plus de transparence | ☐ |
| NF-12 | Langue : Interface en français, textes isolés dans des fichiers de ressources pour d'autres langues | M | `ExigencesNonFonctionnellesTests`, `LocalisationTests` | ✅ | Tous les textes en français | ☐ |

## Mesures NF-01 à NF-03

Verger écrit lui-même ses mesures dans le journal : une ligne « NF-01 » par minute (mémoire, processeur au
repos ou pendant l'animation du Dock) et une ligne « NF-03 » au démarrage. Une ligne hors budget est écrite
en `[ERREUR]` et finit par « HORS BUDGET ».

| Mesure | Budget | Valeur relevée | Conforme |
|---|---|---|---|
| Mémoire après 1 h d'usage (NF-01) | < 150 Mo | | ☐ |
| Processeur au repos, moyenne sur 10 min (NF-01) | < 1 % | | ☐ |
| Processeur pendant le survol du Dock (NF-01) | < 5 % | | ☐ |
| Images par seconde, survol du Dock et menu Démarrer (NF-02) | 60 sur un écran 60 Hz | | ☐ |
| Barre et Dock affichés après l'ouverture de session (NF-03) | < 3 s | | ☐ |

## Jalons

| Jalon | État |
|---|---|
| Maquettes OK | ✅ Maquettes claires et sombres dans `docs/maquettes/` |
| Sortie sûre | ✅ automatique · ☐ manuel (NF-04) |
| Barre OK | ✅ automatique · ☐ manuel sur deux écrans, avec plein écran |
| Dock OK | ✅ automatique · ☐ manuel à 100 % et 150 % |
| Démarrer OK | ✅ automatique · ☐ manuel (Win+E, Win+D, Win+L) |
| Widgets OK | ✅ automatique · ☐ manuel |
| Version 1.0 | ☐ mesures NF ci-dessus, puis une semaine d'usage quotidien |

## Problèmes relevés

| Date | Exigence | Constat | Suite donnée |
|---|---|---|---|
| | | | |
