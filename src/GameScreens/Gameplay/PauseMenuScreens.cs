using System.Collections.Generic;
using Core;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;
using UserInterface;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The pause menu of a run (Core.GameplayUI_PauseMenu) and its pages. The menu is one panel whose
    /// pages swap in place: the main page, Options, the quit page ("Time to surrender, Milord?") and
    /// three yes/no questions (forfeit the battle, quick restart, end the run). Each page is a screen of
    /// its own while it is the one shown. The game opens the menu with its pause key
    /// (Input.OpenPauseMenu, GameplayUI_PauseMenu.SwitchVisibility) and with the speed controls' pause
    /// button; the kingdom screen's Escape does the same.
    /// </summary>
    internal static class PauseMenuScreens
    {
        /// <summary>The pause menu while it is on screen, else null.</summary>
        internal static GameplayUI_PauseMenu Menu()
        {
            if (GameplayUI.Instance == null || !GameplayUI_PauseMenu.PauseMenuOnScreen) return null;
            return GameUi.Sub<GameplayUI, GameplayUI_PauseMenu>(GameplayUI.Instance);
        }

        internal static T Page<T>(GameObject page) where T : Component
            => page != null ? page.GetComponent<T>() : null;

        private static GameplayUI_PauseMenu_Quit QuitPage()
        {
            var menu = Menu();
            return menu != null ? Page<GameplayUI_PauseMenu_Quit>(menu.m_QuitPanel) : null;
        }

        // The end-run question is the menu's own page, which the quit page also points at.
        private static GameplayUI_PauseMenu_Quit_AreYouSure EndRunQuestion()
        {
            var menu = Menu();
            if (menu == null) return null;
            var page = Page<GameplayUI_PauseMenu_Quit_AreYouSure>(menu.m_ReallyQuitPanel);
            if (GameUi.Shown(page) != null) return page;
            var quit = Page<GameplayUI_PauseMenu_Quit>(menu.m_QuitPanel);
            return quit != null && quit._areYouSurePanel != null ? quit._areYouSurePanel : page;
        }

        public static void Register()
        {
            ScreenManager.Register(new PauseMenuScreen());
            ScreenManager.Register(new PauseOptionsScreen());
            ScreenManager.Register(new PauseQuitScreen());
            // The questions read their explaining line, which says what "Are you sure?" is about.
            ScreenManager.Register(new ConfirmScreen<GameplayUI_PauseMenu_ForfeitBattle_AreYouSure>("game.pause.forfeit",
                () => { var m = Menu(); return m != null ? Page<GameplayUI_PauseMenu_ForfeitBattle_AreYouSure>(m.m_ForfeitPanel) : null; },
                p => p._description, p => p._noBtn));
            ScreenManager.Register(new ConfirmScreen<GameplayUI_PauseMenu_QuickRestart_AreYouSure>("game.pause.quick_restart",
                () => { var q = QuitPage(); return q != null ? q._quickRestartAreYouSurePanel : null; },
                p => p._description, p => p._noBtn));
            ScreenManager.Register(new ConfirmScreen<GameplayUI_PauseMenu_Quit_AreYouSure>("game.pause.end_run",
                EndRunQuestion,
                p => p._multiplayerQuitWarning != null && p._multiplayerQuitWarning.gameObject.activeSelf ? p._multiplayerQuitWarning : p._title,
                p => p._noBtn));
        }
    }

    /// <summary>
    /// The pause menu's main page: named "Game Paused" and the difficulty. First stop: its buttons in
    /// on-screen order (Resume, Perks, Compendium, Options, Forfeit current battle while a battle is on,
    /// Quit, and Missions in multiplayer). Second stop: the enemy kings of the run, each opening the
    /// compendium on that king, as clicking its face does. Third stop: the time played. Escape presses
    /// Resume.
    /// </summary>
    public sealed class PauseMenuScreen : PanelScreen<RectTransform>
    {
        private const string P = "pause";
        private static readonly string[] Buttons = { "ResumeBtn", "PerksBtn", "CompendiumBtn", "OptionsBtn", "ForfeitBtn", "MenuBtn" };

        public override string Key => "game.pause";
        public override bool IsPlayerWindow => true;

        protected override RectTransform Find()
        {
            var menu = PauseMenuScreens.Menu();
            return menu != null && menu.m_MainPanel != null ? menu.m_MainPanel.transform.As<RectTransform>() : null;
        }

        protected override Button BackButton(RectTransform panel) => PauseMenuScreens.Menu()?.Q("ResumeBtn").Get<Button>();

        public override string ScreenName
        {
            get
            {
                var menu = PauseMenuScreens.Menu();
                if (menu == null) return null;
                var name = GameUi.Text(menu._gamePausedText);
                var difficulty = Difficulty(menu);
                return string.IsNullOrEmpty(difficulty) ? name : name + ", " + difficulty;
            }
        }

        // "[Prince]" on screen.
        private static string Difficulty(GameplayUI_PauseMenu menu)
            => GameUi.Shown(menu._difficultyText) != null ? GameUi.Text(menu._difficultyText)?.Trim('[', ']', ' ') : null;

        public override void Build(GraphBuilder b)
        {
            var menu = PauseMenuScreens.Menu();
            if (Panel() == null || menu == null) return;

            b.BeginStop("buttons");
            var buttons = new List<Button>();
            foreach (var name in Buttons)
            {
                var button = menu.Q(name).Get<Button>();
                if (GameUi.Shown(button) != null) buttons.Add(button);
            }
            var mission = GameUi.Shown(menu.m_MissionButton);
            if (mission != null) buttons.Add(mission);
            for (int i = 0; i < buttons.Count; i++)
            {
                var button = buttons[i];
                System.Func<string> label = button == mission
                    ? () => GameUi.Label(button) ?? LocalizationManager.GetTermTranslation("UI_Mission")
                    : (System.Func<string>)null;
                b.AddItem(GameUi.Id(button, P), GameUi.ButtonNode(button, label,
                    enabled: () => button.IsInteractable(), position: GraphNodes.Position(i + 1, buttons.Count)));
            }

            BuildEnemies(b, menu);

            b.BeginStop("time");
            b.AddItem(ControlId.Structural(P + ":time"), GraphNodes.Text(() => LocalizationManager.GetTermTranslation("Stats_Time"))
                .With(new NodeAnnouncement(() => GameUi.Text(menu._timeInGameTxt), kind: AnnouncementKinds.Value)));
        }

        // The faces are made in the order of the run's enemy kings.
        private static void BuildEnemies(GraphBuilder b, GameplayUI_PauseMenu menu)
        {
            var holder = menu.Q("EnemyFacesHolder").Get<Transform>();
            var kings = Wave.Data?.EnemyKings;
            if (holder == null || kings == null || holder.childCount == 0) return;
            b.BeginStop("enemies").PushContext(GameUi.Text(menu.Q("EnemiesTitle").Get<TMPro.TMP_Text>()));
            int count = Mathf.Min(holder.childCount, kings.Count);
            for (int i = 0; i < count; i++)
            {
                var face = holder.GetChild(i).GetComponent<Button>();
                var king = kings[i];
                if (face == null || king == null || king.Scriptable == null) continue;
                b.AddItem(GameUi.Id(face, P), GameUi.ButtonNode(face, () => king.Scriptable.name,
                    position: GraphNodes.Position(i + 1, count))
                    .WithLook(() => NineKingsAccess.Looks.Looks.King(king.Scriptable, "face")));
            }
            b.PopContext();
        }
    }

    /// <summary>The pause menu's Options page, through <see cref="OptionsGraph"/>. Escape presses Accept,
    /// as the game's Back does there (GameplayUI_PauseMenu.BackToPauseMenu).</summary>
    public sealed class PauseOptionsScreen : PanelScreen<OptionsUI>
    {
        public override string Key => "game.pause.options";
        public override int Layer => Layers.SubPanel;
        public override string ScreenName => GameUi.Text(Panel()?.OptionsTitle);

        protected override OptionsUI Find() => PauseMenuScreens.Menu()?.OptionsUI;
        protected override Button BackButton(OptionsUI panel) => panel.ApplyButton;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel != null) OptionsGraph.Build(b, panel);
        }
    }

    /// <summary>
    /// The pause menu's quit page (GameplayUI_PauseMenu_Quit), named by its question ("Time to
    /// surrender, Milord?"): End run, Quick Restart, Retry Quest in a quest, Save and quit, and Back.
    /// Buttons the game greys out read as disabled; Save and quit, greyed out during a battle, reads the
    /// line the game shows when it is pointed at. Escape presses Back.
    /// </summary>
    public sealed class PauseQuitScreen : PanelScreen<GameplayUI_PauseMenu_Quit>
    {
        private const string P = "pause.quit";

        public override string Key => "game.pause.quit";
        public override string ScreenName => GameUi.Text(Panel()?.title);

        protected override GameplayUI_PauseMenu_Quit Find()
        {
            var menu = PauseMenuScreens.Menu();
            return menu != null ? PauseMenuScreens.Page<GameplayUI_PauseMenu_Quit>(menu.m_QuitPanel) : null;
        }

        protected override Button BackButton(GameplayUI_PauseMenu_Quit panel) => panel.backToPauseBtn;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            var buttons = new List<Button>();
            foreach (var button in new[] { panel.endRunBtn, panel.quickRestartBtn, panel.retryChallengeBtn, panel.saveAndQuitBtn, panel.backToPauseBtn })
                if (GameUi.Shown(button) != null) buttons.Add(button);
            b.BeginStop("buttons");
            for (int i = 0; i < buttons.Count; i++)
            {
                var button = buttons[i];
                System.Func<string> tooltip = null;
                if (button == panel.saveAndQuitBtn) tooltip = () => SaveBlockedText(panel);
                b.AddItem(GameUi.Id(button, P), GameUi.ButtonNode(button, enabled: () => button.IsInteractable(),
                    tooltip: tooltip, position: GraphNodes.Position(i + 1, buttons.Count)));
            }
        }

        // As GameplayUI_PauseMenu_Quit.SaveAndQuit_Hover shows "Finish your current battle to save & quit."
        private static string SaveBlockedText(GameplayUI_PauseMenu_Quit panel)
        {
            var data = Wave.Data;
            if (panel.saveAndQuitBtn.IsInteractable() || data == null) return null;
            if (!data.Running && !data.WaitingToBegin && !Core.Entities.Portal.PlayingAnimation) return null;
            return GameUi.Text(panel._popupText);
        }
    }
}
