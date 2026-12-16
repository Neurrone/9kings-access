using Challenges;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Challenges
{
    /// <summary>
    /// The screen shown on the map once every quest is beaten (ChallengeUI_QuestCompletionScreen),
    /// named by its title ("You have conquered the 9 Kingdoms!"), then its text and its "press any
    /// button" line. The game moves on at any key (Core.Input.AnyKeyDown, which focus mode lets through
    /// on this screen) to the summary, a text panel with Continue.
    /// </summary>
    public sealed class QuestCompletionScreen : PanelScreen<ChallengeUI_QuestCompletionScreen>
    {
        private const string P = "questcomplete";

        public override string Key => "game.quests.complete";
        public override int Layer => Layers.Modal;
        public override bool GameReadsAnyKey => true;

        protected override ChallengeUI_QuestCompletionScreen Find()
            => ChallengeScreens.Ui() != null ? ChallengeUI.QuestCompletionScreen : null;

        public override string ScreenName
        {
            get
            {
                var panel = Panel();
                return panel != null ? GameUi.Text(panel.m_TitleText) : null;
            }
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            b.BeginStop("text");
            b.AddItem(ControlId.Structural(P + ":text"), GraphNodes.Text(() => GameUi.Text(panel.m_DescriptionText)));
            b.AddItem(ControlId.Structural(P + ":continue"), GraphNodes.Text(() => GameUi.Text(panel.m_ContinueText)));
        }
    }
}
