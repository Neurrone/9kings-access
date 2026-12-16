using System.Collections.Generic;
using Cards;
using Core;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The pick after a battle (GameplayUI_ShopView): "Battle Won, Pick Your Loot", "Battle Lost, Pick
    /// Your Spoil", or the Jack of Rainbows' gift, named by the title the game shows. The first stop is
    /// the cards on offer, left to right; Enter takes one through the card's own submit, which ends the
    /// pick. The second stop is the buttons: the reroll with its cost (and the free rerolls left, when
    /// the game shows them), the season cards in multiplayer, and the eye that shows the kingdom
    /// instead (worded with the game's "View Base"); then the gold. While the kingdom is shown the pick
    /// is hidden and this screen is off; the kingdom screen offers the way back (<see cref="OfferView"/>).
    /// The game has no back on this screen, so Escape does nothing.
    /// </summary>
    public sealed class ShopScreen : PanelScreen<GameplayUI_ShopView>
    {
        private const string P = "shop";

        public override string Key => "game.shop";

        protected override GameplayUI_ShopView Find() => GameplayUI.Instance != null ? GameplayUI.ShopView : null;

        public override bool IsActive() => Open() != null;

        /// <summary>The pick while its cards are shown (not hidden to show the kingdom or the season cards).</summary>
        internal static GameplayUI_ShopView Open()
        {
            var shop = GameplayUI.Instance != null ? GameUi.Shown(GameplayUI.ShopView) : null;
            return shop != null && shop.m_ShopOn && !shop.m_ShowingSeasonCardsScreen ? shop : null;
        }

        public override string ScreenName => OfferView.Title(Open()?.m_Title);

        public override void Build(GraphBuilder b)
        {
            var shop = Open();
            if (shop == null || shop.m_Cards == null) return;
            var cards = shop.m_Cards;
            b.BeginStop("cards");
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null || card.Card == null) continue;
                var id = ControlId.Structural(P + ":card:" + i);
                b.AddItem(id, CardOffer.Node(card, GraphNodes.Position(i + 1, cards.Count), activate: () => Take(card)));
            }

            b.BeginStop("buttons");
            b.AddItem(GameUi.Id(shop.m_RerollButton, P), GameUi.ButtonNode(shop.m_RerollButton,
                label: () => DecisionViews.RerollLabel(Loc.T("shop.reroll"), shop._rerollTxt),
                tooltip: () => GameUi.Shown(shop._freeRerollsTxt) != null ? GameUi.Text(shop._freeRerollsTxt) : null,
                activate: () => Reroll(shop)));
            if (GameUi.Shown(shop.m_SeasonCardsButton) != null)
                b.AddItem(GameUi.Id(shop.m_SeasonCardsButton, P), GameUi.ButtonNode(shop.m_SeasonCardsButton,
                    label: () => OfferView.LabelOr(shop.m_SeasonCardsButton, "UI_RainbowSeason")));
            b.AddItem(GameUi.Id(shop.m_ChangeViewButton, P), GameUi.ButtonNode(shop.m_ChangeViewButton,
                label: () => LocalizationManager.GetTermTranslation("UI_ViewBase")));
            b.AddItem(ControlId.Structural(P + ":gold"), DecisionViews.Gold());
        }

        private static void Take(HandCard card)
        {
            var name = card.Card.ItemName;
            GameUi.Submit(card.gameObject);
            Tts.Speak(Loc.T("shop.taken", new { item = name }), interrupt: true);
        }

        // The game deals the new cards at once; say them, or say why nothing happened.
        private static void Reroll(GameplayUI_ShopView shop)
        {
            var before = new List<HandCard>(shop.m_Cards.ToManaged());
            GameUi.Press(shop.m_RerollButton);
            if (shop.m_Cards.Count > 0 && before.Count > 0 && shop.m_Cards[0] == before[0])
            {
                Tts.Speak(Loc.T("shop.not_enough_gold"), interrupt: true);
                return;
            }
            var names = new List<string>();
            foreach (var card in shop.m_Cards)
                if (card != null && card.Card != null) names.Add(card.Card.ItemName);
            Tts.Speak(string.Join(", ", names), interrupt: true);
        }
    }
}
