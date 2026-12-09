# Verger

Application Windows 11 qui donne au bureau l'apparence et l'ergonomie de macOS — barre de menu,
Dock, menu Démarrer façon Launchpad et widgets — sans rien retirer à Windows : la quitter rend
le bureau Windows d'origine, intact. Usage personnel.

- Cahier des charges : [docs/cahier-des-charges.md](docs/cahier-des-charges.md)
- Charte graphique (normative) : [docs/charte-graphique.md](docs/charte-graphique.md)
- Maquettes : [docs/maquettes/](docs/maquettes/)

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

Sous Linux ou macOS (intégration continue), `scripts/test.sh` compile aussi l'appli WPF grâce à
`EnableWindowsTargeting`, puis lance les tests ; seules les parties qui exigent Windows (fenêtres,
API Win32) ne peuvent y être exécutées et relèvent de la recette manuelle.
