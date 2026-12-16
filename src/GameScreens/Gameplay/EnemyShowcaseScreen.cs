using Core;
using GameplayInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The enemy showcase (GameplayUI_EnemyShowcase), "THESE ARE YOUR ENEMIES.", shown after the diplomat
    /// changes who is at war: a card for each enemy king, then Accept, which closes it. The cards are
    /// pictures of the kings, read as their names. The view has no back.
    /// </summary>
    public sealed class EnemyShowcaseScreen : PanelScreen<GameplayUI_EnemyShowcase>
    {
        private const string P = "enemies";

        public override string Key => "game.enemy_showcase";

        protected override GameplayUI_EnemyShowcase Find() => GameplayUI.Instance != null ? GameplayUI.EnemyShowcase : null;

        // Interactable once faded in, and no longer once Accept starts the fade out.
        public override bool IsActive()
        {
            var view = Panel();
            return view != null && view.m_CanvasGroup != null && view.m_CanvasGroup.interactable;
        }

        public override string ScreenName => DecisionViews.Term("GameplayUI_EnemyShowcase_Title");

        public override void Build(GraphBuilder b)
        {
            var view = Panel();
            if (view == null || Wave.Data == null) return;
            var kings = Wave.Data.EnemyKings;
            if (kings != null && kings.Count > 0)
            {
                b.BeginStop("kings");
                for (int i = 0; i < kings.Count; i++)
                {
                    var king = kings[i];
                    if (king == null || king.Scriptable == null) continue;
                    b.AddItem(ControlId.Structural(P + ":" + i), GraphNodes.Text(() => king.Scriptable.name)
                        .With(GraphNodes.Position(i + 1, kings.Count))
                        .WithLook(() => NineKingsAccess.Looks.Looks.King(king.Scriptable, "card")));
                }
            }
            if (GameUi.Shown(view._acceptBtn) != null)
                b.BeginStop("accept").AddItem(GameUi.Id(view._acceptBtn, P), GameUi.ButtonNode(view._acceptBtn));
        }
    }
}
