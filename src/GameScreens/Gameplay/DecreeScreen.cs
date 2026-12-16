using System.Collections.Generic;
using GameplayInterface;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The royal decree choice (GameplayUI_PolicyView), shown in a Royal Council year: "Choose a royal
    /// decree:" over three or more decree cards. The first stop is the decrees, each read as its name
    /// and what it does; Enter takes it, through the card's own submit, and Space opens its text with
    /// the cards it mentions (what hovering the card's links shows). The second stop is the buttons
    /// under the cards: the reroll with its cost, Season's decrees in multiplayer, the eye button that
    /// hides the view to show the kingdom (the kingdom screen then offers the way back), and the gold.
    /// Then the decrees already in play, shown beside the view. The view has no back.
    /// </summary>
    public sealed class DecreeScreen : PanelScreen<GameplayUI_PolicyView>
    {
        private const string P = "decree";

        public override string Key => "game.decree";

        protected override GameplayUI_PolicyView Find() => GameplayUI.Instance != null ? GameplayUI.PolicyView : null;

        public override bool IsActive()
        {
            var view = Panel();
            return view != null && view.m_PolicyOn && !view.m_ShowingSeasonDecreesScreen;
        }

        /// <summary>The view's title, "Choose a royal decree:".</summary>
        public static string Title() => DecisionViews.Term("GameplayUI_PolicyView_Title");

        public override string ScreenName => Title();

        public override void Build(GraphBuilder b)
        {
            var view = Panel();
            if (view == null || view.m_Cards == null) return;

            b.BeginStop("decrees");
            var cards = view.m_Cards;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null || card.Policy == null) continue;
                var policy = card.Policy;
                b.AddItem(GameUi.Id(card, P), GameUi.ItemNode(() => policy.ItemName,
                    highlight: () => GameUi.Highlight(card.gameObject),
                    activate: () => GameUi.Submit(card.gameObject),
                    details: () =>
                    {
                        var result = policy.GetDescriptionResult();
                        DetailsScreen.Open(policy.ItemName, TextUtil.StripRichText(result.Description), CardReader.Mentions(result));
                    },
                    tooltip: () => TextUtil.StripRichText(policy.GetDescription()),
                    position: GraphNodes.Position(i + 1, cards.Count),
                    look: () => NineKingsAccess.Looks.Looks.Decree(policy)));
            }

            b.BeginStop("buttons");
            if (GameUi.Shown(view._rerollBtn) != null)
                b.AddItem(GameUi.Id(view._rerollBtn, P), DecisionViews.Reroll(view._rerollBtn, view._rerollTxt, view._freeRerollTxt, () => Offer(view), "decree.reroll"));
            if (GameUi.Shown(view.m_SeasonDecreesButton) != null)
                b.AddItem(GameUi.Id(view.m_SeasonDecreesButton, P), GameUi.ButtonNode(view.m_SeasonDecreesButton,
                    () => DecisionViews.Term("UI_DecreeSeason")));
            if (GameUi.Shown(view.m_ChangeViewButton) != null)
                b.AddItem(GameUi.Id(view.m_ChangeViewButton, P), DecisionViews.ViewBase(view.m_ChangeViewButton));
            b.AddItem(ControlId.Structural(P + ":gold"), DecisionViews.Gold());

            Hud.BuildPolicies(b);
        }

        // The decrees on offer, by name, as said after a reroll.
        private static string Offer(GameplayUI_PolicyView view)
        {
            var names = new List<string>();
            foreach (var card in view.m_Cards)
                if (card != null && card.Policy != null) names.Add(card.Policy.ItemName);
            return string.Join(", ", names);
        }
    }
}
