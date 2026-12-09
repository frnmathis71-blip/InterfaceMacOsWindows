using Verger.Core.Input;
using Verger.Core.Localization;

namespace Verger.Core.MenuBar;

/// <summary>Entrée de menu qui envoie un raccourci standard à l'appli active ; null dans une liste = séparateur.</summary>
public sealed record ShortcutEntry(string LabelKey, string Shortcut)
{
    public string Label => Strings.Get(LabelKey);
    public KeyGesture Gesture => KeyGesture.Parse(Shortcut);
}

public sealed record GenericMenu(string TitleKey, IReadOnlyList<ShortcutEntry?> Entries)
{
    public string Title => Strings.Get(TitleKey);
}

/// <summary>BM-05 : menus Fichier, Édition, Affichage génériques.</summary>
public static class GenericMenus
{
    public static IReadOnlyList<GenericMenu> All { get; } =
    [
        new("Menu.File",
        [
            new("Menu.New", "Ctrl+N"), new("Menu.Open", "Ctrl+O"), new("Menu.Save", "Ctrl+S"), null,
            new("Menu.Print", "Ctrl+P"), null,
            new("Menu.CloseWindow", "Ctrl+W"),
        ]),
        new("Menu.Edit",
        [
            new("Menu.Undo", "Ctrl+Z"), new("Menu.Redo", "Ctrl+Y"), null,
            new("Menu.Cut", "Ctrl+X"), new("Menu.Copy", "Ctrl+C"), new("Menu.Paste", "Ctrl+V"), new("Menu.SelectAll", "Ctrl+A"), null,
            new("Menu.Find", "Ctrl+F"),
        ]),
        new("Menu.View",
        [
            new("Menu.ZoomIn", "Ctrl++"), new("Menu.ZoomOut", "Ctrl+−"), null,
            new("Menu.FullScreen", "F11"),
        ]),
    ];
}

/// <summary>Une frappe envoyée par SendInput.</summary>
public readonly record struct KeyStroke(int VirtualKey, bool KeyUp);

public static class KeyStrokes
{
    public const int VkShift = 0x10, VkControl = 0x11, VkMenu = 0x12;

    /// <summary>Séquence complète : modificateurs enfoncés, touche, puis relâchement dans l'ordre inverse.</summary>
    public static IReadOnlyList<KeyStroke> For(KeyGesture gesture)
    {
        var modifiers = new List<int>();
        if (gesture.Modifiers.HasFlag(KeyModifiers.Ctrl)) modifiers.Add(VkControl);
        if (gesture.Modifiers.HasFlag(KeyModifiers.Alt)) modifiers.Add(VkMenu);
        if (gesture.Modifiers.HasFlag(KeyModifiers.Shift)) modifiers.Add(VkShift);
        if (gesture.Modifiers.HasFlag(KeyModifiers.Win)) modifiers.Add(KeyGesture.VkLWin);
        var strokes = modifiers.Select(m => new KeyStroke(m, false)).ToList();
        strokes.Add(new KeyStroke(gesture.VirtualKey, false));
        strokes.Add(new KeyStroke(gesture.VirtualKey, true));
        strokes.AddRange(Enumerable.Reverse(modifiers).Select(m => new KeyStroke(m, true)));
        return strokes;
    }
}
