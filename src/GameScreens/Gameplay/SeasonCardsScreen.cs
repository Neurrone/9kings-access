using System.Collections.Generic;
using GameplayInterface;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The season's pool in a multiplayer run (GameplayUI_SeasonCardsScreen), opened from the shop's
    /// season cards button ("Season's Rainbow cards") or from the decree choice ("Season's decrees"),
    /// and named by that title. It is a grid on screen, three cards to a row, or the decrees in the
    /// game's grid, so it reads as a grid. A card reads as its name, type and description, and Space
    /// opens its page; a decree reads as its name and description, and selecting one shows it in the
    /// panel beside, as the game does. Back (and Escape) returns to the shop or the decree choice.
    /// </summary>
    public sealed class SeasonCardsScreen : PanelScreen<GameplayUI_SeasonCardsScreen>
    {
        private const string P = "season";
        private const int CardColumns = 3; // as the game lays the cards out (UpdateNavigations)

        public override string Key => "game.season_cards";
        public override int Layer => Layers.SubPanel; // over the shop or the decree choice

        protected override GameplayUI_SeasonCardsScreen Find()
            => GameplayUI.Instance != null ? GameplayUI.SeasonCardsScreen : null;

        protected override Button BackButton(GameplayUI_SeasonCardsScreen panel) => panel.m_BackButton;

        public override string ScreenName => GameUi.Text(Panel()?.m_ScreenTitle);

        public override void Build(GraphBuilder b)
        {
            var screen = Panel();
            if (screen == null) return;
            if (screen.m_ShowingDecrees) BuildDecrees(b, screen);
            else BuildCards(b, screen);
            b.BeginStop("back").AddItem(GameUi.Id(screen.m_BackButton, P), GameUi.ButtonNode(screen.m_BackButton));
        }

        private static void BuildCards(GraphBuilder b, GameplayUI_SeasonCardsScreen screen)
        {
            var cards = new List<Cards.SeasonCard>();
            if (screen.m_SeasonCards != null)
                foreach (var c in screen.m_SeasonCards)
                    if (c != null && c.gameObject.activeSelf && c.Card != null) cards.Add(c);
            if (cards.Count == 0) return;
            b.BeginStop("cards");
            GraphNodes.GridContext(b, GameUi.Text(screen.m_ScreenTitle));
            Grid(b, cards.Count, CardColumns, (i, x, y) =>
            {
                var card = cards[i];
                b.AddItem(GameUi.Id(card, P), GameUi.ItemNode(() => card.Card.ItemName,
                    highlight: () => GameUi.Highlight(card.gameObject),
                    details: () => CardReader.OpenCard(card.Card),
                    state: () => CardOffer.Type(card.Card),
                    tooltip: () => TextUtil.StripRichText(card.Card.GetDescription()),
                    position: GraphNodes.GridPosition(x, y),
                    look: () => NineKingsAccess.Looks.Looks.Card(card.Card)));
            });
            b.PopContext();
        }

        private static void BuildDecrees(GraphBuilder b, GameplayUI_SeasonCardsScreen screen)
        {
            var decrees = new List<MultiplayerHubInterface.MultiplayerHubUI_SeasonCardsScreen_Decree>();
            for (int i = 0; i < screen.m_ActiveDecreeCount && i < screen.m_Decrees.Count; i++)
            {
                var d = screen.m_Decrees[i];
                if (d != null && d.gameObject.activeSelf && d.policy != null) decrees.Add(d);
            }
            if (decrees.Count == 0) return;
            b.BeginStop("decrees");
            GraphNodes.GridContext(b, GameUi.Text(screen.m_ScreenTitle));
            int columns = Mathf.Max(1, screen.m_DecreesGrid != null ? screen.m_DecreesGrid.constraintCount : decrees.Count);
            Grid(b, decrees.Count, columns, (i, x, y) =>
            {
                var decree = decrees[i];
                var policy = decree.policy;
                b.AddItem(GameUi.Id(decree, P), GameUi.ItemNode(() => policy.ItemName,
                    highlight: () => GameUi.Highlight(decree.gameObject),
                    details: () =>
                    {
                        var result = policy.GetDescriptionResult();
                        DetailsScreen.Open(policy.ItemName, TextUtil.StripRichText(result.Description), CardReader.Mentions(result));
                    },
                    tooltip: () => TextUtil.StripRichText(policy.GetDescription()),
                    position: GraphNodes.GridPosition(x, y)));
            });
            b.PopContext();
        }

        // Lays items out in rows of `columns`, top row first, calling add(index, column, row) with 1, 1
        // at the bottom left.
        private static void Grid(GraphBuilder b, int count, int columns, System.Action<int, int, int> add)
        {
            int rows = (count + columns - 1) / columns;
            for (int r = 0; r < rows; r++)
            {
                b.StartRow(P + ":grid");
                for (int c = 0; c < columns; c++)
                {
                    int i = r * columns + c;
                    if (i >= count) break;
                    add(i, c + 1, rows - r);
                }
                b.EndRow();
            }
        }
    }
}
