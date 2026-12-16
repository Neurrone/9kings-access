using System.Text;
using NineKingsAccess.Localization;
using UnityEngine;

namespace NineKingsAccess.Input
{
    /// <summary>
    /// Spoken names of keys and chords ("Shift+F2", "Up Arrow", "1"): "key.&lt;KeyCode&gt;" in the ui
    /// table, else the number of a number key, else the key's code split into words (a key the player
    /// rebound to that has no entry).
    /// </summary>
    public static class KeyNames
    {
        public static string Name(KeyCode key)
        {
            var named = LocalizationManager.CurrentOnly("ui", "key." + key);
            if (named != null) return named;
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return ((int)(key - KeyCode.Alpha0)).ToString();
            return Words(key.ToString());
        }

        /// <summary>A chord: its modifiers, then the key, joined by "+".</summary>
        public static string Chord(KeyCode key, bool ctrl, bool shift, bool alt, bool cmd)
        {
            var sb = new StringBuilder();
            if (ctrl) sb.Append(Modifier("ctrl", "Ctrl")).Append('+');
            if (shift) sb.Append(Modifier("shift", "Shift")).Append('+');
            if (alt) sb.Append(MacNative.IsMac ? Modifier("option", "Option") : Modifier("alt", "Alt")).Append('+');
            if (cmd) sb.Append(Modifier("cmd", "Cmd")).Append('+');
            return sb.Append(Name(key)).ToString();
        }

        private static string Modifier(string id, string fallback)
            => LocalizationManager.CurrentOnly("ui", "key.mod." + id) ?? fallback;

        // "LeftBracket" -> "Left Bracket", "Keypad5" -> "Keypad 5", "F2" stays.
        private static string Words(string code)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < code.Length; i++)
            {
                char c = code[i];
                if (i > 0 && (char.IsUpper(c) || (char.IsDigit(c) && i > 1 && !char.IsDigit(code[i - 1])))) sb.Append(' ');
                sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
