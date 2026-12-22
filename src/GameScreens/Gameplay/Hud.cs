using System.Collections.Generic;
using Core;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The parts of the kingdom screen around the kingdom, shown only while the game shows them: the
    /// year timeline, a stop with the next enemy king's reroll at its top; the decrees in play and the
    /// Pit, which the kingdom screen puts in its status and hand stops; and the speed controls, which
    /// are keys. Written before most of them could be seen (the first run's tutorial hides them), so
    /// they follow the game's code and are checked as they appear.
    /// </summary>
    internal static class Hud
    {
        private const string P = "hud";

        // ---- the year timeline (GameplayUI_PlacingView) ----

        internal static readonly object TimelineStop = "timeline";

        /// <summary>The timeline stop: the next enemy king's reroll at the top, then the year and the
        /// years ahead.</summary>
        public static void BuildTimeline(GraphBuilder b)
        {
            var view = GameplayUI.PlacingView;
            if (view == null) return;
            bool timeline = view.m_TimelineVisible && view.m_Items != null;
            bool reroll = RerollShown(view);
            if (!timeline && !reroll) return;
            b.BeginStop(TimelineStop).PushContext(Loc.T("game.timeline"));
            if (reroll) AddReroll(b, view);
            if (!timeline) { b.PopContext(); return; }
            b.AddItem(ControlId.Structural(P + ":year"), GraphNodes.Text(() => YearText(view)));
            var items = new List<GameplayUI_PlacingView_TimelineItem>();
            foreach (var item in view.m_Items)
                if (item != null && view.IsTimelineItemVisible(item)) items.Add(item);
            foreach (var item in items)
            {
                var wave = item.waveProperties;
                if (wave == null) continue;
                int index = view.m_Items.IndexOf(item);
                b.AddItem(GameUi.Id(item, P), GameUi.ItemNode(
                    () => Loc.T("timeline.item", new { year = wave.WaveNumber, name = WaveText(view, wave, title: true) }),
                    highlight: () => GameUi.Highlight(item.gameObject),
                    state: () => index < view.m_SelectedIndex ? Loc.T("timeline.past")
                        : index == view.m_SelectedIndex ? Loc.T("timeline.current") : null,
                    tooltip: () => ItemTooltip(view, item, wave)));
            }
            AddIcon(b, view.m_ChaosIcon);
            AddIcon(b, view.m_CataclysmIcon, () => BlessingPlots.Describe(BlessingPlots.PendingProphecy()));
            b.PopContext();
        }

        // A year's title or text as its popup gives them (CalendarPopup.SetWave): the Disaster year
        // shows the blessing's.
        private static string WaveText(GameplayUI_PlacingView view, Core.WaveProperties wave, bool title)
        {
            string blessing, description;
            if (wave.Type == WaveType.Disaster && view.TryGetEffectiveCataclysmText(false, out blessing, out description))
                return TextUtil.StripRichText(title ? blessing : description);
            return TextUtil.StripRichText(title ? wave.Name : wave.Description);
        }

        // The year's text, then the plots the blessing striking that year will hit. The Grace decree's
        // year has a second popup with its blessing (CalendarPopup.ShowSecondary).
        private static string ItemTooltip(GameplayUI_PlacingView view, GameplayUI_PlacingView_TimelineItem item, Core.WaveProperties wave)
        {
            var parts = new List<string> { WaveText(view, wave, title: false) };
            if (wave.Type == WaveType.Disaster) parts.Add(BlessingPlots.Describe(BlessingPlots.PendingProphecy()));
            if (item.secondaryPopupPrefab != null)
            {
                parts.Add(BlessingPlots.GraceText());
                parts.Add(BlessingPlots.Describe(BlessingPlots.PendingGrace()));
            }
            return Sentences(parts);
        }

        private static string Sentences(List<string> parts)
        {
            var kept = new List<string>();
            foreach (var part in parts)
                if (!string.IsNullOrWhiteSpace(part)) kept.Add(part);
            return kept.Count > 0 ? string.Join(" ", kept) : null;
        }

        // "YEAR 3", and "+2" beside it after years travelled back.
        private static string YearText(GameplayUI_PlacingView view)
        {
            var year = GameUi.Text(view.m_YearText);
            if (view.m_TotalYearsText != null && view.m_TotalYearsText.gameObject.activeInHierarchy)
                year += " " + GameUi.Text(view.m_TotalYearsText);
            return year;
        }

        // The chaos and blessing icons beside the timeline, with the title and text their popups show,
        // and for the blessing the plots it will strike.
        private static void AddIcon(GraphBuilder b, GameplayUI_PlacingView_TimelineItem icon, System.Func<string> more = null)
        {
            if (GameUi.Shown(icon) == null || string.IsNullOrEmpty(icon.m_Title + icon.m_Description)) return;
            bool titled = !string.IsNullOrEmpty(icon.m_Title);
            b.AddItem(GameUi.Id(icon, P), GameUi.ItemNode(
                () => TextUtil.StripRichText(titled ? icon.m_Title : icon.m_Description),
                highlight: () => GameUi.Highlight(icon.gameObject),
                tooltip: !titled && more == null ? (System.Func<string>)null
                    : () => Sentences(new List<string> { titled ? TextUtil.StripRichText(icon.m_Description) : null, more?.Invoke() })));
        }

        // ---- speed controls (GameplayUI_ChangeSpeedView) ----

        /// <summary>The speed controls, top right, as keys rather than a stop: Backquote presses Pause
        /// (which opens the pause menu, PauseGameBtn_Clicked), 1 to 3 the speeds (the game's own keys
        /// for them), and 4 the auto attack. Each press says what is now set.</summary>
        public enum SpeedKey { Pause, Normal, Fast, Fastest, Auto }

        public static void PressSpeed(SpeedKey key)
        {
            var speed = GameplayUI.Instance != null ? GameplayUI.ChangeSpeedView : null;
            if (speed == null || !speed.isActiveAndEnabled || !speed.IsActive()) return;
            GameplayUI_SpeedControlButton control;
            string label;
            switch (key)
            {
                case SpeedKey.Pause: control = speed.m_PauseGameControl; label = null; break;
                case SpeedKey.Normal: control = speed.m_NormalControl; label = "speed.normal"; break;
                case SpeedKey.Fast: control = speed.m_FastControl; label = "speed.fast"; break;
                case SpeedKey.Fastest: control = speed.m_SuperFastControl; label = "speed.super_fast"; break;
                default: control = speed.m_AutoShootControl; label = "speed.auto"; break;
            }
            if (!Shown(control) || !control.m_Button.IsInteractable())
            {
                Tts.Speak(Loc.T(label ?? "speed.pause") + ", " + Loc.T("state.disabled"), interrupt: true);
                return;
            }
            GameUi.Press(control.m_Button);
            if (label == null) return; // the pause menu says itself
            if (key == SpeedKey.Auto)
                Tts.Speak(Loc.T(label) + ", " + Loc.T(Selected(control) ? "value.on" : "value.off"), interrupt: true);
            else
                Tts.Speak(Loc.T(label), interrupt: true);
        }

        private static bool Shown(GameplayUI_SpeedControlButton control)
            => control != null && control.m_Button != null && control.m_Button.gameObject.activeInHierarchy;

        private static bool Selected(GameplayUI_SpeedControlButton control)
            => control.m_Selected != null && control.m_Selected.activeSelf;

        // ---- the next enemy king and the reroll (GameplayUI_PlacingView) ----

        // As the placing view decides to show the reroll button when the player points at the king's face.
        private static bool RerollShown(GameplayUI_PlacingView view)
        {
            var data = Wave.Data;
            var stage = GameplayUI_Tutorial.TutorialStage;
            bool tutorialAllows = !GameplayUI_Tutorial.IsPlaying || stage == GameplayUI_TutorialStage.KingReroll
                || stage == GameplayUI_TutorialStage.WaitingForPit || stage == GameplayUI_TutorialStage.WaitingForPitNextWave;
            return tutorialAllows && !data.Running && !data.WaitingToBegin && !data.WaitingToOpenUI && data.Wave >= 0
                && !Core.Entities.Portal.PlayingAnimation && GameUi.Shown(view.m_KingRerollBtn) != null
                && Wave.WaveKing != null && Wave.WaveKing.Scriptable != null;
        }

        private static void AddReroll(GraphBuilder b, GameplayUI_PlacingView view)
        {
            var button = view.m_KingRerollBtn;
            // Pointing at the king's face shows the reroll and its cost; selecting it does the same.
            b.AddItem(GameUi.Id(button, P), GameUi.ButtonNode(button,
                label: () => RerollLabel(view),
                tooltip: () => view._freeRerollText != null && view._freeRerollText.gameObject.activeInHierarchy
                    ? GameUi.Text(view._freeRerollText) : null,
                activate: () => Reroll(view))
                .WithLook(() => NineKingsAccess.Looks.Looks.King(Wave.WaveKing?.Scriptable, "face")));
        }

        private static string RerollLabel(GameplayUI_PlacingView view)
            => DecisionViews.RerollLabel(Loc.T("hud.reroll_king", new { king = Wave.WaveKing.Scriptable.name }), view._rerollText);

        // The king the reroll was pressed on, until the game has swapped it (RerollKing runs as a
        // routine), and when to stop waiting.
        private static KingAffection _rerolledFrom;
        private static float _rerollUntil = -1f;

        // As KingFaceRerollBtn_Click: too little gold only plays a sound, so say so.
        private static void Reroll(GameplayUI_PlacingView view)
        {
            if (Wave.Data.Currency < view.NextRollCost)
            {
                Tts.Speak(Loc.T("shop.not_enough_gold"), interrupt: true);
                return;
            }
            _rerolledFrom = Wave.WaveKing;
            _rerollUntil = UnityEngine.Time.unscaledTime + 3f;
            GameUi.Press(view.m_KingRerollBtn);
        }

        /// <summary>Says the new next enemy once a reroll has swapped it.</summary>
        public static void Tick()
        {
            if (_rerollUntil < 0f) return;
            var view = GameplayUI.PlacingView;
            if (view == null || UnityEngine.Time.unscaledTime > _rerollUntil) { _rerollUntil = -1f; return; }
            if (Wave.WaveKing == _rerolledFrom || Wave.WaveKing == null || Wave.WaveKing.Scriptable == null) return;
            _rerollUntil = -1f;
            Tts.Speak(RerollLabel(view), interrupt: true);
        }

        // ---- policies in play (GameplayUI_PolicyShowcase) ----

        /// <summary>The decrees in play, as a group at the end of the status stop.</summary>
        public static void BuildPolicies(GraphBuilder b)
        {
            var showcase = GameplayUI.PolicyShowcase;
            if (showcase == null || !showcase.m_IsVisible || showcase.m_Policies == null || showcase.m_Policies.Count == 0) return;
            b.PushContext(LocalizationManager.GetTermTranslation("UI_Decrees"));
            var policies = showcase.m_Policies;
            for (int i = 0; i < policies.Count; i++)
            {
                var preview = policies[i];
                if (preview == null || preview.Policy == null) continue;
                var policy = preview.Policy;
                b.AddItem(GameUi.Id(preview, P), GameUi.ItemNode(() => policy.ItemName,
                    highlight: () => GameUi.Highlight(preview.gameObject),
                    details: () =>
                    {
                        var result = policy.GetDescriptionResult();
                        NineKingsAccess.Screens.DetailsScreen.Open(policy.ItemName,
                            TextUtil.StripRichText(result.Description), CardReader.Mentions(result));
                    },
                    state: () => preview.Quantity > 1 ? GameUi.Text(preview.m_QuantityText) : null,
                    tooltip: () => TextUtil.StripRichText(policy.GetDescription()),
                    position: GraphNodes.Position(i + 1, policies.Count),
                    look: () => NineKingsAccess.Looks.Looks.Decree(policy)));
            }
            b.PopContext();
        }

        // ---- the Pit (ThePit), where cards are thrown for gold ----

        public static ThePit Pit()
        {
            var pit = ThePit.Instance;
            return pit != null && pit.isActiveAndEnabled && pit.m_EnableAnimationFinished ? pit : null;
        }

        public static UnityEngine.Vector3 PitCenter(ThePit pit) => pit.m_Renderer.bounds.center;

        public static ControlId PitId(ThePit pit) => GameUi.Id(pit, P);

        public static void BuildPit(GraphBuilder b, System.Action onActivate)
        {
            var pit = Pit();
            if (pit == null) return;
            b.AddItem(PitId(pit), GameUi.ItemNode(() => GameUi.Text(pit.m_DiscardCardsPopupTitle),
                highlight: () => CardDrag.PointAt(PitCenter(pit)),
                activate: onActivate,
                state: () =>
                {
                    var view = CardDrag.View();
                    return view != null && view.IsDragging && !pit.CanPlace() ? Loc.T("drag.cant_place") : null;
                },
                tooltip: () => GameUi.Text(pit.m_DiscardCardsPopupDescription)));
        }
    }
}
