using GameplayInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The prophet (GameplayUI_ProphetView), shown in a Prophet year, titled "Blessing". It has two
    /// pages. The first types out the prophet's words ("Milord, the prophet has foreseen a blessing in 9
    /// years.") and then shows Continue; the words are read once whole. The second spins through the
    /// blessings and stops on one: its name and what it does are read once it stops, then Accept and
    /// the reroll with its cost, and the gold. The blessing's text ends with the plots it has picked
    /// (<see cref="BlessingPlots"/>). A reroll says the new blessing. After Accept the view fades and
    /// the game marks the blessing's plots on the kingdom. The view has no back.
    /// </summary>
    public sealed class ProphetScreen : PanelScreen<GameplayUI_ProphetView>
    {
        private const string P = "prophet";
        private static readonly ControlId IntroId = ControlId.Structural(P + ":intro");
        private static readonly ControlId BlessingId = ControlId.Structural(P + ":blessing");

        private readonly DecisionViews.Reveal _intro = new DecisionViews.Reveal();
        private readonly DecisionViews.Reveal _blessing = new DecisionViews.Reveal();

        public override string Key => "game.prophet";

        protected override GameplayUI_ProphetView Find() => GameplayUI.Instance != null ? GameplayUI.ProphetView : null;

        public override bool IsActive()
        {
            var view = Panel();
            if (view == null || !GameplayUI_ProphetView.OnScreen || view.m_Screen01 == null || view.m_Screen02 == null) return false;
            var group = view.GetComponent<CanvasGroup>();
            if (group != null && group.alpha <= 0f) return false;
            // Accepting fades the view out to show the blessing's plots.
            return view.m_Screen01.gameObject.activeInHierarchy
                || (view.m_Screen02.gameObject.activeInHierarchy && !view.m_Screen02._hasContinued);
        }

        public override string ScreenName => DecisionViews.Term("Blessing_Title");

        public override void OnPop()
        {
            _intro.Reset();
            _blessing.Reset();
        }

        public override void Build(GraphBuilder b)
        {
            var view = Panel();
            if (view == null || view.m_Screen01 == null || view.m_Screen02 == null) return;
            b.BeginStop("prophet");
            var first = view.m_Screen01;
            if (first.gameObject.activeInHierarchy)
            {
                if (GameUi.Shown(first.ContinueBtn) != null)
                {
                    b.AddItem(IntroId, GraphNodes.Text(() => GameUi.Text(first.Description)));
                    b.AddItem(GameUi.Id(first.ContinueBtn, P), GameUi.ButtonNode(first.ContinueBtn));
                }
                return;
            }
            var second = view.m_Screen02;
            if (!second.gameObject.activeInHierarchy || !second.Name.gameObject.activeInHierarchy) return;
            b.AddItem(BlessingId, GameUi.ItemNode(() => GameUi.Text(second.Name),
                highlight: () => GameUi.Highlight(second.Icon.gameObject),
                tooltip: () => WithPlots(GameUi.Text(second.Description), view),
                look: () => NineKingsAccess.Looks.Looks.Blessing(second.Icon.sprite)));
            if (GameUi.Shown(second.ContinueBtn) != null)
                b.AddItem(GameUi.Id(second.ContinueBtn, P), GameUi.ButtonNode(second.ContinueBtn));
            if (GameUi.Shown(view.m_RerollBtn) != null)
                b.AddItem(GameUi.Id(view.m_RerollBtn, P), DecisionViews.Reroll(view.m_RerollBtn, view._rerollText, view._freeRerollText,
                    () => Blessing(view), "prophet.reroll"));
            b.AddItem(ControlId.Structural(P + ":gold"), DecisionViews.Gold());
        }

        // The blessing on offer, its name, what it does and its plots, as said after a reroll.
        private static string Blessing(GameplayUI_ProphetView view)
            => GameUi.Text(view.m_Screen02.Name) + ". " + WithPlots(GameUi.Text(view.m_Screen02.Description), view);

        // The plots the blessing on offer has picked (each reroll picks again), which the game marks
        // on the kingdom only after Accept.
        private static string WithPlots(string description, GameplayUI_ProphetView view)
        {
            var plots = BlessingPlots.Describe(view.SelectedBlessing);
            return plots == null ? description : description + " " + plots;
        }

        public override void OnUpdate()
        {
            var view = Panel();
            if (view == null || view.m_Screen01 == null || view.m_Screen02 == null) return;
            var first = view.m_Screen01;
            _intro.Tick(first.gameObject.activeInHierarchy && GameUi.Shown(first.ContinueBtn) != null, IntroId);
            var second = view.m_Screen02;
            _blessing.Tick(second.gameObject.activeInHierarchy && second.Name.gameObject.activeInHierarchy, BlessingId);
        }
    }
}
