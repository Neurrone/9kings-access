using System;
using Cards;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// A card the game offers to take (the loot after a battle, the merchant's wares, a prophet's or a
    /// diplomat's cards), shown as a HandCard that runs its click event when submitted.
    /// </summary>
    internal static class CardOffer
    {
        /// <summary>A card's type in the game's words ("Troop", "Building").</summary>
        public static string Type(Core.Itens.CardSo card)
            => card != null ? LocalizationManager.GetTermTranslation(card.GetTypeLocalizationKey()) : null;

        /// <summary>An offered card: its name, then <paramref name="state"/> (default its type), its
        /// description and its position. Enter takes it through the card's own submit
        /// (HandCard.OnSubmit, the click a mouse or gamepad makes); Space opens its page with the stats
        /// its popup shows. Focus selects it, as the game's own cursor does.</summary>
        public static NodeVtable Node(HandCard card, NodeAnnouncement position, Func<string> state = null,
            Func<bool> enabled = null, Action activate = null)
            => GameUi.ItemNode(() => card.Card != null ? card.Card.ItemName : null,
                highlight: () => GameUi.Highlight(card.gameObject),
                activate: activate ?? (() => GameUi.Submit(card.gameObject)),
                details: () => CardReader.OpenCard(card.Card, card.Popup),
                state: state ?? (() => Type(card.Card)),
                tooltip: () => card.Card != null ? TextUtil.StripRichText(card.Card.GetDescription()) : null,
                enabled: enabled,
                position: position,
                look: () => NineKingsAccess.Looks.Looks.Card(card.Card));
    }
}
