using Challenges;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Challenges
{
    /// <summary>
    /// The quest difficulty (ChallengeUI_DifficultyScreen), opened from the map's Difficulty button and
    /// named by its title. One stop: Knight, King and Chaos, each read with its description, the chosen
    /// one selected and focused first, as the game selects it. Enter chooses one and closes the
    /// screen; Chaos, until every quest is beaten, says how to unlock it and refuses, as in the game.
    /// Escape closes it, as the game's does.
    /// </summary>
    public sealed class QuestDifficultyScreen : PanelScreen<ChallengeUI_DifficultyScreen>
    {
        private const string P = "questdifficulty";

        public override string Key => "game.quests.difficulty";

        protected override ChallengeUI_DifficultyScreen Find()
            => ChallengeScreens.Ui() != null ? ChallengeUI.DifficultyScreen : null;

        public override string ScreenName
        {
            get
            {
                var panel = Panel();
                return panel != null ? GameUi.Text(panel.screenTitle) : null;
            }
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            var buttons = new[] { panel.knightDifficulty, panel.kingDifficulty, panel.chaosDifficulty };
            b.BeginStop("difficulties");
            for (int i = 0; i < buttons.Length; i++)
            {
                var option = buttons[i];
                if (option == null || !option.gameObject.activeInHierarchy) continue;
                var node = GraphNodes.ChoiceOption(() => GameUi.Text(option.difficultyName),
                    () => option.outline != null && option.outline.gameObject.activeSelf,
                    () => GameUi.Press(option.button),
                    GraphNodes.Position(i + 1, buttons.Length))
                    .With(GraphNodes.TooltipPart(() => GameUi.Text(option.difficultyDescription)));
                node.OnFocus = () => GameUi.Highlight(option.button.gameObject);
                b.AddItem(GameUi.Id(option, P), node);
                if (option.outline != null && option.outline.gameObject.activeSelf) b.SetStart(GameUi.Id(option, P));
            }
        }

        // The game's Escape (ChallengeManager.EscKey_Pressed) hides the screen.
        public override bool OnBack()
        {
            var panel = Panel();
            if (panel == null || !ChallengeUI.Instance.interactionEnabled) return false;
            panel.Hide();
            return true;
        }
    }
}
