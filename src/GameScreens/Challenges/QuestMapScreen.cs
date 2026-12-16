using System.Collections.Generic;
using Challenges;
using I2.Loc;
using KingManagement;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Challenges
{
    /// <summary>
    /// The quest map (ChallengeUI), named "Quests" as the main menu's button is. The map is a landscape
    /// of castles, one per quest, in each king's lands, not a grid, so the first stop is the quests as a
    /// tree: the daily quest first when it is open, then a group per king, named by the king, holding
    /// that king's quests in the game's order. Quests still under the clouds are hidden, as on the map.
    /// A quest reads its name and, when won, "won" (with Chaos when won at Chaos, the golden stamp).
    /// Focusing a quest moves the map's camera to its castle; Enter opens its page as clicking the
    /// castle does. The second stop is the map's buttons while they show: the count of quests won
    /// (and of daily quests), Difficulty with the one chosen, the map view, and Back. Escape goes back
    /// to the main menu, as the game's does.
    /// </summary>
    public sealed class QuestMapScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "quests";

        public override string Key => "game.quests";

        public override bool IsActive() => ChallengeScreens.Ui() != null && ChallengeCastlesController.castles != null;

        public override string ScreenName => LocalizationManager.GetTermTranslation("MainMenu_Main_ChallengeMode");

        // ---- the quests ----

        private static bool Shown(ChallengeCastle castle)
            => castle != null && castle.gameObject.activeInHierarchy && (castle.IsChallengeUnlocked || castle.IsLockedInDemo());

        private static bool IsDaily(ChallengeCastle castle) => castle.m_ForceShowWithoutChallenge;

        public override void Build(GraphBuilder b)
        {
            if (!IsActive()) return;
            var castles = new List<ChallengeCastle>();
            foreach (var castle in ChallengeCastlesController.castles)
                if (Shown(castle)) castles.Add(castle);

            if (castles.Count > 0)
            {
                b.BeginStop("quests");
                foreach (var castle in castles)
                    if (IsDaily(castle)) b.AddItem(GameUi.Id(castle, P), CastleNode(castle));

                // The quests in the game's own order, grouped by the king whose lands they are in.
                var order = new List<ChallengeSO>(global::Core.Game.Challenges.challenges);
                var byKing = new Dictionary<global::Core.CardOwnership, List<ChallengeCastle>>();
                var kings = new List<global::Core.CardOwnership>();
                foreach (var castle in castles)
                {
                    if (IsDaily(castle) || castle.challenge == null) continue;
                    var owner = castle.challenge.Owner;
                    List<ChallengeCastle> list;
                    if (!byKing.TryGetValue(owner, out list)) byKing[owner] = list = new List<ChallengeCastle>();
                    list.Add(castle);
                }
                foreach (var challenge in order)
                    if (challenge != null && byKing.ContainsKey(challenge.Owner) && !kings.Contains(challenge.Owner))
                        kings.Add(challenge.Owner);
                foreach (var owner in byKing.Keys)
                    if (!kings.Contains(owner)) kings.Add(owner);

                foreach (var owner in kings)
                {
                    var list = byKing[owner];
                    list.Sort((a, c) => order.IndexOf(a.challenge).CompareTo(order.IndexOf(c.challenge)));
                    var king = KingManager.kings.GetEntry(owner)?.King;
                    var kingName = king != null ? king.name : owner.ToString();
                    b.BeginGroup(ControlId.Structural(P + ":king:" + owner), GraphNodes.Group(() => kingName));
                    foreach (var castle in list) b.AddItem(GameUi.Id(castle, P), CastleNode(castle));
                    b.EndGroup();
                }
            }

            BuildNavigation(b);
        }

        private static NodeVtable CastleNode(ChallengeCastle castle)
            => GameUi.ItemNode(() => CastleName(castle),
                highlight: () => FocusCamera(castle),
                activate: () => Open(castle),
                state: () => CastleState(castle),
                look: () => IsDaily(castle) ? null : NineKingsAccess.Looks.Looks.Quest(castle.challenge));


        // The name the castle shows when pointed at.
        private static string CastleName(ChallengeCastle castle)
        {
            if (IsDaily(castle)) return LocalizationManager.GetTermTranslation("Challenge_Daily");
            if (castle.IsLockedInDemo()) return LocalizationManager.GetTermTranslation(global::Core.Global.GetAvailableInFullGame());
            return castle.challenge.LocalizedName;
        }

        // The stamp on a won castle: gold when won at Chaos.
        private static string CastleState(ChallengeCastle castle)
        {
            var stamp = castle._completedStamp;
            if (stamp == null || !stamp.gameObject.activeSelf) return null;
            var won = Loc.T("kings.difficulty_won");
            if (!IsDaily(castle) && castle.challenge != null
                && (castle.challenge.settings.WonDifficulties & ChallengeDifficultyFlags.Hardcore) != 0)
                won += ", " + ChallengeScreens.DifficultyName(ChallengeDifficulty.Hardcore);
            return won;
        }

        // As clicking the castle does (ChallengeCastle.TryShowcase), less its check that the mouse
        // isn't over a button.
        private static void Open(ChallengeCastle castle)
        {
            var ui = ChallengeScreens.Ui();
            if (ui == null || !ui.interactionEnabled || ChallengeUI.DifficultyScreen.blocksCastleInteraction
                || ChallengeUI.ChallengeShowcase.IsActive() || ChallengeUI.DailyShowcase.IsActive()) return;
            if (!castle.IsLockedInDemo() && !castle.IsChallengeUnlocked) return;
            global::Core.Audio.UI("ChallengeCastle_Click").Play();
            castle.Showcase();
        }

        // The map's camera (a Cinemachine camera, which the mod doesn't reference, so it is reached by
        // reflection) is moved onto the castle, as the game moves it onto the last quest played.
#if !IL2CPP
        private static readonly System.Reflection.FieldInfo MainCamera =
            typeof(ChallengeCameraController).GetField("mainCinemachine");
#endif

        private static void FocusCamera(ChallengeCastle castle)
        {
            var controller = ChallengeCameraController.instance;
#if IL2CPP
            // IL2CPP: the interop assemblies are all referenced, and a field is a property there.
            if (controller == null || ChallengeCameraController.FocusingOnFarCamera) return;
            Component camera = controller.mainCinemachine;
#else
            if (controller == null || MainCamera == null || ChallengeCameraController.FocusingOnFarCamera) return;
            var camera = MainCamera.GetValue(controller) as Component;
#endif
            if (camera == null) return;
            var position = castle.transform.position;
            position.z = camera.transform.position.z;
            camera.transform.position = position;
        }

        // ---- the map's buttons ----

        private static void BuildNavigation(GraphBuilder b)
        {
            var nav = ChallengeUI.NavigationUI;
            if (nav == null || !nav.isActiveAndEnabled) return;
            b.BeginStop("nav");
            b.AddItem(ControlId.Structural(P + ":won"), GraphNodes.Text(
                () => Loc.T("quest.completed", new { count = GameUi.Text(nav._challengeCounter) })));
            if (nav.m_DailyChallengesCounterObject != null && nav.m_DailyChallengesCounterObject.activeInHierarchy)
                b.AddItem(ControlId.Structural(P + ":daily_won"), GraphNodes.Text(
                    () => Loc.T("quest.daily_completed", new { count = GameUi.Text(nav.m_DailyChallengesCounterText) })));
            // The difficulty button shows the chosen difficulty as its icon.
            b.AddItem(GameUi.Id(nav._difficultyBtn, P), GameUi.ButtonNode(nav._difficultyBtn,
                () => GameUi.Text(nav._difficultyButtonText))
                .With(new NodeAnnouncement(() => ChallengeManager.globalSettings != null
                    ? ChallengeScreens.DifficultyName(ChallengeManager.globalSettings.SelectedDifficulty) : null,
                    live: true, kind: AnnouncementKinds.Value)));
            var view = nav._changeViewBtn;
            if (GameUi.Shown(view) != null)
                b.AddItem(GameUi.Id(view, P), GameUi.ButtonNode(view, () => GameUi.Label(view) ?? Loc.T("quest.change_view")));
            b.AddItem(GameUi.Id(nav._backBtn, P), GameUi.ButtonNode(nav._backBtn));
        }

        public override bool OnBack()
        {
            var ui = ChallengeScreens.Ui();
            var nav = ui != null ? ChallengeUI.NavigationUI : null;
            if (nav == null || !ui.interactionEnabled || !nav.isActiveAndEnabled) return false;
            GameUi.Press(nav._backBtn);
            return true;
        }
    }
}
