using System.Collections.Generic;
using I2.Loc;
using KingManagement;
using MultiplayerHubInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Multiplayer
{
    /// <summary>
    /// Rankings (MultiplayerHubUI_LeaderboardScreen), named by the shown ranking's title. The game turns
    /// between three rankings (season, kings, region) with arrows; here they are tabs, and choosing one
    /// presses the arrow towards it (in a ring of three, every other ranking is one press away). On the
    /// kings' ranking a stop of the kings' faces chooses whose ranking shows. Then the players, top nine
    /// and the player's own place when below them, each read as their place, name, rank and stars; Enter
    /// opens their details (games, win rate, main and last king, playing since), which show as a stop of
    /// their own until Escape closes them. Then the medals, the time left in the season and Back.
    /// Escape closes the details, else goes back to the hub, as the game's back does.
    /// </summary>
    public sealed class HubLeaderboardScreen : PanelScreen<MultiplayerHubUI_LeaderboardScreen>
    {
        private const string P = "mp.board";
        private static readonly string[] TabTerms = { "UI_SeasonRanking", "UI_KinglyRanking", "UI_CountryRanking" };
        private static readonly object DetailsStop = "details";

        private string _title;
        private bool _details;

        public override string Key => "mp.leaderboard";
        public override int Layer => NineKingsAccess.Screens.Layers.Base;
        protected override MultiplayerHubUI_LeaderboardScreen Find() => MultiplayerScreens.Sub<MultiplayerHubUI_LeaderboardScreen>();
        protected override Button BackButton(MultiplayerHubUI_LeaderboardScreen panel) => panel.m_BackButton;

        public override string ScreenName => Panel() is var p && p != null ? GameUi.Text(p.m_ScreenTitle) : null;

        public override void OnPush()
        {
            _title = null;
            _details = false;
        }

        // The page is named again when it comes back from under the loading overlay.
        public override void OnFocus()
        {
            base.OnFocus();
            var panel = Panel();
            if (panel != null) _title = GameUi.Text(panel.m_ScreenTitle);
        }

        // The title changes when another ranking loads; the details open on Enter.
        public override void OnUpdate()
        {
            var panel = Panel();
            if (panel == null) return;
            var title = GameUi.Text(panel.m_ScreenTitle);
            if (_title != null && title != _title) Tts.Speak(title);
            _title = title;
            bool details = panel.m_PlayerDetails != null && panel.m_PlayerDetails.gameObject.activeInHierarchy;
            if (details && !_details) NineKingsAccess.UI.Navigation.FocusStop(DetailsStop);
            _details = details;
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;

            BuildDetails(b, panel);

            b.BeginStop("tabs");
            for (int i = 0; i < TabTerms.Length; i++)
            {
                int index = i;
                var node = GraphNodes.Tab(() => LocalizationManager.GetTermTranslation(TabTerms[index]),
                    () => panel.m_CurrentLeaderboardIndex == index, () => SelectTab(panel, index));
                node.OnFocus = () => GameUi.Highlight(panel.m_RightArrowButton.gameObject);
                b.AddItem(ControlId.Structural(P + ":tab:" + i), node);
            }

            BuildKings(b, panel);

            var entries = new List<LeaderboardScreenEntry>();
            foreach (var entry in panel.m_LeaderboardEntries)
                if (entry != null && entry.gameObject.activeInHierarchy) entries.Add(entry);
            if (panel.m_PlayerLeaderboardEntry != null && panel.m_PlayerLeaderboardEntry.gameObject.activeInHierarchy)
                entries.Add(panel.m_PlayerLeaderboardEntry);
            if (entries.Count > 0)
            {
                b.BeginStop("players");
                foreach (var entry in entries)
                {
                    var e = entry;
                    b.AddItem(GameUi.Id(e, P), GameUi.ItemNode(() => EntryText(e),
                        highlight: () => GameUi.Highlight(e.Button.gameObject),
                        activate: () => GameUi.Press(e.Button)));
                }
            }

            b.BeginStop("season");
            b.AddItem(ControlId.Structural(P + ":medals"), MultiplayerScreens.MedalsNode(panel.m_PlayerGoldText));
            b.AddItem(ControlId.Structural(P + ":timer"), GraphNodes.Text(() => GameUi.Text(panel.m_CountdownTimerText)));
            b.AddItem(GameUi.Id(panel.m_BackButton, P), GameUi.ButtonNode(panel.m_BackButton));
        }

        // Every other ranking is one arrow press away; a second press while the first loads would load
        // twice.
        private static void SelectTab(MultiplayerHubUI_LeaderboardScreen panel, int index)
        {
            int current = panel.m_CurrentLeaderboardIndex;
            if (index == current) return;
            GameUi.Press((index - current + 3) % 3 == 1 ? panel.m_RightArrowButton : panel.m_LeftArrowButton);
        }

        private static readonly GameUi.ChildrenLookup<LeaderboardFace> KingFaces = new GameUi.ChildrenLookup<LeaderboardFace>();

        // The kings' faces above the kings' ranking; the one whose ranking shows reads as selected.
        private static void BuildKings(GraphBuilder b, MultiplayerHubUI_LeaderboardScreen panel)
        {
            if (panel.m_CurrentLeaderboardIndex != 1 || panel.m_KingFacesHolder == null) return;
            var faces = new List<LeaderboardFace>();
            foreach (var face in KingFaces.Shown(panel.m_KingFacesHolder))
                if (face.Button != null) faces.Add(face);
            if (faces.Count == 0) return;
            b.BeginStop("kings").PushContext(LocalizationManager.GetTermTranslation("UI_Kings"));
            for (int i = 0; i < faces.Count; i++)
            {
                var face = faces[i];
                var node = GraphNodes.ChoiceOption(() => KingManager.kings?.GetEntry(face.m_King)?.King?.name,
                    () => panel.m_CurrentKingLeaderboard == face.m_King, () => GameUi.Press(face.Button),
                    GraphNodes.Position(i + 1, faces.Count));
                node.OnFocus = () => GameUi.Highlight(face.Button.gameObject);
                b.AddItem(GameUi.Id(face, P), node);
            }
            b.PopContext();
        }

        // As the row shows: place, name, rank (or king points), and the season's stars when any.
        private static string EntryText(LeaderboardScreenEntry entry)
        {
            var parts = new List<string> { GameUi.Text(entry.m_PositionText), GameUi.Text(entry.m_PlayerNameText) };
            var rank = GameUi.Text(entry.m_RankPointsText);
            if (!string.IsNullOrWhiteSpace(rank)) parts.Add(rank);
            if (entry.m_StarIcon != null && entry.m_StarIcon.gameObject.activeSelf)
                parts.Add(Loc.T("mp.stars", new { count = GameUi.Text(entry.m_StarCountText) }));
            return string.Join(", ", parts);
        }

        // A player's details, each with the game's own label.
        private static void BuildDetails(GraphBuilder b, MultiplayerHubUI_LeaderboardScreen panel)
        {
            var d = panel.m_PlayerDetails;
            if (d == null || !d.gameObject.activeInHierarchy) return;
            b.BeginStop(DetailsStop).PushContext(GameUi.Text(d.m_PlayerNameText));
            AddDetail(b, "games", "Multiplayer_Games", d.m_GamesValueText);
            AddDetail(b, "winrate", "Multiplayer_Winrate", d.m_WinRateValueText);
            AddDetail(b, "main_king", "Multiplayer_MainKing", d.m_MainKingValueText);
            AddDetail(b, "last_king", "Multiplayer_LastKing", d.m_LastKingValueText);
            AddDetail(b, "since", "Multiplayer_Since", d.m_PlayingSinceValueText);
            b.PopContext();
        }

        private static void AddDetail(GraphBuilder b, string id, string term, TMPro.TMP_Text value)
        {
            b.AddItem(ControlId.Structural(P + ":details:" + id), GraphNodes.Text(() => LocalizationManager.GetTermTranslation(term))
                .With(new NodeAnnouncement(() => GameUi.Text(value), live: true, kind: AnnouncementKinds.Value)));
        }
    }
}
