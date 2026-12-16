using System.Collections.Generic;
using I2.Loc;
using KingSelectionUI;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.KingSelect
{
    /// <summary>
    /// A king's page (KingSelection_KingPreview), named by the king. Stops, in the order the page
    /// reads: Play, the difficulty (Left and Right press the game's lower and higher arrows) and Perks,
    /// where focus starts on Play as in the game; the king's level and lore; the king's nine cards,
    /// where focus previews a card large as selecting it does and Enter or Space presses it and opens
    /// its page with the stats it shows; the previous and next king arrows and Back. Escape goes back
    /// to the carousel, as the game's Escape does.
    ///
    /// The perk warning (Play with perks unlocked but none equipped) replaces the page while open,
    /// read from its question. The
    /// difficulty tutorial (after the first win) is read when it appears (TutorialPopups), and is the
    /// first line while it shows; the game locks the page until it goes.
    /// </summary>
    public sealed class KingPreviewScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "kingpreview";
        private bool _warningShown;

        public override string Key => "game.king_preview";
        public override int Layer => NineKingsAccess.Screens.Layers.Panel;

        public override bool IsActive() => Preview() != null;

        internal static KingSelection_KingPreview Preview()
        {
            var ks = KingSelectScreens.Controller();
            if (ks == null || ks.introductionPending) return null;
            var preview = ks.KingPreview;
            return preview != null && preview.isActiveAndEnabled && preview.m_SelectedKing != null ? preview : null;
        }

        public override string ScreenName
        {
            get
            {
                var preview = Preview();
                return preview != null ? GameUi.Text(preview.m_KingNameText) : null;
            }
        }

        public override string Scene
        {
            get
            {
                var preview = Preview();
                return preview != null ? NineKingsAccess.Looks.Looks.King(preview.m_SelectedKing, "backdrop") : null;
            }
        }

        private static bool WarningShown(KingSelection_KingPreview preview)
            => preview._perkWarningPanel != null && preview._perkWarningPanel.gameObject.activeInHierarchy;

        private static bool TutorialShown(KingSelection_KingPreview preview)
            => preview.m_DifficultyTutorial != null && preview.m_DifficultyTutorial.gameObject.activeInHierarchy;

        private static string TutorialText(KingSelection_KingPreview preview)
            => GameUi.Text(preview.m_DifficultyTutorial.m_DialogPopup.m_Text);

        public override void Build(GraphBuilder b)
        {
            var preview = Preview();
            if (preview == null) return;

            if (WarningShown(preview))
            {
                BuildWarning(b, preview);
                return;
            }

            var buttons = preview.m_Buttons;
            var difficulty = preview.m_DifficultyPanel;

            b.BeginStop("actions");
            if (TutorialShown(preview))
                b.AddItem(ControlId.Structural(P + ":tutorial"), GraphNodes.Text(() => TutorialText(preview)));
            var play = buttons.PlayBtn;
            b.AddItem(GameUi.Id(play, P), GameUi.ButtonNode(play));
            b.AddItem(ControlId.Structural(P + ":difficulty"), DifficultyNode(preview, difficulty));
            if (GameUi.Shown(buttons.PerksBtn) != null)
                b.AddItem(GameUi.Id(buttons.PerksBtn, P), GameUi.ButtonNode(buttons.PerksBtn));
            b.SetStart(GameUi.Id(play, P));

            b.BeginStop("king");
            var bar = preview.m_ExperienceBar;
            b.AddItem(ControlId.Structural(P + ":level"), GraphNodes.Text(() => GameUi.Text(bar.m_ForegroundText))
                .With(new NodeAnnouncement(() => Loc.T("kings.level_progress",
                    new { percent = UnityEngine.Mathf.RoundToInt(bar.m_Slider.value * 100f) }),
                    kind: AnnouncementKinds.Value))
                .WithLook(() => NineKingsAccess.Looks.Looks.King(preview.m_SelectedKing, "card")));
            var lore = preview.m_KingLoreCard;
            if (lore != null && lore.m_HasLore)
            {
                var loreNode = GameUi.ItemNode(() => GameUi.Text(lore.m_LoreText),
                    highlight: () => GameUi.Highlight(lore.gameObject),
                    details: () => NineKingsAccess.Screens.DetailsScreen.Open(GameUi.Text(preview.m_KingNameText),
                        GameUi.Text(lore.m_LoreText)))
                    .WithLook(() => NineKingsAccess.Looks.Looks.King(preview.m_SelectedKing, "card"));
                b.AddItem(GameUi.Id(lore, P), loreNode);
            }

            b.BeginStop("cards").PushContext(Loc.T("kings.cards"));
            var cards = new List<Cards.CardPreview>();
            foreach (var mini in preview.m_MiniCards)
                if (mini != null && mini.Card != null) cards.Add(mini);
            for (int i = 0; i < cards.Count; i++)
            {
                var mini = cards[i];
                // Focusing a card shows it large beside the cards, with its type icon and description.
                b.AddItem(GameUi.Id(mini, P), GameUi.ItemNode(() => mini.Card.ItemName,
                    highlight: () => GameUi.Highlight(mini.gameObject),
                    details: () => OpenCard(preview, mini),
                    state: () => LocalizationManager.GetTermTranslation(mini.Card.GetTypeLocalizationKey()),
                    tooltip: () => TextUtil.StripRichText(mini.Card.GetDescription()),
                    position: GraphNodes.Position(i + 1, cards.Count),
                    look: () => NineKingsAccess.Looks.Looks.Card(mini.Card)));
            }
            b.PopContext();

            b.BeginStop("nav");
            AddArrow(b, preview, preview.m_LeftArrowButton, "kings.previous");
            AddArrow(b, preview, preview.m_RightArrowButton, "kings.next");
            b.AddItem(GameUi.Id(buttons.BackBtn, P), GameUi.ButtonNode(buttons.BackBtn));
        }

        // The war level, as the game shows it: "DIFFICULTY:" over the level's name, with a stamp when the
        // king has won at it. Left and Right press the game's arrows, which are hidden at either end.
        private static NodeVtable DifficultyNode(KingSelection_KingPreview preview, KingSelection_KingPreview.DifficultyPanel panel)
        {
            System.Func<string> label = () => GameUi.Text(panel.m_TitleText)?.TrimEnd(':', ' ');
            System.Func<string> value = () =>
            {
                var name = GameUi.Text(panel.m_DifficultyText);
                return panel._difficultyCompletedStamp.gameObject.activeSelf ? name + ", " + Loc.T("kings.difficulty_won") : name;
            };
            return new NodeVtable
            {
                ControlType = ControlTypes.Slider,
                Announcements = new List<NodeAnnouncement>
                {
                    GraphNodes.LabelPart(label),
                    new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
                },
                StateText = value,
                OnFocus = () =>
                {
                    if (GameUi.Shown(panel.m_IncreaseBtn) != null) GameUi.Highlight(panel.m_IncreaseBtn.gameObject);
                    else if (GameUi.Shown(panel.m_DecreaseBtn) != null) GameUi.Highlight(panel.m_DecreaseBtn.gameObject);
                },
                OnAdjust = (sign, large) => GameUi.Press(sign < 0 ? panel.m_DecreaseBtn : panel.m_IncreaseBtn),
            };
        }

        // The arrows beside the page turn to the previous or next unlocked king; the page is then that
        // king's, so its name is spoken.
        private static void AddArrow(GraphBuilder b, KingSelection_KingPreview preview, Button arrow, string labelKey)
        {
            if (GameUi.Shown(arrow) == null) return;
            // The game steps to the next unlocked king, wrapping round, so with one king unlocked it
            // reopens the same one. The name is spoken either way.
            b.AddItem(GameUi.Id(arrow, P), GameUi.ButtonNode(arrow, () => Loc.T(labelKey), activate: () =>
            {
                GameUi.Press(arrow);
                Tts.Speak(GameUi.Text(preview.m_KingNameText), interrupt: true);
            }));
        }

        // Pressing a card in the game shows its stats beside the large card.
        private static void OpenCard(KingSelection_KingPreview preview, Cards.CardPreview mini)
        {
            GameUi.Submit(mini.gameObject);
            CardReader.OpenCard(mini.Card, preview.m_CardPopup);
        }

        private static readonly ControlId WarningText = ControlId.Structural(P + ":warning:text");

        // The warning's title heads it; its question is where focus lands when it opens (OnUpdate),
        // so both are read, then its buttons.
        private static void BuildWarning(GraphBuilder b, KingSelection_KingPreview preview)
        {
            b.BeginStop("warning").PushContext(GameUi.Text(preview._perkWarningTitle))
                .AddItem(WarningText, GraphNodes.Text(() => GameUi.Text(preview._perkWarningDescription)))
                .AddItem(GameUi.Id(preview._perkWarningPerkBtn, P), GameUi.ButtonNode(preview._perkWarningPerkBtn))
                .AddItem(GameUi.Id(preview._perkWarningPlayBtn, P), GameUi.ButtonNode(preview._perkWarningPlayBtn))
                .PopContext();
        }

        public override void OnPush() => _warningShown = false;

        public override void OnUpdate()
        {
            var preview = Preview();
            if (preview == null) return;
            bool shown = WarningShown(preview);
            if (shown && !_warningShown) NineKingsAccess.UI.Navigation.FocusNode(WarningText);
            _warningShown = shown;
        }

        public override bool OnBack()
        {
            var preview = Preview();
            if (preview == null || preview.m_StartingGame) return false;
            preview.Controller.ShowPreviewTimeline.Stop();
            preview.OnBack();
            return true;
        }
    }
}
