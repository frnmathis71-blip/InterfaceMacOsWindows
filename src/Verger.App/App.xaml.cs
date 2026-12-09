using System.Windows;

namespace Verger.App;

/// <summary>Point d'entrée de Verger. Le socle (étape 2) y branche les services.</summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
    }
}
