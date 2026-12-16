using System.Collections.Generic;
using AfterGameInterface;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AfterGamePage = Core.UI.UISubController<AfterGameInterface.AfterGameUI>;

namespace NineKingsAccess.GameScreens.AfterGame
{
    /// <summary>
    /// The pages after a run's stats (the AfterGame scene, AfterGameUI), shown one at a time: game over,
    /// the king's level bar filling, a king, difficulty, perk, quest mode or multiplayer unlocked, the
    /// endless message, and last the choice of what next (Quick Restart, King Selection, Perk screen,
    /// Main Menu). Some move on by themselves once their animation ends; the others wait for a button.
    /// Each page's text is read when it appears, and focus moves to its buttons. First stop: the page's
    /// lines. Second stop: the page's own buttons, then the ones the scene shows under every page
    /// (Next, Continue playing, Main Menu, King Selection).
    /// </summary>
    public sealed class AfterGameScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "aftergame";
        private static readonly GameUi.SceneLookup<AfterGameUI> _ui = new GameUi.SceneLookup<AfterGameUI>();

        private int _page;          // the page last read (its instance id), 0 for none
        private bool _hadButtons;

        // The texts outside buttons and the buttons of the page on screen.
        private static readonly GameUi.ChildrenLookup<TMP_Text> Texts =
            new GameUi.ChildrenLookup<TMP_Text>(t => t.GetComponentInParent<Button>(true) == null);
        private static readonly GameUi.ChildrenLookup<Button> PageButtons = new GameUi.ChildrenLookup<Button>();

        // Each text's lines, split once per change of its text rather than every frame.
        private readonly Dictionary<TMP_Text, KeyValuePair<string, string[]>> _lines =
            new Dictionary<TMP_Text, KeyValuePair<string, string[]>>();

        public override string Key => "game.after_game";
        public override int Layer => Layers.Panel;

        private static AfterGameUI Ui()
        {
            var ui = _ui.Get();
            return ui != null && ui.isActiveAndEnabled && AfterGameUI.OnScreen ? ui : null;
        }

        // The page on screen: the one the scene is at, else any shown.
        private static AfterGamePage Page(AfterGameUI ui)
        {
            var pages = ui.m_SubControllers;
            if (pages == null) return null;
            int i = ui.m_Index;
            if (i >= 0 && i < pages.Length && pages[i] != null && pages[i].gameObject.activeInHierarchy) return pages[i];
            foreach (var page in pages)
                if (page != null && page.gameObject.activeInHierarchy) return page;
            return null;
        }

        public override bool IsActive()
        {
            var ui = Ui();
            return ui != null && Page(ui) != null;
        }

        public override void OnPop()
        {
            _page = 0;
            _hadButtons = false;
            _lines.Clear();
        }

        public override void OnUpdate()
        {
            var ui = Ui();
            var page = ui != null ? Page(ui) : null;
            if (page == null) return;
            bool hasButtons = Buttons(ui, page).Count > 0;
            if (page.GetInstanceID() != _page)
            {
                _page = page.GetInstanceID();
                foreach (var line in Lines(page)) Tts.Speak(line);
                if (hasButtons) NineKingsAccess.UI.Navigation.FocusStop("buttons");
            }
            else if (hasButtons && !_hadButtons) NineKingsAccess.UI.Navigation.FocusStop("buttons");
            _hadButtons = hasButtons;
        }

        public override void Build(GraphBuilder b)
        {
            var ui = Ui();
            var page = ui != null ? Page(ui) : null;
            if (page == null) return;

            b.BeginStop("text");
            int n = 0;
            foreach (var line in Lines(page))
            {
                var text = line;
                b.AddItem(ControlId.Structural(P + ":" + page.GetInstanceID() + ":" + n++), GraphNodes.Text(() => text));
            }

            var buttons = Buttons(ui, page);
            if (buttons.Count == 0) return;
            b.BeginStop("buttons");
            for (int i = 0; i < buttons.Count; i++)
                b.AddItem(GameUi.Id(buttons[i], P), GameUi.ButtonNode(buttons[i], position: GraphNodes.Position(i + 1, buttons.Count)));
        }

        // The page's shown text outside its buttons, line by line, each once (the level bar draws its
        // "Level 3" twice, over and under the fill).
        private List<string> Lines(AfterGamePage page)
        {
            var lines = new List<string>();
            var seen = new HashSet<string>();
            foreach (var text in Texts.Shown(page))
            {
                foreach (var line in Split(text))
                    if (seen.Add(line)) lines.Add(line);
            }
            return lines;
        }

        private string[] Split(TMP_Text text)
        {
            var raw = text.text ?? "";
            KeyValuePair<string, string[]> cached;
            if (_lines.TryGetValue(text, out cached) && cached.Key == raw) return cached.Value;
            var lines = new List<string>();
            foreach (var part in raw.Split('\n'))
            {
                var line = TextUtil.StripRichText(part);
                if (!string.IsNullOrWhiteSpace(line)) lines.Add(line.Trim());
            }
            var result = lines.ToArray();
            _lines[text] = new KeyValuePair<string, string[]>(raw, result);
            return result;
        }

        // The page's buttons, then the scene's own that are shown.
        private static List<Button> Buttons(AfterGameUI ui, AfterGamePage page)
        {
            var buttons = new List<Button>();
            foreach (var button in PageButtons.Shown(page))
                if (!string.IsNullOrWhiteSpace(GameUi.Label(button))) buttons.Add(button);
            foreach (var button in new[] { ui.m_ContinueBtn, ui.m_EndlessBtn, ui.m_KingSelectionBtn, ui.m_BackToMenuBtn, ui.m_QuickRestartBtn })
                if (GameUi.Shown(button) != null && !buttons.Contains(button)) buttons.Add(button);
            return buttons;
        }
    }
}
