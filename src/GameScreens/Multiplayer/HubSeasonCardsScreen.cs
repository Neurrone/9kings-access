using System.Collections.Generic;
using Cards;
using I2.Loc;
using MultiplayerHubInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Multiplayer
{
    /// <summary>
    /// The season's rainbow cards and decrees (MultiplayerHubUI_SeasonCardsScreen), named by the shown
    /// page's title. The game turns between the two pages with arrows; here they are two tabs, and
    /// choosing one presses an arrow. The cards and the decrees are grids as the game lays them out
    /// (three cards to a row; the decrees in the grid's columns), read with coordinates, 1, 1 at the
    /// bottom left. A card reads its name, type and description, and Space opens its page; a decree
    /// reads its name and description (focusing it shows them on the page, as the game does), and
    /// Space opens it with the cards it mentions. Then the medals, the time left in the season and
    /// Back. Escape goes back to the hub, as the game's back does.
    /// </summary>
    public sealed class HubSeasonCardsScreen : PanelScreen<MultiplayerHubUI_SeasonCardsScreen>
    {
        private const string P = "mp.season";
        private const int CardColumns = 3; // as the game's own navigation lays the cards out
        private string _title;

        public override string Key => "mp.season_cards";
        public override int Layer => NineKingsAccess.Screens.Layers.Base;
        protected override MultiplayerHubUI_SeasonCardsScreen Find() => MultiplayerScreens.Sub<MultiplayerHubUI_SeasonCardsScreen>();
        protected override Button BackButton(MultiplayerHubUI_SeasonCardsScreen panel) => panel.m_BackButton;

        public override string ScreenName => Panel() is var p && p != null ? GameUi.Text(p.m_ScreenTitle) : null;

        public override void OnPush() => _title = null;

        public override void OnUpdate()
        {
            var panel = Panel();
            if (panel == null) return;
            var title = GameUi.Text(panel.m_ScreenTitle);
            if (_title != null && title != _title) Tts.Speak(title);
            _title = title;
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;

            b.BeginStop("tabs");
            AddTab(b, panel, false, "UI_RainbowSeason");
            AddTab(b, panel, true, "UI_DecreeSeason");

            if (panel.m_ShowingDecrees) BuildDecrees(b, panel);
            else BuildCards(b, panel);

            b.BeginStop("season");
            b.AddItem(ControlId.Structural(P + ":medals"), MultiplayerScreens.MedalsNode(panel.m_PlayerGoldText));
            b.AddItem(ControlId.Structural(P + ":timer"), GraphNodes.Text(() => GameUi.Text(panel.m_CountdownTimerText)));
            b.AddItem(GameUi.Id(panel.m_BackButton, P), GameUi.ButtonNode(panel.m_BackButton));
        }

        private static void AddTab(GraphBuilder b, MultiplayerHubUI_SeasonCardsScreen panel, bool decrees, string term)
        {
            var node = GraphNodes.Tab(() => LocalizationManager.GetTermTranslation(term),
                () => panel.m_ShowingDecrees == decrees,
                () => { if (panel.m_ShowingDecrees != decrees) GameUi.Press(panel.m_RightArrowButton); });
            node.OnFocus = () => GameUi.Highlight(panel.m_RightArrowButton.gameObject);
            b.AddItem(ControlId.Structural(P + ":tab:" + (decrees ? "decrees" : "cards")), node);
        }

        private static void BuildCards(GraphBuilder b, MultiplayerHubUI_SeasonCardsScreen panel)
        {
            var cards = new List<SeasonCard>();
            foreach (var card in panel.m_SeasonCards)
                if (card != null && card.gameObject.activeInHierarchy && card.Card != null) cards.Add(card);
            if (cards.Count == 0) return;
            b.BeginStop("cards");
            GraphNodes.GridContext(b, LocalizationManager.GetTermTranslation("UI_RainbowSeason"));
            AddGrid(b, cards.Count, CardColumns, i =>
            {
                var card = cards[i];
                return new KeyValuePair<Object, NodeVtable>(card, GameUi.ItemNode(() => card.Card.ItemName,
                    highlight: () => GameUi.Highlight(card.gameObject),
                    details: () => CardReader.OpenCard(card.Card),
                    state: () => LocalizationManager.GetTermTranslation(card.Card.GetTypeLocalizationKey()),
                    tooltip: () => TextUtil.StripRichText(card.Card.GetDescription()),
                    look: () => NineKingsAccess.Looks.Looks.Card(card.Card)));
            });
            b.PopContext();
        }

        private static void BuildDecrees(GraphBuilder b, MultiplayerHubUI_SeasonCardsScreen panel)
        {
            int count = Mathf.Min(panel.m_ActiveDecreeCount, panel.m_Decrees.Count);
            if (count == 0) return;
            int columns = Mathf.Max(1, panel.m_DecreesGrid.constraintCount);
            b.BeginStop("decrees");
            GraphNodes.GridContext(b, LocalizationManager.GetTermTranslation("UI_DecreeSeason"));
            AddGrid(b, count, columns, i =>
            {
                var decree = panel.m_Decrees[i];
                return new KeyValuePair<Object, NodeVtable>(decree, GameUi.ItemNode(() => decree.policy.ItemName,
                    highlight: () => GameUi.Highlight(decree.gameObject),
                    details: () =>
                    {
                        var result = decree.policy.GetDescriptionResult();
                        NineKingsAccess.Screens.DetailsScreen.Open(decree.policy.ItemName,
                            TextUtil.StripRichText(result.Description), CardReader.Mentions(result));
                    },
                    tooltip: () => TextUtil.StripRichText(decree.policy.GetDescription())));
            });
            b.PopContext();
        }

        // Items laid out left to right, top row first, in rows of the given width; the last row may be
        // short. Rows are counted from the bottom, so the top row has the highest number.
        private static void AddGrid(GraphBuilder b, int count, int columns, System.Func<int, KeyValuePair<Object, NodeVtable>> make)
        {
            int rows = (count + columns - 1) / columns;
            for (int row = 0; row < rows; row++)
            {
                b.StartRow("grid");
                for (int col = 0; col < columns; col++)
                {
                    int i = row * columns + col;
                    if (i >= count) break;
                    var item = make(i);
                    b.AddItem(GameUi.Id(item.Key, P), item.Value.With(GraphNodes.GridPosition(col + 1, rows - row)));
                }
                b.EndRow();
            }
        }
    }
}
