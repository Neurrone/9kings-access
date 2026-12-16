using System.Collections.Generic;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The end of a run (GameplayUI_EndUI). It shows one of its pages at a time, each a screen here:
    /// the result ("Your kingdom has thrived!", "has perished...", the year 99 win, or a quest's
    /// result) with "Press any button continue"; after a win, "What is next, my liege?" with Continue
    /// playing and Start another run; the endless warning; and, once, the panel for beating the King
    /// difficulty. Then the stats (<see cref="RunStatsScreen"/>).
    /// </summary>
    internal static class RunEndScreens
    {
        internal static GameplayUI_EndUI EndUI()
            => GameplayUI.Instance != null ? GameUi.Shown(GameUi.Sub<GameplayUI, GameplayUI_EndUI>(GameplayUI.Instance)) : null;

        private static RectTransform Page(GameObject page) => page != null ? page.transform.As<RectTransform>() : null;

        public static void Register()
        {
            ScreenManager.Register(new RunResultScreen());
            ScreenManager.Register(new TextPanelScreen<RectTransform>("game.run_end.next",
                () => { var ui = EndUI(); return ui != null ? Page(ui.winContinuePanel) : null; },
                p => null, p => EndUI()?._whatIsNextTitle));
            ScreenManager.Register(new TextPanelScreen<RectTransform>("game.run_end.endless_warning",
                () => { var ui = EndUI(); return ui != null ? Page(ui.endlessWarningPanel) : null; },
                p => EndUI()?._endlessWarningNoBtn, p => EndUI()?._endlessWarningTitle));
            ScreenManager.Register(new TextPanelScreen<RectTransform>("game.run_end.beat_king",
                () => EndUI()?._beatKingHolder, p => null));
            ScreenManager.Register(new RunStatsScreen());
        }
    }

    /// <summary>
    /// The run's result page: its title is the screen name, followed by the game's "Press any button
    /// continue". The game goes on at any key (GameplayUI_EndUI reads Core.Input.AnyKeyDown), so the
    /// game sees keys here, and everything is read on arrival.
    /// </summary>
    public sealed class RunResultScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "run_end.result";

        public override string Key => "game.run_end.result";
        public override int Layer => Layers.Panel;
        public override bool GameReadsAnyKey => true;
        public override bool StartUnfocused => true;

        // The shown result page's title and continue prompt.
        private static bool Result(out TMP_Text title, out TMP_Text prompt)
        {
            title = prompt = null;
            var ui = RunEndScreens.EndUI();
            if (ui == null) return false;
            if (Active(ui.winPanel)) { title = ui.winTitleTxt; prompt = ui.winClickToContinueTxt; }
            else if (Active(ui.m_WinYear99Panel)) { title = ui.m_WinYear99TitleTxt; prompt = ui.m_WinYear99ClickToContinueTxt; }
            else if (Active(ui.losePanel)) { title = ui.loseTitleTxt; prompt = ui.loseClickToContinueTxt; }
            return title != null;
        }

        private static bool Active(GameObject page) => page != null && page.activeInHierarchy;

        private static string Line(TMP_Text text) => GameUi.Text(text)?.Replace('\n', ' ');

        public override bool IsActive() => Result(out _, out _);

        public override string ScreenName => Result(out var title, out _) ? Line(title) : null;

        public override void OnFocus()
        {
            base.OnFocus();
            if (Result(out _, out var prompt)) Tts.Speak(Line(prompt));
        }

        public override void Build(GraphBuilder b)
        {
            if (!Result(out var title, out var prompt)) return;
            b.BeginStop("result");
            b.AddItem(ControlId.Structural(P + ":title"), GraphNodes.Text(() => Line(title)));
            b.AddItem(ControlId.Structural(P + ":prompt"), GraphNodes.Text(() => Line(prompt)));
        }
    }

    /// <summary>
    /// The run's stats (GameplayUI_EndUI_Stats), "Your reign:". First stop: the king, the difficulty,
    /// then each stat the game has shown so far (they appear one by one) with its value and "New
    /// Record!" where the game stamps one, then the king's level and how far it is to the next. Second
    /// stop: New Game, Continue Run after a year 99 win, and Restart Quest in a quest, which the game
    /// greys out until the stats have all appeared.
    /// </summary>
    public sealed class RunStatsScreen : PanelScreen<GameplayUI_EndUI_Stats>
    {
        private const string P = "run_end.stats";

        private struct Row
        {
            public Transform Holder;
            public TMP_Text Title;
            public TMP_Text Value;
            public Image Stamp;
            public TMP_Text Extra;
        }

        public override string Key => "game.run_end.stats";
        public override string ScreenName => GameUi.Text(Panel()?._resultsTitle);

        protected override GameplayUI_EndUI_Stats Find() => GameUi.Sub<GameplayUI, GameplayUI_EndUI_Stats>(GameplayUI.Instance);

        // In on-screen order.
        private static List<Row> Rows(GameplayUI_EndUI_Stats s) => new List<Row>
        {
            new Row { Holder = s._yearsPlayedTransform, Title = s._yearsPlayedTitle, Value = s._yearsPlayedValue, Stamp = s.m_YearsPlayedNewRecordStamp, Extra = s._travelledBackYearsValue },
            new Row { Holder = s._timePlayedTransform, Title = s._timePlayedTitle, Value = s._timePlayedValue, Stamp = s.m_TimePlayedNewRecordStamp },
            new Row { Holder = s._unitsKilledTransform, Title = s._unitsKilledTitle, Value = s._unitsKilledValue, Stamp = s.m_UnitsKilledNewRecordStamp },
            new Row { Holder = s._unitsTrainedTransform, Title = s._unitsTrainedTitle, Value = s._unitsTrainedValue, Stamp = s.m_UnitsTrainedNewRecordStamp },
            new Row { Holder = s._goldCollectedTransform, Title = s._goldCollectedTitle, Value = s._goldCollectedValue, Stamp = s.m_GoldCollectedNewRecordStamp },
            new Row { Holder = s._spellsUsedTransform, Title = s._spellsUsedTitle, Value = s._spellsUsedValue, Stamp = s.m_SpellsUsedNewRecordStamp },
            new Row { Holder = s._buildingsConstructedTransform, Title = s._buildingsConstructedTitle, Value = s._buildingsConstructedValue, Stamp = s.m_BuildingsConstructedNewRecordStamp },
            new Row { Holder = s._levelUpPlotsTransform, Title = s._levelUpPlotsTitle, Value = s._levelUpPlotsValue, Stamp = s.m_LevelUpPlotsNewRecordStamp },
            new Row { Holder = s._deletedPlotsTransform, Title = s._deletedPlotsTitle, Value = s._deletedPlotsValue, Stamp = s.m_DeletedPlotsNewRecordStamp },
        };

        public override void Build(GraphBuilder b)
        {
            var stats = Panel();
            if (stats == null) return;

            b.BeginStop("stats");
            b.AddItem(ControlId.Structural(P + ":king"), GraphNodes.Text(() => GameUi.Text(stats._kingName)));
            if (GameUi.Shown(stats._difficultyName) != null)
                b.AddItem(ControlId.Structural(P + ":difficulty"),
                    GraphNodes.Text(() => GameUi.Text(stats._difficultyName)?.Trim('[', ']', ' ')));
            foreach (var row in Rows(stats))
            {
                if (row.Holder == null || !row.Holder.gameObject.activeInHierarchy) continue;
                var r = row;
                b.AddItem(GameUi.Id(r.Holder, P), GraphNodes.Text(() => GameUi.Text(r.Title))
                    .With(new NodeAnnouncement(() => Value(r), kind: AnnouncementKinds.Value)));
            }
            if (stats._levelUpSliderTransform != null && stats._levelUpSliderTransform.gameObject.activeInHierarchy)
                b.AddItem(ControlId.Structural(P + ":level"), GraphNodes.Text(() => GameUi.Text(stats._sliderFGText))
                    .With(new NodeAnnouncement(() => Loc.T("end.level_progress",
                        new { percent = Mathf.RoundToInt(stats._levelUpSlider.value * 100f) }), kind: AnnouncementKinds.Value)));

            var buttons = new List<Button>();
            foreach (var button in new[] { stats.m_NewGameBtn, stats.m_ContinueRunBtn, stats._restartQuestBtn })
                if (GameUi.Shown(button) != null) buttons.Add(button);
            if (buttons.Count == 0) return;
            b.BeginStop("buttons");
            for (int i = 0; i < buttons.Count; i++)
            {
                var button = buttons[i];
                b.AddItem(GameUi.Id(button, P), GameUi.ButtonNode(button, enabled: () => button.IsInteractable(),
                    position: GraphNodes.Position(i + 1, buttons.Count)));
            }
        }

        // The number, the "+2" of years travelled back beside the years, and the game's "New Record!"
        // where its stamp shows.
        private static string Value(Row row)
        {
            var parts = new List<string> { GameUi.Text(row.Value) };
            if (row.Extra != null && row.Extra.gameObject.activeInHierarchy) parts.Add(GameUi.Text(row.Extra));
            if (row.Stamp != null && row.Stamp.enabled && row.Stamp.gameObject.activeInHierarchy && row.Stamp.color.a > 0f)
                parts.Add(LocalizationManager.GetTermTranslation("UI_NewRecord"));
            return string.Join(", ", parts);
        }
    }
}
