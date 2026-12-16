using GameplayInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The diplomat (GameplayUI_DiplomatView), shown in a Diplomacy or War Diplomacy year, and for
    /// Sabotage; titled "Diplomat" (or "Sabotage" in multiplayer). It has two pages. The first types out
    /// the diplomat's words ("Milord, our diplomats can now make peace with an enemy King.") and then
    /// shows Continue; the words are read once whole. The second asks "Choose a king to make peace
    /// with" (or wage war against, or eliminate) over two king cards: Enter on one picks it, through the
    /// card's own submit, Space opens it in the compendium as its face does. Then the reroll, read as
    /// "Reroll kings" with its cost, the eye button that hides the view to show the
    /// kingdom (the kingdom screen then offers the way back), and the gold. Outside multiplayer the
    /// last stop is every king's face, read with "War" for the kings at war with you; Enter opens the
    /// king in the compendium, as clicking the face does. The view has no back.
    /// </summary>
    public sealed class DiplomatScreen : PanelScreen<GameplayUI_DiplomatView>
    {
        private const string P = "diplomat";
        private static readonly ControlId IntroId = ControlId.Structural(P + ":intro");

        private readonly DecisionViews.Reveal _intro = new DecisionViews.Reveal();

        public override string Key => "game.diplomat";

        protected override GameplayUI_DiplomatView Find() => GameplayUI.Instance != null ? GameplayUI.DiplomatView : null;

        public override bool IsActive()
        {
            var view = Panel();
            if (view == null || !GameplayUI_DiplomatView.OnScreen || !view.m_DiplomatOn) return false;
            if (GameplayUI.Compendium != null && GameplayUI.Compendium.IsActive()) return false;
            return First(view) || Second(view);
        }

        private static bool First(GameplayUI_DiplomatView view)
            => view.screen01 != null && view.m_Screen01 != null && view.m_Screen01.activeInHierarchy;

        private static bool Second(GameplayUI_DiplomatView view)
            => view.screen02 != null && view.m_Screen02 != null && view.m_Screen02.activeInHierarchy;

        public override string ScreenName
        {
            get
            {
                var view = Panel();
                if (view == null) return null;
                if (Second(view)) return GameUi.Text(view.screen02.Title);
                return First(view) ? GameUi.Text(view.screen01.Title) : null;
            }
        }

        public override void OnPop() => _intro.Reset();

        public override void Build(GraphBuilder b)
        {
            var view = Panel();
            if (view == null) return;
            if (First(view))
            {
                var first = view.screen01;
                if (GameUi.Shown(first.ContinueBtn) == null) return;
                b.BeginStop("intro");
                b.AddItem(IntroId, GraphNodes.Text(() => GameUi.Text(first.Subtitle)));
                b.AddItem(GameUi.Id(first.ContinueBtn, P), GameUi.ButtonNode(first.ContinueBtn));
                return;
            }
            if (!Second(view)) return;
            var second = view.screen02;

            b.BeginStop("kings");
            b.AddItem(ControlId.Structural(P + ":subtitle"), GraphNodes.Text(() => GameUi.Text(second.Subtitle)));
            var cards = second.m_Cards;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null) continue;
                b.AddItem(GameUi.Id(card, P), GameUi.ItemNode(() => GameUi.Text(card.Title),
                    highlight: () => GameUi.Highlight(card.gameObject),
                    activate: () => GameUi.Submit(card.gameObject),
                    details: () => OpenKing(view, second, card),
                    position: GraphNodes.Position(i + 1, cards.Count))
                    .WithLook(() => CardLook(card)));
            }

            b.BeginStop("buttons");
            if (GameUi.Shown(view._rerollBtn) != null)
                b.AddItem(GameUi.Id(view._rerollBtn, P), DecisionViews.Reroll(view._rerollBtn, view._rerollTxt, view._freeRerollTxt,
                    () => Offer(second), "diplomat.reroll"));
            if (GameUi.Shown(second.ChangeViewBtn) != null)
                b.AddItem(GameUi.Id(second.ChangeViewBtn, P), DecisionViews.ViewBase(second.ChangeViewBtn));
            b.AddItem(ControlId.Structural(P + ":gold"), DecisionViews.Gold());

            BuildFaces(b, view, second);
        }

        // Every king's face down the left, a sword beside those at war with you; each opens its king in
        // the compendium.
        private static void BuildFaces(GraphBuilder b, GameplayUI_DiplomatView view, GameplayUI_DiplomatView.Screen02 second)
        {
            if (view.m_EnemyKingFacesHolder == null || !view.m_EnemyKingFacesHolder.gameObject.activeInHierarchy) return;
            var faces = second.m_EnemyKingFaces;
            if (faces == null || faces.Count == 0) return;
            b.BeginStop("faces").PushContext(DecisionViews.Term("UI_Kings"));
            for (int i = 0; i < faces.Count; i++)
            {
                var face = faces[i];
                if (face == null || face.king == null || face.king.King == null || face._button == null) continue;
                var king = face.king.King;
                b.AddItem(GameUi.Id(face, P), GameUi.ItemNode(() => king.name,
                    highlight: () => GameUi.Highlight(face._button.gameObject),
                    activate: () => GameUi.Press(face._button),
                    state: () => face._battleIndicatorHolder != null && face._battleIndicatorHolder.activeSelf
                        ? DecisionViews.Term("UI_War") : null,
                    position: GraphNodes.Position(i + 1, faces.Count))
                    .WithLook(() => NineKingsAccess.Looks.Looks.King(king, "face")));
            }
            b.PopContext();
        }

        // A sabotage shows the king's damaged rebellion card (as DiplomatV2Card.Setup draws it).
        private static string CardLook(DiplomatV2Card card)
        {
            var king = card.King?.Scriptable;
            bool rebellion = card.Type == GameplayUI_DiplomatView.DiplomatType.Sabotage && king != null && king.RebellionCard != null;
            return NineKingsAccess.Looks.Looks.King(king, rebellion ? "rebellion" : "card");
        }

        // Space on an offered king opens it in the compendium, through its face down the left (the
        // faces are not shown in multiplayer, and then there is nothing to open).
        private static void OpenKing(GameplayUI_DiplomatView view, GameplayUI_DiplomatView.Screen02 second, DiplomatV2Card card)
        {
            if (card.King == null || view.m_EnemyKingFacesHolder == null || !view.m_EnemyKingFacesHolder.gameObject.activeInHierarchy) return;
            foreach (var face in second.m_EnemyKingFaces)
                if (face != null && face.king != null && face.king.King == card.King.Scriptable && GameUi.Shown(face._button) != null)
                {
                    GameUi.Press(face._button);
                    return;
                }
        }

        // The kings on offer, as said after a reroll.
        private static string Offer(GameplayUI_DiplomatView.Screen02 second)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var card in second.m_Cards)
                if (card != null) names.Add(GameUi.Text(card.Title));
            return string.Join(", ", names);
        }

        public override void OnUpdate()
        {
            var view = Panel();
            if (view == null) return;
            _intro.Tick(First(view) && GameUi.Shown(view.screen01.ContinueBtn) != null, IntroId);
        }
    }
}
