using System.Collections.Generic;
using Cards;
using Core.Itens;
using I2.Loc;
using KingSelectionUI;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.KingSelect
{
    /// <summary>
    /// The Joker's page (KingSelection_JokerPreview), where the player builds the Joker's deck, named
    /// by the king. Stops:
    /// the deck, a 3 by 3 grid of slots (1, 1 at the bottom left; the base goes in the top left), each
    /// read as its card and type, or empty, and locked until the base is in; the cards to choose from,
    /// named by what the game asks for ("Add one base card to your deck." while the base is missing,
    /// "Add 8 king cards to your deck." after), with the king whose cards they are first, which Left
    /// and Right change; once the deck is full, Perks, Conditions and Play; the three save slots, the
    /// loaded one selected; the previous and next king arrows (with a full deck), Reset and Back.
    ///
    /// The game builds the deck by dragging cards into the slots. Here, Enter on a card picks it up
    /// and moves to the first slot it can go in; Enter on a slot puts it there through the game's own
    /// drop (KingSelection_JokerPreview.HandleDragDropped), with the game's rules: the base only in its
    /// slot, a card from the hand replacing the one there, and a card from another slot swapping with
    /// it. Enter on a filled slot picks its card up; Delete takes it out of the deck, as dropping it
    /// away from the slots does. With the deck full the game no longer moves cards: Enter on a slot
    /// shows the card with its stats, as pressing it does. Space opens a card's page. Escape puts a
    /// held card back, else goes back to the kings, as the game's does.
    ///
    /// The perk warning (Play with no perks) replaces the page while open, read from its question.
    /// </summary>
    public sealed class JokerPreviewScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "joker";
        private static readonly object HandStop = "hand";

        private CardSo _held;
        private int _heldFrom = -1; // the slot the held card came from; -1 for the hand
        private bool _warningShown;

        public override string Key => "game.joker_preview";
        public override int Layer => NineKingsAccess.Screens.Layers.Panel;

        public override bool IsActive() => Preview() != null;

        internal static KingSelection_JokerPreview Preview()
        {
            var ks = KingSelectScreens.Controller();
            if (ks == null || ks.introductionPending) return null;
            var preview = ks.JokerPreview;
            return preview != null && preview.isActiveAndEnabled && preview.Joker != null ? preview : null;
        }

        public override string ScreenName
        {
            get
            {
                var preview = Preview();
                return preview != null ? GameUi.Text(preview.m_CardDisplay.m_KingNameText) : null;
            }
        }

        public override void OnPush()
        {
            Drop();
            _warningShown = false;
        }

        public override void OnPop() => Drop();

        private void Drop()
        {
            _held = null;
            _heldFrom = -1;
        }

        private static string TypeOf(CardSo card)
            => card != null ? LocalizationManager.GetTermTranslation(card.GetTypeLocalizationKey()) : null;

        private static bool Complete(KingSelection_JokerPreview preview)
            => preview.State == KingSelection_JokerPreview_DeckEditorState.Complete;

        private static bool WarningShown(KingSelection_JokerPreview preview)
            => preview.m_Buttons.m_PerkWarningPanel != null && preview.m_Buttons.m_PerkWarningPanel.activeInHierarchy;

        public override void Build(GraphBuilder b)
        {
            var preview = Preview();
            if (preview == null) return;
            var buttons = preview.m_Buttons;

            if (WarningShown(preview))
            {
                BuildWarning(b, buttons);
                return;
            }

            BuildDeck(b, preview);
            var firstHandCard = BuildHand(b, preview);

            if (buttons.m_CompleteBottom != null && buttons.m_CompleteBottom.activeInHierarchy)
            {
                b.BeginStop("actions");
                AddButton(b, buttons.m_PerksButton);
                AddButton(b, buttons.m_ConditionsButton);
                AddButton(b, buttons.m_PlayButton);
            }

            b.BeginStop("slots").PushContext(Loc.T("perks.loadouts"));
            var slots = new[] { buttons.m_SaveSlot1Button, buttons.m_SaveSlot2Button, buttons.m_SaveSlot3Button };
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (GameUi.Shown(slot) == null) continue;
                var node = GraphNodes.ChoiceOption(() => GameUi.Text(slot.GetComponentInChildren<TMPro.TMP_Text>(true)),
                    () => slot.IsLoadedSlot, () => { Drop(); GameUi.Submit(slot.gameObject); },
                    GraphNodes.Position(i + 1, slots.Length));
                node.OnFocus = () => GameUi.Highlight(slot.gameObject);
                b.AddItem(GameUi.Id(slot, P), node);
            }
            b.PopContext();

            b.BeginStop("nav");
            if (GameUi.Shown(buttons.m_LeftKingButton) != null)
                b.AddItem(GameUi.Id(buttons.m_LeftKingButton, P), GameUi.ButtonNode(buttons.m_LeftKingButton, () => Loc.T("kings.previous")));
            if (GameUi.Shown(buttons.m_RightKingButton) != null)
                b.AddItem(GameUi.Id(buttons.m_RightKingButton, P), GameUi.ButtonNode(buttons.m_RightKingButton, () => Loc.T("kings.next")));
            if (GameUi.Shown(buttons.m_ResetButton) != null)
                b.AddItem(GameUi.Id(buttons.m_ResetButton, P), GameUi.ButtonNode(buttons.m_ResetButton,
                    () => GameUi.Label(buttons.m_ResetButton) ?? LocalizationManager.GetTermTranslation("Text_Reset"),
                    activate: () => { Drop(); GameUi.Press(buttons.m_ResetButton); }));
            AddButton(b, buttons.m_BackButton);

            // Where the game puts its cursor (FocusPreferredControl): Play with a full deck, else the
            // first card to choose from, else Back.
            if (Complete(preview) && GameUi.Shown(buttons.m_PlayButton) != null) b.SetStart(GameUi.Id(buttons.m_PlayButton, P));
            else if (firstHandCard != null) b.SetStart(firstHandCard);
            else b.SetStart(GameUi.Id(buttons.m_BackButton, P));
        }

        private static void AddButton(GraphBuilder b, Button button)
        {
            if (GameUi.Shown(button) != null) b.AddItem(GameUi.Id(button, P), GameUi.ButtonNode(button));
        }

        // ---- the deck ----

        private void BuildDeck(GraphBuilder b, KingSelection_JokerPreview preview)
        {
            var slots = new List<KingSelection_JokerPreview_DeckSlot>();
            foreach (var slot in preview.m_DeckSlots.m_Slots)
                if (slot != null && slot.IsAvailableForNavigation) slots.Add(slot);
            if (slots.Count == 0) return;
            slots.Sort((a, c) => a.index.CompareTo(c.index));

            b.BeginStop("deck");
            GraphNodes.GridContext(b, Loc.T("kings.cards"));
            // Three to a row, top row first (slot 0, the base, is the top left).
            int row = -1;
            foreach (var slot in slots)
            {
                if (slot.index / 3 != row)
                {
                    if (row >= 0) b.EndRow();
                    row = slot.index / 3;
                    b.StartRow("deck");
                }
                b.AddItem(GameUi.Id(slot, P), SlotNode(preview, slot,
                    GraphNodes.GridPosition(slot.index % 3 + 1, 3 - slot.index / 3)));
            }
            b.EndRow();
            b.PopContext();
        }

        private NodeVtable SlotNode(KingSelection_JokerPreview preview, KingSelection_JokerPreview_DeckSlot slot, NodeAnnouncement position)
        {
            var node = GameUi.ItemNode(() => slot.Card != null ? slot.Card.ItemName : Loc.T("joker.empty"),
                highlight: () => GameUi.Highlight(slot.gameObject),
                activate: () => OnSlot(preview, slot),
                details: () => OpenSlotCard(preview, slot),
                state: () => SlotState(slot),
                position: position,
                look: () => NineKingsAccess.Looks.Looks.Card(slot.Card));
            node.OnDelete = () => Remove(preview, slot);
            return node;
        }

        // The card's type (the base slot says "Base" while empty), locked before the base is in, and
        // while a card is held, whether it can go here.
        private string SlotState(KingSelection_JokerPreview_DeckSlot slot)
        {
            var parts = new List<string>();
            if (slot.Card != null) parts.Add(TypeOf(slot.Card));
            else if (slot.index == 0) parts.Add(LocalizationManager.GetTermTranslation("Card_Type_Base"));
            if (!slot.IsInteractable()) parts.Add(Loc.T("achievement.locked"));
            else if (_held != null && _heldFrom != slot.index && !slot.CanHoverDraggedCard(_held)) parts.Add(Loc.T("drag.cant_place"));
            return parts.Count > 0 ? string.Join(", ", parts) : null;
        }

        // Pressing a slot with a full deck shows the card large with its stats (the game's own press).
        private static void OpenSlotCard(KingSelection_JokerPreview preview, KingSelection_JokerPreview_DeckSlot slot)
        {
            if (slot.Card == null) return;
            if (Complete(preview))
            {
                GameUi.Submit(slot.gameObject);
                CardReader.OpenCard(slot.Card, preview.m_CardDisplay.m_CardPopup);
            }
            else CardReader.OpenCard(slot.Card);
        }

        private void OnSlot(KingSelection_JokerPreview preview, KingSelection_JokerPreview_DeckSlot slot)
        {
            if (_held == null)
            {
                if (Complete(preview)) OpenSlotCard(preview, slot);
                else if (slot.Card != null && slot.IsInteractable()) PickUp(preview, slot.Card, slot.index);
                else Tts.Speak(Loc.T("drag.no_target"), interrupt: true);
                return;
            }
            if (_heldFrom == slot.index)
            {
                Drop();
                Tts.Speak(Loc.T("drag.put_back"), interrupt: true);
                return;
            }
            if (!slot.CanHoverDraggedCard(_held))
            {
                Tts.Speak(Loc.T("drag.cant_place"), interrupt: true);
                return;
            }
            var card = _held;
            var from = _heldFrom;
            Drop();
            preview.HandleDragDropped(card, from, slot.index);
            bool placed = preview.DeckDraft.Cards[slot.index] == card;
            Tts.Speak(placed ? Loc.T("drag.placed", new { item = card.ItemName }) : Loc.T("drag.cant_place"), interrupt: true);
            if (placed && !Complete(preview)) NineKingsAccess.UI.Navigation.FocusStop(HandStop);
        }

        // As the game does when a card dragged out of the deck is let go away from the slots.
        private void Remove(KingSelection_JokerPreview preview, KingSelection_JokerPreview_DeckSlot slot)
        {
            if (slot.Card == null || Complete(preview) || !slot.IsInteractable())
            {
                Tts.Speak(Loc.T("delete.no_target"), interrupt: true);
                return;
            }
            var name = slot.Card.ItemName;
            if (_heldFrom == slot.index) Drop();
            preview.HandleDragDropped(slot.Card, slot.index, -1);
            Tts.Speak(Loc.T("joker.removed", new { card = name }), interrupt: true);
        }

        private void PickUp(KingSelection_JokerPreview preview, CardSo card, int from)
        {
            _held = card;
            _heldFrom = from;
            Tts.Speak(Loc.T("drag.picked_up", new { item = card.ItemName }), interrupt: true);
            // On to the first slot the card can go in, an empty one first.
            KingSelection_JokerPreview_DeckSlot empty = null, filled = null;
            foreach (var slot in preview.m_DeckSlots.m_Slots)
            {
                if (slot == null || !slot.IsAvailableForNavigation || slot.index == from || !slot.CanHoverDraggedCard(card)) continue;
                if (slot.Card == null) { if (empty == null || slot.index < empty.index) empty = slot; }
                else if (filled == null || slot.index < filled.index) filled = slot;
            }
            var target = empty ?? filled;
            if (target != null) NineKingsAccess.UI.Navigation.FocusNode(GameUi.Id(target, P));
        }

        // ---- the cards to choose from ----

        // Returns the first card's id (where the game starts), or null.
        private ControlId BuildHand(GraphBuilder b, KingSelection_JokerPreview preview)
        {
            var hand = preview.m_HandCards;
            if (hand == null || !hand.isActiveAndEnabled || Complete(preview)) return null;
            var cards = new List<HandCard>();
            for (int i = 0; i < hand.m_PageCards.Count && i < hand.m_HandCards.Count; i++)
            {
                var card = hand.m_HandCards[i];
                if (card != null && card.gameObject.activeInHierarchy && card.Card != null) cards.Add(card);
            }
            var ask = preview.State == KingSelection_JokerPreview_DeckEditorState.SelectBase ? "UI_Custom_SelectBase" : "UI_Custom_SelectCards";
            b.BeginStop(HandStop).PushContext(LocalizationManager.GetTermTranslation(ask));
            if (hand.m_CategoryNavigation != null && hand.m_CategoryNavigation.activeInHierarchy)
                b.AddItem(ControlId.Structural(P + ":category"), CategoryNode(hand));
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                b.AddItem(GameUi.Id(card, P), GameUi.ItemNode(() => card.Card.ItemName,
                    highlight: () => GameUi.Highlight(card.gameObject),
                    activate: () => { if (card.Card != null) PickUp(preview, card.Card, -1); },
                    details: () => CardReader.OpenCard(card.Card),
                    state: () => TypeOf(card.Card),
                    tooltip: () => TextUtil.StripRichText(card.Card.GetDescription()),
                    position: GraphNodes.Position(i + 1, cards.Count),
                    look: () => NineKingsAccess.Looks.Looks.Card(card.Card)));
            }
            b.PopContext();
            return cards.Count > 0 ? GameUi.Id(cards[0], P) : null;
        }

        // The king whose cards are shown, paged by the arrows beside it.
        private static NodeVtable CategoryNode(KingSelection_JokerPreview_HandCards hand)
        {
            System.Func<string> value = () => GameUi.Text(hand.m_CategoryDescription);
            return new NodeVtable
            {
                ControlType = ControlTypes.Slider,
                Announcements = new List<NodeAnnouncement>
                {
                    new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
                },
                StateText = value,
                OnFocus = () => GameUi.Highlight(hand.m_RightCategoryButton.gameObject),
                OnAdjust = (sign, large) => GameUi.Press(sign < 0 ? hand.m_LeftCategoryButton : hand.m_RightCategoryButton),
            };
        }

        // ---- the perk warning ----

        private static readonly ControlId WarningText = ControlId.Structural(P + ":warning:text");

        private static void BuildWarning(GraphBuilder b, KingSelection_JokerPreview_Buttons buttons)
        {
            b.BeginStop("warning").PushContext(GameUi.Text(buttons.m_PerkWarningTitle))
                .AddItem(WarningText, GraphNodes.Text(() => GameUi.Text(buttons.m_PerkWarningDescription)))
                .AddItem(GameUi.Id(buttons.m_PerkWarningPerksButton, P), GameUi.ButtonNode(buttons.m_PerkWarningPerksButton))
                .AddItem(GameUi.Id(buttons.m_PerkWarningPlayButton, P), GameUi.ButtonNode(buttons.m_PerkWarningPlayButton))
                .PopContext();
        }

        public override void OnUpdate()
        {
            var preview = Preview();
            if (preview == null) return;
            bool shown = WarningShown(preview);
            if (shown && !_warningShown) NineKingsAccess.UI.Navigation.FocusNode(WarningText);
            _warningShown = shown;
            // A full deck takes no more cards.
            if (_held != null && Complete(preview) && _heldFrom < 0) Drop();
        }

        public override bool OnBack()
        {
            if (_held != null)
            {
                Drop();
                Tts.Speak(Loc.T("drag.put_back"), interrupt: true);
                return true;
            }
            var preview = Preview();
            if (preview == null) return false;
            // The game's Escape on this page (KingSelection_JokerPreview_Buttons.Update) runs its Back,
            // with the perk warning open too (whose Back button is hidden then).
            preview.m_Buttons.BackButton_Click();
            return true;
        }
    }
}
