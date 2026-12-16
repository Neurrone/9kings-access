using System.Collections.Generic;
using NineKingsAccess.Input;
using NineKingsAccess.UI;
using UnityEngine;

namespace NineKingsAccess.Screens
{
    /// <summary>
    /// Shift+Slash: a page listing the keys that do something on the current screen, one line each
    /// ("Shift+F2: Describe background"), the screen's own keys first, then navigation, then the keys
    /// that work everywhere. A key is listed when its category is live, its chord isn't shadowed, and
    /// it applies where focus is now (Space only on something with details, G only with a grid).
    /// Keys sharing a <see cref="InputAction.ListGroup"/> share a line ("Arrow keys: Move").
    /// Escape closes the page.
    /// </summary>
    public static class KeyList
    {
        private static Screen _open;

        private sealed class Line
        {
            public string Group;
            public string Action;
            public readonly List<InputBinding> Keys = new List<InputBinding>();
        }

        public static void Open()
        {
            if (_open != null && ReferenceEquals(ScreenManager.Current, _open)) return;
            _open = DetailsScreen.Open(Loc.T("keys.title"), string.Join("\n", Lines()));
        }

        /// <summary>The list's lines for the current screen.</summary>
        public static List<string> Lines()
        {
            var lines = new List<Line>();
            foreach (var entry in InputManager.LiveBindings())
            {
                var action = entry.Key;
                if (action.Key == "ui.keys" || !action.Available) continue;
                if (action.Category == InputCategory.UI && !Navigation.Applies(action)) continue;
                Line line = null;
                if (action.ListGroup != null)
                    foreach (var l in lines)
                        if (l.Group == action.ListGroup) { line = l; break; }
                if (line == null)
                {
                    line = new Line
                    {
                        Group = action.ListGroup,
                        Action = action.ListGroup != null ? Loc.T("keys.group." + action.ListGroup) : action.DisplayLabel,
                    };
                    lines.Add(line);
                }
                line.Keys.AddRange(entry.Value);
            }
            var text = new List<string>();
            foreach (var line in lines)
                text.Add(Loc.T("keys.line", new { keys = KeysText(line.Keys), action = line.Action }));
            return text;
        }

        // The four bare arrows are "Arrow keys"; anything else is its keys' names.
        private static string KeysText(List<InputBinding> keys)
        {
            if (keys.Count == 4)
            {
                var arrows = new HashSet<KeyCode> { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow };
                foreach (var b in keys)
                    if (b is KeyboardBinding k && !k.Ctrl && !k.Shift && !k.Alt && !k.Cmd) arrows.Remove(k.Key);
                if (arrows.Count == 0) return Loc.T("key.arrows");
            }
            var names = new List<string>();
            foreach (var b in keys) names.Add(b.DisplayName);
            return string.Join(", ", names);
        }
    }
}
