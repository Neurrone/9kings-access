using System.Collections.Generic;
using Cards;
using Core;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The merchant (GameplayUI_MerchantView), named "MERCHANT" as the game titles it. Its wares sit in
    /// two rows, so the first stop is a grid named after the store ("Jack of Arms"), 1, 1 at the bottom
    /// left. Each card reads its name, its price in gold, its description; Enter buys it through the
    /// card's own submit, and a bought card's slot reads as empty. A full hand or too little gold is
    /// said, where the game only plays a sound (and shows "Max Cards"). The second stop is the buttons:
    /// Reroll merchant (another store) and Reroll stock (new cards from this one), each with its price,
    /// Leave, and the eye that shows the kingdom instead (the game's "View Base"); then the gold. Escape
    /// leaves, as the game's Back does here. While the kingdom is shown this screen is off and the
    /// kingdom screen offers the way back (<see cref="OfferView"/>).
    /// </summary>
    public sealed class MerchantScreen : PanelScreen<GameplayUI_MerchantView>
    {
        private const string P = "merchant";

        public override string Key => "game.merchant";

        protected override GameplayUI_MerchantView Find() => GameplayUI.Instance != null ? GameplayUI.MerchantView : null;

        protected override Button BackButton(GameplayUI_MerchantView panel) => panel._continueBtn;

        public override bool IsActive() => Open() != null;

        private static GameplayUI_MerchantView Open()
        {
            var merchant = GameplayUI.Instance != null ? GameUi.Shown(GameplayUI.MerchantView) : null;
            return merchant != null && merchant.m_ShopOn ? merchant : null;
        }

        public override bool OnBack()
        {
            var merchant = Open();
            if (merchant == null) return false;
            GameUi.Press(merchant._continueBtn);
            return true;
        }

        public override string ScreenName => OfferView.Title(Open()?.m_Title);

        private static TMP_Text StoreTitle(GameplayUI_MerchantView merchant) => merchant.Q("StoreTitle").Get<TMP_Text>();

        public override void Build(GraphBuilder b)
        {
            var merchant = Open();
            if (merchant == null || merchant.m_Cards == null) return;
            BuildCards(b, merchant);

            b.BeginStop("buttons");
            var storeTitle = StoreTitle(merchant);
            if (GameUi.Shown(merchant._storeRerollBtn) != null)
                b.AddItem(GameUi.Id(merchant._storeRerollBtn, P), GameUi.ButtonNode(merchant._storeRerollBtn,
                    label: () => DecisionViews.RerollLabel(Loc.T("merchant.reroll_merchant"), merchant._storeRerollTxt),
                    tooltip: () => GameUi.Shown(merchant._freeStoreRerollTxt) != null ? GameUi.Text(merchant._freeStoreRerollTxt) : null,
                    activate: () => Reroll(merchant, merchant._storeRerollBtn, true)));
            if (GameUi.Shown(merchant._rerollBtn) != null)
                b.AddItem(GameUi.Id(merchant._rerollBtn, P), GameUi.ButtonNode(merchant._rerollBtn,
                    label: () => DecisionViews.RerollLabel(Loc.T("merchant.reroll_stock"), merchant._rerollTxt),
                    tooltip: () => GameUi.Shown(merchant._freeRerollTxt) != null ? GameUi.Text(merchant._freeRerollTxt) : null,
                    activate: () => Reroll(merchant, merchant._rerollBtn, false)));
            b.AddItem(GameUi.Id(merchant._continueBtn, P), GameUi.ButtonNode(merchant._continueBtn));
            b.AddItem(GameUi.Id(merchant._changeViewBtn, P), GameUi.ButtonNode(merchant._changeViewBtn,
                label: () => LocalizationManager.GetTermTranslation("UI_ViewBase")));
            b.AddItem(ControlId.Structural(P + ":gold"), DecisionViews.Gold());
        }

        // The cards fill the game's slots in order, the top row first: the first half of the slots
        // across the top, the rest across the bottom. A slot whose card was bought stays in the grid as
        // empty, so the rows keep their shape.
        private static void BuildCards(GraphBuilder b, GameplayUI_MerchantView merchant)
        {
            var cards = merchant.m_Cards;
            int slots = merchant.m_Positions != null ? merchant.m_Positions.Length : cards.Count;
            int columns = System.Math.Max(1, slots / 2);
            int rows = slots > columns ? 2 : 1;
            var shown = new Dictionary<UnityEngine.Vector2Int, ControlId>();
            b.BeginStop("cards");
            GraphNodes.GridContext(b, GameUi.Text(StoreTitle(merchant)));
            for (int i = 0; i < slots; i++)
            {
                var card = i < cards.Count ? cards[i] : null;
                int row = i < columns ? 0 : 1; // from the top
                var cell = new UnityEngine.Vector2Int(row == 0 ? i + 1 : i - columns + 1, rows - row);
                var id = ControlId.Structural(P + ":card:" + i);
                shown[cell] = id;
                b.AddNode(id, card != null && card.Card != null && card.Enabled
                    ? CardNode(merchant, card, cell)
                    : GameUi.ItemNode(() => Loc.T("game.plot_empty"), highlight: null,
                        position: GraphNodes.GridPosition(cell.x, cell.y)));
            }
            foreach (var pair in shown)
            {
                Link(b, shown, pair.Key, 0, 1, GraphDir.Up);
                Link(b, shown, pair.Key, 0, -1, GraphDir.Down);
                Link(b, shown, pair.Key, -1, 0, GraphDir.Left);
                Link(b, shown, pair.Key, 1, 0, GraphDir.Right);
            }
            b.PopContext();
        }

        private static void Link(GraphBuilder b, Dictionary<UnityEngine.Vector2Int, ControlId> shown,
            UnityEngine.Vector2Int from, int dx, int dy, GraphDir dir)
        {
            for (int step = 1; step <= 8; step++)
            {
                ControlId to;
                if (shown.TryGetValue(new UnityEngine.Vector2Int(from.x + dx * step, from.y + dy * step), out to))
                {
                    b.Connect(shown[from], dir, to);
                    return;
                }
            }
        }

        private static NodeVtable CardNode(GameplayUI_MerchantView merchant, MerchantCard card, UnityEngine.Vector2Int cell)
            => GameUi.ItemNode(() => card.Card.ItemName,
                highlight: () => GameUi.Highlight(card.gameObject),
                activate: () => Buy(merchant, card),
                details: () => CardReader.OpenCard(card.Card, card.Popup),
                state: () => Loc.T("merchant.price", new
                {
                    price = GameUi.Text(card.Price),
                    gold = LocalizationManager.GetTermTranslation("UI_Custom_Conditions_Gold"),
                }),
                tooltip: () => TextUtil.StripRichText(card.Card.GetDescription()),
                position: GraphNodes.GridPosition(cell.x, cell.y),
                look: () => NineKingsAccess.Looks.Looks.Card(card.Card));

        // Buying through the card's own submit; the game only plays a sound when it refuses.
        private static void Buy(GameplayUI_MerchantView merchant, MerchantCard card)
        {
            var name = card.Card.ItemName;
            bool handFull = !GameplayUI.HandCards.CanCreateNewCard();
            GameUi.Submit(card.gameObject);
            if (!card.Enabled)
                Tts.Speak(Loc.T("merchant.bought", new { item = name }), interrupt: true);
            else if (handFull)
                Tts.Speak(LocalizationManager.GetTermTranslation("Popup_MaxCards"), interrupt: true);
            else
                Tts.Speak(Loc.T("shop.not_enough_gold"), interrupt: true);
        }

        // A reroll deals new cards at once (and the store's reroll a new store); say them, or say why
        // nothing happened.
        private static void Reroll(GameplayUI_MerchantView merchant, Button button, bool store)
        {
            var first = merchant.m_Cards.Count > 0 ? merchant.m_Cards[0] : null;
            GameUi.Press(button);
            if (merchant.m_Cards.Count > 0 && merchant.m_Cards[0] == first)
            {
                Tts.Speak(Loc.T("shop.not_enough_gold"), interrupt: true);
                return;
            }
            var names = new List<string>();
            if (store) names.Add(GameUi.Text(StoreTitle(merchant)));
            foreach (var card in merchant.m_Cards)
                if (card != null && card.Card != null) names.Add(card.Card.ItemName);
            Tts.Speak(string.Join(", ", names), interrupt: true);
        }
    }
}
