using System;
using System.Collections.Generic;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens
{
    /// <summary>
    /// A game panel that is text plus buttons (Credits, Bug Report). The first stop is every shown text
    /// outside a button, in on-screen order, one line per item; a wholly underlined line is a heading
    /// and starts a Ctrl+arrow region (the credits' sections). The second stop is the buttons. The screen
    /// is named by the panel's title text when it has one. Escape presses the panel's back button.
    /// </summary>
    public sealed class TextPanelScreen<TPanel> : PanelScreen<TPanel> where TPanel : Component
    {
        private struct Line
        {
            public string Text;
            public bool Heading;
        }

        private readonly string _key;
        private readonly Func<TPanel> _find;
        private readonly Func<TPanel, Button> _back;
        private readonly Func<TPanel, TMP_Text> _title;

        // Each text's lines, split once per change of its text rather than every frame.
        private readonly Dictionary<TMP_Text, KeyValuePair<string, List<Line>>> _lines =
            new Dictionary<TMP_Text, KeyValuePair<string, List<Line>>>();

        public TextPanelScreen(string key, Func<TPanel> find, Func<TPanel, Button> back, Func<TPanel, TMP_Text> title = null)
        {
            _key = key;
            _find = find;
            _back = back;
            _title = title;
        }

        public override string Key => _key;
        protected override TPanel Find() => _find();
        protected override Button BackButton(TPanel panel) => _back(panel);

        public override string ScreenName
        {
            get
            {
                var panel = Panel();
                return panel != null && _title != null ? GameUi.Text(_title(panel)) : null;
            }
        }

        // The panel's texts outside its buttons, and its buttons.
        private readonly GameUi.ChildrenLookup<TMP_Text> _texts =
            new GameUi.ChildrenLookup<TMP_Text>(t => t.GetComponentInParent<Button>(true) == null);
        private readonly GameUi.ChildrenLookup<Button> _buttons = new GameUi.ChildrenLookup<Button>();

        public override void OnPop() => _lines.Clear();

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            var title = _title != null ? _title(panel) : null;

            b.BeginStop("text");
            foreach (var text in _texts.Shown(panel))
            {
                if (text == title) continue;
                var lines = LinesOf(text);
                for (int i = 0; i < lines.Count; i++)
                {
                    var line = lines[i].Text;
                    var id = ControlId.Structural(_key + ":" + text.GetInstanceID() + ":" + i);
                    if (lines[i].Heading)
                    {
                        b.SetRegion(id);
                        b.AddItem(id, GraphNodes.Heading(() => line));
                    }
                    else b.AddItem(id, GraphNodes.Text(() => line));
                }
            }

            b.BeginStop("buttons");
            var buttons = _buttons.Shown(panel);
            for (int i = 0; i < buttons.Count; i++)
                b.AddItem(GameUi.Id(buttons[i], _key), GameUi.ButtonNode(buttons[i], position: GraphNodes.Position(i + 1, buttons.Count)));
        }

        private List<Line> LinesOf(TMP_Text text)
        {
            var raw = text.text ?? "";
            KeyValuePair<string, List<Line>> cached;
            if (_lines.TryGetValue(text, out cached) && cached.Key == raw) return cached.Value;
            var lines = new List<Line>();
            foreach (var part in raw.Split('\n'))
            {
                var line = TextUtil.StripRichText(part);
                if (string.IsNullOrWhiteSpace(line)) continue;
                var trimmed = part.Trim();
                lines.Add(new Line { Text = line, Heading = trimmed.StartsWith("<u>") && trimmed.EndsWith("</u>") });
            }
            _lines[text] = new KeyValuePair<string, List<Line>>(raw, lines);
            return lines;
        }
    }
}
