using System.Collections.Generic;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The results at the end of a multiplayer run (GameplayUI_MultiplayerLeaderboard), named by its
    /// title ("Royal results"). The first stop is every player in finishing order, each read as the
    /// game shows them: their place ("#01"), name, king and points, with your own marked. The rewards
    /// fly in after the ranking animation (gold, "Mission complete!", rank points) and are spoken as
    /// they appear, and stay readable as lines. Then the game's buttons appear, Continue and View Base,
    /// and focus moves to them as the game's own selection does.
    /// </summary>
    public sealed class MultiplayerLeaderboardScreen : PanelScreen<GameplayUI_MultiplayerLeaderboard>
    {
        private const string P = "mpresults";
        private bool _gold, _mission, _rank, _buttons;

        public override string Key => "game.mp_results";

        protected override GameplayUI_MultiplayerLeaderboard Find()
            => GameplayUI.Instance != null ? GameplayUI.MultiplayerLeaderboard : null;

        public override string ScreenName => GameUi.Text(Panel()?.m_RoyalResultsTitle?.GetComponentInChildren<TMPro.TMP_Text>(true));

        public override void OnPush()
        {
            _gold = _mission = _rank = _buttons = false;
        }

        // All the players in finishing order: the winner, then the rest as the ranking animation lists them.
        private static List<PlayerLeaderboardEntry> Entries(GameplayUI_MultiplayerLeaderboard board)
        {
            var list = new List<PlayerLeaderboardEntry>();
            if (board.m_AnimationFirstPlayerLeaderboardEntry != null && board.m_AnimationFirstPlayerLeaderboardEntry.PlayerData != null)
                list.Add(board.m_AnimationFirstPlayerLeaderboardEntry);
            if (board.m_AnimationEntries != null)
                foreach (var e in board.m_AnimationEntries)
                    if (e != null && e.gameObject.activeSelf && e.PlayerData != null) list.Add(e);
            return list;
        }

        private static bool Shown(CanvasGroup group) => group != null && group.alpha > 0f;

        public override void Build(GraphBuilder b)
        {
            var board = Panel();
            if (board == null) return;
            var entries = Entries(board);
            if (entries.Count > 0)
            {
                b.BeginStop("players");
                foreach (var e in entries)
                {
                    var entry = e;
                    b.AddItem(GameUi.Id(entry, P), GameUi.ItemNode(() => GameUi.Text(entry.m_PlayerNameText),
                        highlight: null,
                        state: () => EntryState(entry),
                        position: new NodeAnnouncement(() => GameUi.Text(entry.m_FinalPositionText), kind: AnnouncementKinds.Position)));
                }
            }
            if (Shown(board.m_GoldRewardCanvasGroup) || Shown(board.m_MissionCompleteCanvasGroup) || Shown(board.m_RankRewardCanvasGroup))
            {
                b.BeginStop("rewards");
                if (Shown(board.m_GoldRewardCanvasGroup))
                    b.AddItem(ControlId.Structural(P + ":gold"), GraphNodes.Text(() => GameUi.Text(board.m_GoldRewardText)));
                if (Shown(board.m_MissionCompleteCanvasGroup))
                    b.AddItem(ControlId.Structural(P + ":mission"), GraphNodes.Text(MissionText));
                if (Shown(board.m_RankRewardCanvasGroup))
                    b.AddItem(ControlId.Structural(P + ":rank"), GraphNodes.Text(() => GameUi.Text(board.m_RankRewardText)));
            }
            if (Buttons(board))
            {
                b.BeginStop("buttons");
                b.AddItem(GameUi.Id(board.m_AcceptButton, P), GameUi.ButtonNode(board.m_AcceptButton));
                b.AddItem(GameUi.Id(board.m_ViewBaseButton, P), GameUi.ButtonNode(board.m_ViewBaseButton));
            }
        }

        private static string MissionText() => LocalizationManager.GetTermTranslation("Mission_Complete");

        private static bool Buttons(GameplayUI_MultiplayerLeaderboard board)
            => GameUi.Shown(board.m_AcceptButton) != null && board.m_AcceptButton.IsInteractable();

        private static string EntryState(PlayerLeaderboardEntry entry)
        {
            var parts = new List<string>();
            var king = entry.PlayerData.King;
            if (king != null) parts.Add(king.name);
            parts.Add(GameUi.Text(entry.m_PlayerPointsText));
            if (entry.IsLocalPlayer) parts.Add(Loc.T("mprun.you"));
            return string.Join(", ", parts);
        }

        // The rewards are spoken as they fly in; focus goes to the buttons when the game selects them.
        public override void OnUpdate()
        {
            var board = Panel();
            if (board == null) return;
            Announce(ref _gold, Shown(board.m_GoldRewardCanvasGroup), () => GameUi.Text(board.m_GoldRewardText));
            Announce(ref _mission, Shown(board.m_MissionCompleteCanvasGroup), MissionText);
            Announce(ref _rank, Shown(board.m_RankRewardCanvasGroup), () => GameUi.Text(board.m_RankRewardText));
            bool buttons = Buttons(board);
            if (buttons && !_buttons) NineKingsAccess.UI.Navigation.FocusStop("buttons");
            _buttons = buttons;
        }

        private static void Announce(ref bool was, bool now, System.Func<string> text)
        {
            if (now && !was) Tts.Speak(text());
            was = now;
        }
    }

    /// <summary>
    /// The wait while the results of a multiplayer run are fetched
    /// (GameplayUI_MultiplayerLeaderboardLoadingScreen): its name is the game's "Loading...", and it
    /// has nothing to act on.
    /// </summary>
    public sealed class MultiplayerLoadingScreen : PanelScreen<GameplayUI_MultiplayerLeaderboardLoadingScreen>
    {
        public override string Key => "game.mp_results_loading";

        protected override GameplayUI_MultiplayerLeaderboardLoadingScreen Find()
            => GameplayUI.Instance != null ? GameplayUI.MultiplayerLeaderboardLoadingScreen : null;

        public override string ScreenName => GameUi.Text(Panel()?.m_Text);
    }
}
