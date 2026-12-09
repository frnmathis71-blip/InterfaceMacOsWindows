using System.Globalization;

namespace Verger.Core.Input;

[Flags]
public enum KeyModifiers
{
    None = 0,
    Alt = 1,
    Ctrl = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>
/// Raccourci clavier (« Ctrl+Alt+Maj+Q », « Ctrl+Shift+Z », « F11 »). <see cref="VirtualKey"/> est le code
/// de touche virtuelle Windows, transmis tel quel à SendInput ou RegisterHotKey.
/// </summary>
public readonly record struct KeyGesture(KeyModifiers Modifiers, int VirtualKey)
{
    public const int VkPlus = 0xBB;   // VK_OEM_PLUS
    public const int VkMinus = 0xBD;  // VK_OEM_MINUS
    public const int VkEscape = 0x1B;
    public const int VkReturn = 0x0D;
    public const int VkLWin = 0x5B;
    public const int VkRWin = 0x5C;

    private static readonly Dictionary<string, KeyModifiers> ModifierNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ctrl"] = KeyModifiers.Ctrl, ["Control"] = KeyModifiers.Ctrl,
        ["Alt"] = KeyModifiers.Alt,
        ["Shift"] = KeyModifiers.Shift, ["Maj"] = KeyModifiers.Shift,
        ["Win"] = KeyModifiers.Win,
    };

    private static readonly Dictionary<string, int> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["+"] = VkPlus, ["Plus"] = VkPlus,
        ["-"] = VkMinus, ["−"] = VkMinus, ["Moins"] = VkMinus,
        ["Échap"] = VkEscape, ["Esc"] = VkEscape, ["Escape"] = VkEscape,
        ["Entrée"] = VkReturn, ["Enter"] = VkReturn,
        ["Tab"] = 0x09, ["Espace"] = 0x20, ["Space"] = 0x20,
    };

    public static KeyGesture Parse(string text)
    {
        if (!TryParse(text, out var gesture)) throw new FormatException($"Raccourci invalide : « {text} ».");
        return gesture;
    }

    public static bool TryParse(string? text, out KeyGesture gesture)
    {
        gesture = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        // « Ctrl++ » : le dernier « + » est la touche.
        var trimmed = text.Trim();
        var parts = trimmed.EndsWith("++", StringComparison.Ordinal)
            ? [.. trimmed[..^2].Split('+', StringSplitOptions.TrimEntries), "+"]
            : trimmed.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = KeyModifiers.None;
        foreach (var part in parts[..^1])
        {
            if (!ModifierNames.TryGetValue(part, out var m)) return false;
            modifiers |= m;
        }
        var key = KeyCode(parts[^1]);
        if (key is null) return false;
        gesture = new KeyGesture(modifiers, key.Value);
        return true;
    }

    private static int? KeyCode(string name)
    {
        if (NamedKeys.TryGetValue(name, out var named)) return named;
        if (name.Length == 1 && char.IsAsciiLetterOrDigit(name[0])) return char.ToUpperInvariant(name[0]);
        if (name.Length is 2 or 3 && (name[0] is 'F' or 'f') && int.TryParse(name[1..], out var f) && f is >= 1 and <= 24)
            return 0x70 + f - 1;
        return null;
    }

    /// <summary>Texte affiché, en français (« Ctrl+Alt+Maj+Q »).</summary>
    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(KeyModifiers.Win)) parts.Add("Win");
        if (Modifiers.HasFlag(KeyModifiers.Ctrl)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(KeyModifiers.Shift)) parts.Add("Maj");
        parts.Add(VirtualKey switch
        {
            VkPlus => "+",
            VkMinus => "−",
            VkEscape => "Échap",
            VkReturn => "Entrée",
            0x09 => "Tab",
            0x20 => "Espace",
            >= 0x70 and <= 0x87 => "F" + (VirtualKey - 0x70 + 1).ToString(CultureInfo.InvariantCulture),
            _ => ((char)VirtualKey).ToString(),
        });
        return string.Join('+', parts);
    }
}
