using Verger.Core.Input;

namespace Verger.Core.StartMenu;

public enum WinKeyDecision
{
    /// <summary>Laisser passer l'événement tel quel (MD-02 : Win+E, Win+D, Win+L, Win+Tab… gardent leur effet).</summary>
    PassThrough,

    /// <summary>Touche Windows relâchée seule : masquer le menu Démarrer de Windows et ouvrir celui de Verger (MD-01).</summary>
    MaskAndOpenMenu,
}

/// <summary>
/// Lit les événements du hook clavier bas niveau (WH_KEYBOARD_LL). Seule la touche Windows pressée puis
/// relâchée seule est interceptée ; aucun événement n'est jamais avalé : au relâchement, on injecte une
/// touche neutre pour que Windows n'ouvre pas son propre menu.
/// </summary>
public sealed class WinKeyDetector
{
    /// <summary>Touche virtuelle non attribuée, injectée pour neutraliser le menu Démarrer de Windows.</summary>
    public const int MaskKey = 0xE8;

    private bool _winDown;
    private bool _combined;

    /// <summary>MD-11 : désactivé, la touche Windows retrouve son comportement d'origine.</summary>
    public bool Enabled { get; set; } = true;

    public static bool IsWinKey(int virtualKey) => virtualKey is KeyGesture.VkLWin or KeyGesture.VkRWin;

    public WinKeyDecision OnKey(int virtualKey, bool keyUp, bool injected)
    {
        if (injected) return WinKeyDecision.PassThrough; // nos propres frappes et celles des autres outils
        if (IsWinKey(virtualKey))
        {
            if (!keyUp)
            {
                if (!_winDown) _combined = false; // la répétition automatique ne remet pas à zéro
                _winDown = true;
                return WinKeyDecision.PassThrough;
            }
            var lone = _winDown && !_combined;
            _winDown = false;
            return lone && Enabled ? WinKeyDecision.MaskAndOpenMenu : WinKeyDecision.PassThrough;
        }
        if (_winDown && !keyUp) _combined = true; // Win+E, Win+D, Win+L, Win+Tab…
        return WinKeyDecision.PassThrough;
    }

    /// <summary>Un clic pendant que Win est enfoncée compte comme un raccourci.</summary>
    public void OnMouseButton()
    {
        if (_winDown) _combined = true;
    }
}
