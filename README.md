# Verger

Application Windows 11 qui donne au bureau l'apparence et l'ergonomie de macOS — barre de menu,
Dock, menu Démarrer façon Launchpad et widgets — sans rien retirer à Windows : la quitter rend
le bureau Windows d'origine, intact. Usage personnel.

**Version 1.0.** Tests automatiques au vert ; la recette manuelle sur Windows reste à faire
avec la [fiche de recette](docs/recette.md).

- Cahier des charges : [docs/cahier-des-charges.md](docs/cahier-des-charges.md)
- Charte graphique (normative) : [docs/charte-graphique.md](docs/charte-graphique.md)
- Maquettes : [docs/maquettes/](docs/maquettes/)

## Installer (exécutable portable)

1. Récupérer `Verger.exe` (voir « Publier l'exécutable portable » plus bas), le copier dans un dossier
   de votre choix, par exemple `%LOCALAPPDATA%\Programs\Verger`.
2. Double-cliquer dessus. Aucune installation et aucun droit administrateur ne sont nécessaires ;
   .NET n'a pas besoin d'être installé, il est inclus dans le fichier.
3. Pour le lancer à chaque ouverture de session : Réglages › Général › « Lancer au démarrage de Windows ».

Désinstaller : quitter Verger, décocher le lancement au démarrage, puis supprimer `Verger.exe` et le
dossier `%LOCALAPPDATA%\Verger`.

## Utiliser

| Élément | Comment |
|---|---|
| Réglages | Clic sur l'icône de Verger dans la zone de notification, ou logo de la barre de menu |
| Menu Démarrer | Touche Windows seule, ou icône Menu Démarrer du Dock ; les raccourcis Win+E, Win+D, Win+L… restent ceux de Windows |
| Barre des tâches Windows | Bouton « Barre Windows » dans Réglages › Dock ou dans le menu de l'icône de notification |
| Widgets | Glisser pour déplacer ; clic droit pour la taille ou le retrait ; ajout dans Réglages › Widgets |
| Pause | Menu de l'icône de notification › Pause : Verger se retire, le bureau Windows revient |
| **Sortie de secours** | **Ctrl+Alt+Maj+Q** : quitte et rend la barre des tâches et la zone de travail |

Si Verger est fermé brutalement (plantage, Gestionnaire des tâches), son gardien rend aussitôt le bureau
Windows ; à défaut, le lancement suivant le fait.

### Fichiers

Tout est dans `%LOCALAPPDATA%\Verger` :

| Fichier | Contenu |
|---|---|
| `reglages.json` | Réglages, lisibles et modifiables à la main ; export et import dans Réglages › Général |
| `verger.log` | Journal : erreurs, et mesures de mémoire, processeur et démarrage (lignes « NF-01 » et « NF-03 ») |
| `session.json` | Présent seulement pendant que Verger modifie le bureau : sert à tout rendre après un plantage |

### Réseau et confidentialité

Verger ne collecte rien. Son seul accès à Internet est la météo : le nom de la ville choisie puis ses
coordonnées sont envoyés à Open-Meteo (`geocoding-api.open-meteo.com`, `api.open-meteo.com`), service
gratuit et sans compte. Sans widget Météo, Verger ne se connecte à rien.

## Structure

| Dossier | Rôle |
|---|---|
| `src/Verger.Core` | Logique indépendante de l'interface (.NET 10) : jetons de la charte, réglages, modèles, calculs. Testée sur toute plateforme. |
| `src/Verger.App` | Application WPF (.NET 10, Windows) : fenêtres, thèmes XAML, services qui parlent à Windows. |
| `tests/Verger.Tests` | Tests xUnit de `Verger.Core`, et contrôles de cohérence charte ↔ code ↔ XAML. |
| `scripts/test.sh` | Compile toute la solution puis lance tous les tests. |

## Prérequis

- Windows 11 23H2 ou plus récent, x64.
- [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) (ou Visual Studio 2026 Community
  avec la charge de travail « Développement .NET Desktop »).

## Compiler et lancer

```powershell
dotnet build Verger.slnx -c Release
dotnet run --project src/Verger.App -c Release
```

Ou ouvrez `Verger.slnx` dans Visual Studio 2026 et lancez le projet `Verger.App`.

## Tests

```powershell
dotnet test Verger.slnx -c Release
```

Sous Linux (intégration continue), `scripts/test.sh` compile aussi l'appli WPF grâce à
`EnableWindowsTargeting`, puis lance les tests ; seules les parties qui exigent Windows (fenêtres,
API Win32) ne peuvent y être exécutées et relèvent de la recette manuelle.

## Publier l'exécutable portable

```powershell
dotnet publish src/Verger.App -c Release -p:PublishProfile=Portable
```

Produit `publish\Verger.exe` : un seul fichier autonome pour Windows 11 x64 (profil
`src/Verger.App/Properties/PublishProfiles/Portable.pubxml`).

## Recette

La [fiche de recette](docs/recette.md) liste les 61 exigences du cahier des charges avec, pour chacune,
les tests automatiques qui la couvrent et le contrôle à faire à la main sur Windows. Un test vérifie
qu'aucune exigence n'y manque.
