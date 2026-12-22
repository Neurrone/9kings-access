using I2.Loc;
using MultiplayerHubInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Multiplayer
{
    /// <summary>
    /// The multiplayer hub's main page (MultiplayerHubUI_MainMultiplayerScreen), named by its title
    /// ("Royal Royale"). Three named stops, grouped by what they are for rather than by where they sit:
    /// "King Selection", what a match needs: the king to play, stepped with Left and Right through the
    /// game's arrows (a king still locked in single player says so), Customize, the Casual toggle, Play,
    /// where focus starts as in the game, and Back, which returns to the main menu, as Escape does;
    /// "9 Kings Profile": the player's name with the stars and winning streak beside it, the rank with the
    /// rank points filled towards the next rank (nine per rank, as the bar draws them), the points past
    /// the top rank, the next rank, the medals, and the backup code button;
    /// "Season": the time left in it, its cards, Rankings and Missions.
    /// The game's own tips (new cards and decrees, casual mode) are read by the tutorial reader.
    /// </summary>
    public sealed class HubMainScreen : PanelScreen<MultiplayerHubUI_MainMultiplayerScreen>
    {
        private const string P = "mp.main";

        public override string Key => "mp.main";
        public override int Layer => NineKingsAccess.Screens.Layers.Base;
        protected override MultiplayerHubUI_MainMultiplayerScreen Find() => MultiplayerScreens.Sub<MultiplayerHubUI_MainMultiplayerScreen>();
        protected override Button BackButton(MultiplayerHubUI_MainMultiplayerScreen panel) => panel.m_ActionButtonsPanel.m_BackButton;

        public override string ScreenName => Panel() is var p && p != null ? GameUi.Text(p.m_TitleText) : null;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            var king = panel.m_PlayerKingPanel;
            var actions = panel.m_ActionButtonsPanel;

            b.BeginStop("king").PushContext(LocalizationManager.GetTermTranslation("EndUI_KingSelection"));
            b.AddItem(ControlId.Structural(P + ":king"), MultiplayerScreens.Stepper(
                () => LocalizationManager.GetTermTranslation("UI_Kings"),
                () =>
                {
                    var k = panel.CurrentSelectedKing;
                    var name = k != null ? k.name : null;
                    return king.IsCurrentKingLocked ? name + ", " + Loc.T("achievement.locked") : name;
                },
                king.m_LeftKingSelectionButton, king.m_RightKingSelectionButton,
                () => king.IsCurrentKingLocked ? LocalizationManager.GetTermTranslation("UI_MultiplayerLockedKing") : null)
                .WithLook(() => NineKingsAccess.Looks.Looks.Face(king.m_PlayerAvatarHead.sprite, king.m_PlayerAvatarEyes.sprite,
                    king.m_PlayerAvatarMouth.sprite, king.m_PlayerAvatarBackground.sprite)));
            b.AddItem(GameUi.Id(king.m_CustomizePlayerIconButton, P), GameUi.ButtonNode(king.m_CustomizePlayerIconButton,
                enabled: () => !king.IsCurrentKingLocked));
            // The Casual switch (MultiplayerHubCasualButton) owns the button the panel shows.
            var toggle = panel.GetComponentInChildren<MultiplayerHubCasualButton>(true);
            var casual = toggle != null ? toggle.m_Button : null;
            if (GameUi.Shown(casual) != null)
            {
                var node = GraphNodes.Toggle(() => LocalizationManager.GetTermTranslation("UI_CasualMode"),
                    () => toggle.IsOn, () => GameUi.Press(casual))
                    .With(GraphNodes.TooltipPart(() => LocalizationManager.GetTermTranslation("UI_CasualMode_Desc")));
                node.OnFocus = () => GameUi.Highlight(casual.gameObject);
                b.AddItem(GameUi.Id(casual, P), node);
            }
            var play = actions.m_PlayButton;
            if (GameUi.Shown(play) != null)
                b.AddItem(GameUi.Id(play, P), GameUi.ButtonNode(play,
                    enabled: () => play.IsInteractable() && !king.IsCurrentKingLocked));
            b.SetStart(GameUi.Id(play, P));
            b.AddItem(GameUi.Id(actions.m_BackButton, P), GameUi.ButtonNode(actions.m_BackButton));
            b.PopContext();

            b.BeginStop("profile").PushContext(LocalizationManager.GetTermTranslation("UI_9KingsProfile"));
            b.AddItem(ControlId.Structural(P + ":player"), GraphNodes.Text(() => PlayerText(king)));
            BuildRank(b, panel.m_RankPanel);
            b.AddItem(ControlId.Structural(P + ":medals"), MultiplayerScreens.MedalsNode(panel.m_GoldText));
            AddAction(b, actions.m_ShopButton, "UI_Shop");
            if (GameUi.Shown(actions.m_BackupCodePopupButton) != null)
                b.AddItem(GameUi.Id(actions.m_BackupCodePopupButton, P),
                    MultiplayerScreens.IconButton(actions.m_BackupCodePopupButton, "UI_BackupCode"));
            b.PopContext();

            b.BeginStop("season").PushContext(Loc.T("mp.season"));
            b.AddItem(ControlId.Structural(P + ":timer"), GraphNodes.Text(() => GameUi.Text(panel.m_CountdownTimerText)));
            AddAction(b, actions.m_SeasonCardsButton, "UI_RainbowSeason");
            AddAction(b, actions.m_LeaderboardButton, "UI_Leaderboard");
            AddAction(b, actions.m_MissionButton, "UI_Mission");
            b.PopContext();
        }

        private static void AddAction(GraphBuilder b, Button button, string term)
        {
            if (GameUi.Shown(button) == null) return;
            b.AddItem(GameUi.Id(button, P), MultiplayerScreens.IconButton(button, term, () => button.IsInteractable()));
        }

        // The name over the king's face, and the counts beside it when above zero: the season's stars and
        // the winning streak.
        private static string PlayerText(MultiplayerHubUI_PlayerKingPanel king)
        {
            var text = GameUi.Text(king.m_PlayerNameText);
            if (king.m_StarIcon != null && king.m_StarIcon.gameObject.activeSelf)
                text += ", " + Loc.T("mp.stars", new { count = GameUi.Text(king.m_StarCountText) });
            if (king.m_WinStreakFireImage != null && king.m_WinStreakFireImage.gameObject.activeSelf)
                text += ", " + LocalizationManager.GetTermTranslation("UI_Streak").TrimEnd('!') + " " + GameUi.Text(king.m_WinStreakText);
            return text;
        }

        // The rank bar (RankBar): the current rank's name, the points it has lit out of its nine, the next
        // rank's name, and at the top rank the points beyond it.
        private static void BuildRank(GraphBuilder b, MultiplayerHubUI_RankPanel rankPanel)
        {
            var bar = rankPanel != null ? rankPanel.m_RankBar : null;
            if (bar == null || !bar.gameObject.activeInHierarchy || bar.m_CurrentRank == null) return;
            b.AddItem(ControlId.Structural(P + ":rank"), GraphNodes.Text(() => GameUi.Text(bar.m_CurrentRank.m_RankText))
                .With(new NodeAnnouncement(() => RankPoints(bar), live: true, kind: AnnouncementKinds.Value)));
            var extra = rankPanel.m_AdditionalRankPointsText;
            if (extra != null && GameUi.Shown(extra.m_Text) != null)
                b.AddItem(ControlId.Structural(P + ":extra_points"), GraphNodes.Text(() =>
                {
                    var label = GameUi.Shown(extra.m_LabelText) != null ? GameUi.Text(extra.m_LabelText) : null;
                    return string.IsNullOrWhiteSpace(label) ? GameUi.Text(extra.m_Text) : GameUi.Text(extra.m_Text) + " " + label;
                }));
            if (bar.m_NextRank != null && bar.m_NextRank.gameObject.activeInHierarchy)
                b.AddItem(ControlId.Structural(P + ":next_rank"), GraphNodes.Text(() =>
                    Loc.T("mp.next_rank", new { rank = GameUi.Text(bar.m_NextRank.m_RankText) })));
        }

        private static string RankPoints(RankBar bar)
        {
            int lit = 0, total = 0;
            foreach (var point in bar.m_UIRankPoints)
            {
                if (point == null) continue;
                total++;
                if (point.m_Active != null && point.m_Active.gameObject.activeSelf) lit++;
            }
            return Loc.T("mp.rank_points", new
            {
                count = lit,
                max = total,
                points = LocalizationManager.GetTermTranslation("UI_RankPoints"),
            });
        }
    }
}
