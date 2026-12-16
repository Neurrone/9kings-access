using System;
using System.Collections.Generic;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens
{
    /// <summary>
    /// A game yes/no question panel: the question is the screen name and the first line, then the
    /// panel's buttons in on-screen order. Focus starts on the cancel button (No, the safe answer, which
    /// the game selects too), and Escape presses it, as the game's Back does.
    /// </summary>
    public sealed class ConfirmScreen<TPanel> : PanelScreen<TPanel> where TPanel : Component
    {
        private readonly string _key;
        private readonly Func<TPanel> _find;
        private readonly Func<TPanel, TMP_Text> _question;
        private readonly Func<TPanel, Button> _cancel;
        private readonly GameUi.ChildrenLookup<Button> _buttons = new GameUi.ChildrenLookup<Button>();

        public ConfirmScreen(string key, Func<TPanel> find, Func<TPanel, TMP_Text> question, Func<TPanel, Button> cancel)
        {
            _key = key;
            _find = find;
            _question = question;
            _cancel = cancel;
        }

        public override string Key => _key;
        public override int Layer => Layers.Modal;
        protected override TPanel Find() => _find();
        protected override Button BackButton(TPanel panel) => _cancel(panel);

        public override string ScreenName => Question(Panel());

        private string Question(TPanel panel) => panel != null ? GameUi.Text(_question(panel)) : null;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            b.BeginStop("confirm");
            b.AddItem(ControlId.Structural(_key + ":question"), GraphNodes.Text(() => Question(Panel())));
            var buttons = _buttons.Shown(panel);
            foreach (var button in buttons) b.AddItem(GameUi.Id(button, _key), GameUi.ButtonNode(button));
            var cancel = _cancel(panel);
            if (cancel != null && buttons.Contains(cancel)) b.SetStart(GameUi.Id(cancel, _key));
        }
    }
}
