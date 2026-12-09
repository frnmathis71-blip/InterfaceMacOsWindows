namespace Verger.App.Modules;

/// <summary>Liste des éléments visibles de Verger ; chaque étape y ajoute le sien.</summary>
internal static class ModuleCatalog
{
    public static void Register(VergerController controller)
    {
        controller.AddModule(new MenuBar.MenuBarModule(controller));
        controller.AddModule(new Dock.DockModule(controller));
        controller.AddModule(new StartMenu.StartMenuModule(controller));
        controller.AddModule(new Widgets.WidgetsModule(controller));
    }
}
