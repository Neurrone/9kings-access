using Challenges;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Challenges
{
    /// <summary>
    /// A quest's page (ChallengeUI_ChallengeShowcase), opened from its castle and named by the quest.
    /// Stops, focus starting on Play as in the game: Play and Close; then the page: the king whose quest
    /// it is, the story, the stamps for the difficulties won (King, and Chaos in gold), the conditions
    /// under their title, one line each, and the enemy kings, whose faces the page shows, by name.
    /// Play starts the quest at the difficulty chosen on the map. Escape closes the page, as the game's
    /// does.
    /// </summary>
    public sealed class QuestShowcaseScreen : PanelScreen<ChallengeUI_ChallengeShowcase>
    {
        private const string P = "quest";
        private static readonly GameUi.ChildrenLookup<UnityEngine.UI.Image> _faces = new GameUi.ChildrenLookup<UnityEngine.UI.Image>();

        public override string Key => "game.quests.showcase";

        protected override ChallengeUI_ChallengeShowcase Find()
            => ChallengeScreens.Ui() != null ? ChallengeUI.ChallengeShowcase : null;

        protected override Button BackButton(ChallengeUI_ChallengeShowcase panel) => panel.closeBtn;

        public override bool IsActive()
        {
            var panel = Panel();
            return panel != null && panel._currentChallenge != null;
        }

        // The quest's picture, the page's large one.
        public override string Scene => NineKingsAccess.Looks.Looks.Quest(Panel()?._currentChallenge);

        public override string ScreenName
        {
            get
            {
                var panel = Panel();
                return panel != null ? GameUi.Text(panel.challengeNameText) : null;
            }
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null || panel._currentChallenge == null) return;

            b.BeginStop("buttons");
            b.AddItem(GameUi.Id(panel.playBtn, P), GameUi.ButtonNode(panel.playBtn));
            b.AddItem(GameUi.Id(panel.closeBtn, P), GameUi.ButtonNode(panel.closeBtn,
                () => GameUi.Label(panel.closeBtn) ?? Loc.T("action.close")));
            b.SetStart(GameUi.Id(panel.playBtn, P));

            b.BeginStop("quest");
            System.Func<string> picture = () => NineKingsAccess.Looks.Looks.Quest(panel._currentChallenge);
            b.AddItem(ControlId.Structural(P + ":king"), GraphNodes.Text(() => GameUi.Text(panel.kingNameText)).WithLook(picture));
            b.AddItem(ControlId.Structural(P + ":story"), GraphNodes.Text(() => GameUi.Text(panel.challengeDescriptionText)).WithLook(picture));
            if (panel.normalStamp.gameObject.activeSelf || panel.goldenStamp.gameObject.activeSelf)
                b.AddItem(ControlId.Structural(P + ":won"), GraphNodes.Text(() => Won(panel)));

            var conditions = ChallengeScreens.Lines(panel.conditionsDescriptionText.text);
            if (conditions.Count > 0)
            {
                b.PushContext(GameUi.Text(panel.conditionsTitleText));
                for (int i = 0; i < conditions.Count; i++)
                {
                    var line = conditions[i];
                    b.AddItem(ControlId.Structural(P + ":condition:" + i), GraphNodes.Text(() => line));
                }
                b.PopContext();
            }

            var enemies = ChallengeScreens.KingsShown(panel.kingFacesHolder, _faces);
            if (enemies.Count > 0)
            {
                b.PushContext(LocalizationManager.GetTermTranslation("Text_Enemies"));
                for (int i = 0; i < enemies.Count; i++)
                {
                    var king = enemies[i];
                    b.AddItem(ControlId.Structural(P + ":enemy:" + i), GraphNodes.Text(() => king.name)
                        .WithLook(() => NineKingsAccess.Looks.Looks.King(king, "face")));
                }
                b.PopContext();
            }
        }

        // The stamps: won at King, won at Chaos (gold).
        private static string Won(ChallengeUI_ChallengeShowcase panel)
        {
            var at = new System.Collections.Generic.List<string>();
            if (panel.normalStamp.gameObject.activeSelf) at.Add(ChallengeScreens.DifficultyName(ChallengeDifficulty.Normal));
            if (panel.goldenStamp.gameObject.activeSelf) at.Add(ChallengeScreens.DifficultyName(ChallengeDifficulty.Hardcore));
            return Loc.T("kings.difficulty_won") + ", " + string.Join(", ", at);
        }
    }
}
