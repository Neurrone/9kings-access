using System;
using System.Collections.Generic;
using KingSelectionUI;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UserInterface;

namespace NineKingsAccess.GameScreens.KingSelect
{
    /// <summary>
    /// The Joker's run conditions (KingSelection_JokerConditions), opened from the Joker's page and
    /// named by its title ("Conditions"). The page is not tabbed, so its sections are a tree: Run (the
    /// difficulty, gold, re-rolls and lives), Events (the Expansion Tower and the events switched on or
    /// off), Kings (each king at peace, at war or banished) and Decrees (whose decrees can be offered),
    /// each group named by its on-screen title. Every row reads its on-screen label and value; Left and
    /// Right step the difficulty, the sliders and the choices through the game's own arrows and
    /// sliders, and Enter flips a switch. Focusing a row selects it, which scrolls the page to it as
    /// the game's own cursor does. The second stop is the bottom buttons (Apply and Restore). Escape
    /// applies and goes back to the Joker's page, as the game's does.
    /// </summary>
    public sealed class JokerConditionsScreen : PanelScreen<KingSelection_JokerConditions>
    {
        private const string P = "jokerconditions";

        public override string Key => "game.joker_conditions";

        protected override KingSelection_JokerConditions Find()
        {
            var ks = KingSelectScreens.Controller();
            return ks != null && !ks.introductionPending ? ks.JokerConditions : null;
        }

        protected override Button BackButton(KingSelection_JokerConditions panel) => panel.m_BackButton;

        public override string ScreenName
        {
            get
            {
                var panel = Panel();
                return panel != null ? GameUi.Text(panel.m_ScreenTitle) : null;
            }
        }

        public override void Build(GraphBuilder b)
        {
            var c = Panel();
            if (c == null) return;

            b.BeginStop("conditions");
            Group(b, c.m_RunTitle, () =>
            {
                if (Shown(c.m_DifficultyText))
                    b.AddItem(ControlId.Structural(P + ":difficulty"), DifficultyNode(c));
                AddPresetSlider(b, c.m_GoldSlider, c.m_GoldLabel);
                AddPresetSlider(b, c.m_RerollsSlider, c.m_RerollsLabel);
                if (Shown(c.m_LivesSlider))
                    b.AddItem(GameUi.Id(c.m_LivesSlider, P), Stepper(() => GameUi.Text(c.m_LivesLabel),
                        () => GameUi.Text(c.m_LivesValue), c.m_LivesSlider.gameObject,
                        sign => Step(c.m_LivesSlider, sign)));
            });
            Group(b, c.m_SystemsTitle, () =>
            {
                AddSelector(b, c.m_ExpansionTowerModeSelector, c.m_ExpansionTowerLabel);
                AddToggle(b, c.m_DiplomacyToggle, c.m_DiplomacyLabel);
                AddToggle(b, c.m_BlessingToggle, c.m_BlessingLabel);
                AddToggle(b, c.m_MerchantToggle, c.m_MerchantLabel);
                AddToggle(b, c.m_RainbowEventsToggle, c.m_RainbowEventsLabel);
                AddToggle(b, c.m_ChaosEventsToggle, c.m_ChaosEventsLabel);
            });
            Group(b, c.m_KingsTitle, () =>
            {
                foreach (var selector in c.m_KingSelectors) AddSelector(b, selector, selector != null ? selector.m_Label : null);
            });
            Group(b, c.m_DecreesTitle, () =>
            {
                foreach (var toggle in c.m_DecreeToggles) AddToggle(b, toggle, toggle != null ? toggle.label : null);
            });

            b.BeginStop("buttons");
            var buttons = new List<Button>();
            if (GameUi.Shown(c.m_BackButton) != null) buttons.Add(c.m_BackButton);
            if (GameUi.Shown(c.m_RestoreButton) != null) buttons.Add(c.m_RestoreButton);
            for (int i = 0; i < buttons.Count; i++)
                b.AddItem(GameUi.Id(buttons[i], P), GameUi.ButtonNode(buttons[i], position: GraphNodes.Position(i + 1, buttons.Count)));
        }

        private static bool Shown(Component c) => c != null && c.gameObject.activeInHierarchy;

        // A section: a group named by its title, holding its rows.
        private static void Group(GraphBuilder b, TMP_Text title, Action rows)
        {
            if (!Shown(title)) return;
            b.BeginGroup(GameUi.Id(title, P), GraphNodes.Group(() => GameUi.Text(title)));
            rows();
            b.EndGroup();
        }

        // A row stepped with Left and Right: its label, then its value as the page shows it.
        private static NodeVtable Stepper(Func<string> label, Func<string> value, GameObject select, Action<int> step)
            => new NodeVtable
            {
                ControlType = ControlTypes.Slider,
                Announcements = new List<NodeAnnouncement>
                {
                    GraphNodes.LabelPart(label),
                    new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
                },
                StateText = value,
                OnFocus = () => GameUi.Highlight(select),
                OnAdjust = (sign, large) => step(sign),
            };

        // A slider moved one step through its own value, so its listeners apply it.
        private static void Step(Slider slider, int sign)
        {
            if (!slider.IsInteractable()) return;
            slider.value = Mathf.Clamp(slider.value + sign, slider.minValue, slider.maxValue);
        }

        // Gold and re-rolls: sliders over a list of amounts, read as the amount the page shows.
        private static void AddPresetSlider(GraphBuilder b, GPresetSlider slider, TMP_Text label)
        {
            if (!Shown(slider)) return;
            b.AddItem(GameUi.Id(slider, P), Stepper(() => GameUi.Text(label), () => GameUi.Text(slider.m_ValueText),
                slider.gameObject, sign => Step(slider, sign)));
        }

        // A choice with arrows either side (the Expansion Tower, each king), stepped through its arrows.
        private static void AddSelector(GraphBuilder b, GArrowSelector selector, TMP_Text label)
        {
            if (!Shown(selector)) return;
            b.AddItem(GameUi.Id(selector, P), Stepper(() => GameUi.Text(label), () => GameUi.Text(selector.m_ValueText),
                selector.NavigationTarget.gameObject,
                sign => GameUi.Press(sign < 0 ? selector.m_DecreaseButton : selector.m_IncreaseButton)));
        }

        private static void AddToggle(GraphBuilder b, Toggle toggle, TMP_Text label)
        {
            if (!Shown(toggle)) return;
            b.AddItem(GameUi.Id(toggle, P), GameUi.ToggleNode(toggle, () => GameUi.Text(label)));
        }

        // The difficulty, as on a king's page: its name, "won" when the Joker has won at it or higher (the
        // stamp), stepped by the arrows, which hide at either end.
        private static NodeVtable DifficultyNode(KingSelection_JokerConditions c)
            => Stepper(() => GameUi.Text(c.m_DifficultyLabel),
                () =>
                {
                    var name = GameUi.Text(c.m_DifficultyText);
                    return c.m_CompletedDifficultyStamp.gameObject.activeSelf ? name + ", " + Loc.T("kings.difficulty_won") : name;
                },
                c.GetDifficultyNavigationTarget().gameObject,
                sign => GameUi.Press(sign < 0 ? c.m_DifficultyDecreaseButton : c.m_DifficultyIncreaseButton));
    }
}
