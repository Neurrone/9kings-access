using System;
using System.Collections.Generic;
using Gameplay;
using I2.Loc;
using MainMenuUI;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.FrontEnd
{
    /// <summary>
    /// The main menu (MainMenuUI_Main). It shows one panel of buttons at a time: the root (Start,
    /// Options, Extras, Quit), Start, Single Player and Extras. The first stop is the shown panel's
    /// buttons in their on-screen order; the second is the corner buttons and the version. Escape
    /// presses the shown panel's Back button (the root has none, as in the game). The invalid-save
    /// warning replaces the panels while open. Coming back to a panel lands on the button last pressed
    /// in it.
    /// </summary>
    public sealed class MainMenuScreen : NineKingsAccess.Screens.Screen
    {
        public override string Key => "game.main_menu";
        public override string Scene => NineKingsAccess.Looks.Looks.MenuMap();

        // Per panel, the button the player last pressed there: where focus lands on returning.
        private readonly Dictionary<RectTransform, Button> _lastPressed = new Dictionary<RectTransform, Button>();
        private readonly GameUi.ChildrenLookup<Button> _buttons = new GameUi.ChildrenLookup<Button>();

        public override bool IsActive()
        {
            var main = MainPanel();
            return main != null && !main.m_Loading;
        }

        // A new main menu scene rebuilds the panels; forget the destroyed ones.
        public override void OnPush()
        {
            var dead = new List<RectTransform>();
            foreach (var holder in _lastPressed.Keys) if (holder == null) dead.Add(holder);
            foreach (var holder in dead) _lastPressed.Remove(holder);
        }

        private static MainMenuUI_Main MainPanel() => GameUi.Shown(GameUi.MainMenuSub<MainMenuUI_Main>());

        private struct Panel
        {
            public RectTransform Holder;
            public Func<string> Title;
            public Button Back;
        }

        // The shown panel. The root is titled with the game's "Main Menu"; each sub-panel by the button that
        // opens it.
        private static Panel? Shown(MainMenuUI_Main main)
        {
            if (Visible(main._mainMenuPanel.holder))
                return new Panel { Holder = main._mainMenuPanel.holder, Title = () => LocalizationManager.GetTermTranslation("EndUI_MainMenu") };
            if (Visible(main._startGamePanel.holder))
                return new Panel
                {
                    Holder = main._startGamePanel.holder,
                    Title = () => GameUi.Label(main._mainMenuPanel.startBtn),
                    Back = main._startGamePanel.backBtn,
                };
            if (Visible(main._singleplayerPanel.holder))
                return new Panel
                {
                    Holder = main._singleplayerPanel.holder,
                    Title = () => GameUi.Label(main._startGamePanel.singleplayerBtn),
                    Back = main._singleplayerPanel.backBtn,
                };
            if (Visible(main._extrasPanel.holder))
                return new Panel
                {
                    Holder = main._extrasPanel.holder,
                    Title = () => GameUi.Label(main._mainMenuPanel.extrasBtn),
                    Back = main._extrasPanel.backBtn,
                };
            return null;
        }

        private static bool Visible(Component c) => c != null && c.gameObject.activeInHierarchy;

        public override void Build(GraphBuilder b)
        {
            var main = MainPanel();
            if (main == null) return;

            if (Visible(main.m_InvalidSnapshotWarningPanel.transform))
            {
                BuildInvalidSnapshotWarning(b, main);
                return;
            }

            var panel = Shown(main);
            if (panel == null) return;

            var buttons = _buttons.Shown(panel.Value.Holder);

            var holder = panel.Value.Holder;
            b.BeginStop("panel").PushContext(panel.Value.Title(), Loc.T("role.list"));
            for (int i = 0; i < buttons.Count; i++)
            {
                var button = buttons[i];
                Action press = () => { _lastPressed[holder] = button; GameUi.Press(button); };
                b.AddItem(GameUi.Id(button, "mainmenu"), PanelButton(main, button, press, GraphNodes.Position(i + 1, buttons.Count)));
            }
            b.PopContext();
            Button last;
            if (_lastPressed.TryGetValue(holder, out last) && buttons.Contains(last))
                b.SetStart(GameUi.Id(last, "mainmenu"));

            b.BeginStop("corner");
            var corner = main._topRightPanel;
            if (Visible(corner.discordBtn))
                b.AddItem(GameUi.Id(corner.discordBtn, "mainmenu"),
                    GameUi.ButtonNode(corner.discordBtn, () => Loc.T("mainmenu.discord")));
            if (Visible(corner.bugReportBtn))
                b.AddItem(GameUi.Id(corner.bugReportBtn, "mainmenu"),
                    GameUi.ButtonNode(corner.bugReportBtn, () => LocalizationManager.GetTermTranslation("MainMenuUI_Main_BugReportBtn")));
            if (Visible(main._gameVersionTxt))
                b.AddItem(ControlId.Structural("mainmenu:version"), GraphNodes.Text(() => main._gameVersionTxt.text));
        }

        // Quests and Multiplayer stay pressable while locked, but the game dims them and only plays a
        // refusal sound; its popup says how to unlock them.
        private static NodeVtable PanelButton(MainMenuUI_Main main, Button button, Action press, NodeAnnouncement position)
        {
            if (button == main._startGamePanel.challengeModeBtn)
                return GameUi.ButtonNode(button, enabled: () => GameplayManager.statistics.IsQuestModeUnlocked,
                    tooltip: () => GameplayManager.statistics.IsQuestModeUnlocked
                        ? null : LocalizationManager.GetTermTranslation("AfterGame_LockedQuestMode"),
                    position: position, activate: press);
            if (button == main._startGamePanel.rankedModeBtn)
                return GameUi.ButtonNode(button, enabled: () => !MainMenuUI_Main.IsMultiplayerModeBlocked,
                    tooltip: () => MainMenuUI_Main.IsMultiplayerModeBlocked ? MultiplayerLockText() : null,
                    position: position, activate: press);
            return GameUi.ButtonNode(button, position: position, activate: press);
        }

        // The popup text MainMenuUI_Main.RankedModeBtn_MouseEnter shows.
        private static string MultiplayerLockText()
        {
            if (Core.Global.isDemo) return LocalizationManager.GetTermTranslation(Core.Global.GetAvailableInFullGame());
            return LocalizationManager.GetTermTranslation("UI_Multiplayer_Unlock")
                .Replace("9", GameplayManager.statistics.PlayedGames + "/3");
        }

        private static void BuildInvalidSnapshotWarning(GraphBuilder b, MainMenuUI_Main main)
        {
            b.BeginStop("warning")
                .AddItem(ControlId.Structural("mainmenu:warning"),
                    GraphNodes.Text(() => TextUtil.StripRichText(main.m_InvalidSnapshotWarningDescription.text)))
                .AddItem(GameUi.Id(main.m_InvalidSnapshotWarningConfirmBtn, "mainmenu"),
                    GameUi.ButtonNode(main.m_InvalidSnapshotWarningConfirmBtn));
        }

        public override bool OnBack()
        {
            var main = MainPanel();
            if (main == null) return false;
            if (Visible(main.m_InvalidSnapshotWarningPanel.transform))
            {
                GameUi.Press(main.m_InvalidSnapshotWarningConfirmBtn);
                return true;
            }
            var back = Shown(main)?.Back;
            if (back == null) return false;
            GameUi.Press(back);
            return true;
        }
    }
}
