using System.Collections.Generic;
using I2.Loc;
using MultiplayerHubInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using PerkSystem;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Multiplayer
{
    /// <summary>
    /// The perks before a multiplayer game (MultiplayerHubPerksUI), opened by the hub's Play and named
    /// by its title ("Nothing Perks"). It works as the single-player perks screen does
    /// (KingSelect.PerksScreen): the perk board, a grid of the unlocked slots read with coordinates (1,
    /// 1 at the bottom left), each the perk in it with its level, or empty; the perks in hand; the
    /// category arrows when the game pages the hand (the king's, universal and multiplayer perks); the
    /// three loadouts, the loaded one selected; then Reset, Play, which starts the game, and Back.
    ///
    /// Enter on a perk in hand or on the board picks it up (from the hand, focus moves to the board), and Enter on a slot puts it there, with the
    /// game's own rules: onto a filled slot from the hand it replaces the perk there, from another slot
    /// it swaps. Delete takes a perk off the board. Focus starts in the hand, as in the game, and H goes back to it. Escape
    /// drops a held perk, else goes back to the hub as the game's back does. A perk's description is
    /// read with it, and Space opens it.
    /// </summary>
    public sealed class HubPerksScreen : PanelScreen<MultiplayerHubPerksUI>
    {
        private const string P = "mp.perks";

        private Perk _held;
        private MultiplayerHubPerkSlot _heldFrom;
        private MultiplayerHubPerkSlot _lastSlot; // the slot last focused, where picking up a perk from the hand lands

        private static readonly NineKingsAccess.Input.InputCategory[] Categories =
            { NineKingsAccess.Input.InputCategory.Perks, NineKingsAccess.Input.InputCategory.UI };

        public override string Key => "mp.perks";
        public override int Layer => NineKingsAccess.Screens.Layers.Base;

        protected override MultiplayerHubPerksUI Find()
        {
            var perks = MultiplayerScreens.Sub<MultiplayerHubPerksUI>();
            return perks != null && perks.selectedKing != null ? perks : null;
        }

        public override string ScreenName => Panel() is var p && p != null ? GameUi.Text(p.texts.screenTitle) : null;

        public override System.Collections.Generic.IReadOnlyList<NineKingsAccess.Input.InputCategory> InputCategories => Categories;

        public override void OnPush()
        {
            Drop();
            _lastSlot = null;
        }

        public override void OnPop() => Drop();

        private void Drop()
        {
            _held = null;
            _heldFrom = null;
        }

        private static string PerkName(Perk perk) => perk != null ? LocalizationManager.GetTermTranslation(perk.Name) : null;

        public override void Build(GraphBuilder b)
        {
            var perks = Panel();
            if (perks == null) return;

            BuildBoard(b, perks);
            BuildHand(b, perks);
            var preferred = perks.handPerks.GetPreferredPerk();
            if (preferred != null) b.SetStart(GameUi.Id(preferred, P));

            if (perks.categoryNavigationActive)
            {
                b.BeginStop("category");
                b.AddItem(ControlId.Structural(P + ":category"), CategoryNode(perks));
            }

            b.BeginStop("loadouts").PushContext(Loc.T("perks.loadouts"));
            var loadouts = new[] { perks.m_CustomPerkSlot1Button, perks.m_CustomPerkSlot2Button, perks.m_CustomPerkSlot3Button };
            for (int i = 0; i < loadouts.Length; i++)
            {
                var loadout = loadouts[i];
                if (GameUi.Shown(loadout) == null) continue;
                var node = GraphNodes.ChoiceOption(() => GameUi.Text(loadout.GetComponentInChildren<TMPro.TMP_Text>(true)),
                    () => loadout.IsLoadedSlot, () => GameUi.Submit(loadout.gameObject),
                    GraphNodes.Position(i + 1, loadouts.Length));
                node.OnFocus = () => GameUi.Highlight(loadout.gameObject);
                b.AddItem(GameUi.Id(loadout, P), node);
            }
            b.PopContext();

            b.BeginStop("buttons");
            var buttons = perks.buttons;
            if (GameUi.Shown(buttons.resetBtn) != null)
                b.AddItem(GameUi.Id(buttons.resetBtn, P), GameUi.ButtonNode(buttons.resetBtn, () => LocalizationManager.GetTermTranslation("Text_Reset")));
            if (GameUi.Shown(buttons.startGameBtn) != null)
                b.AddItem(GameUi.Id(buttons.startGameBtn, P), GameUi.ButtonNode(buttons.startGameBtn));
            b.AddItem(GameUi.Id(buttons.backBtn, P), GameUi.ButtonNode(buttons.backBtn));
        }

        // The board, top row first as the game lays it out (grid y runs 1 at the top to -1 at the bottom).
        private void BuildBoard(GraphBuilder b, MultiplayerHubPerksUI perks)
        {
            var slots = perks.slotsManager.slots;
            if (slots == null) return;
            var shown = new List<MultiplayerHubPerkSlot>();
            int minX = int.MaxValue, minY = int.MaxValue;
            foreach (var slot in slots)
            {
                if (!Shown(slot)) continue;
                shown.Add(slot);
                minX = Mathf.Min(minX, slot.gridPosition.x);
                minY = Mathf.Min(minY, slot.gridPosition.y);
            }
            if (shown.Count == 0) return;
            shown.Sort((a, c) => a.gridPosition.y != c.gridPosition.y
                ? c.gridPosition.y.CompareTo(a.gridPosition.y) : a.gridPosition.x.CompareTo(c.gridPosition.x));

            // Rows can differ in length (the Expander), so the arrows go by the slots' places.
            b.BeginStop("board");
            GraphNodes.GridContext(b, Loc.T("perks.board"));
            var cells = new List<KeyValuePair<Vector2Int, ControlId>>();
            foreach (var slot in shown)
            {
                var id = GameUi.Id(slot, P);
                b.AddNode(id, SlotNode(perks, slot,
                    GraphNodes.GridPosition(slot.gridPosition.x - minX + 1, slot.gridPosition.y - minY + 1)));
                cells.Add(new KeyValuePair<Vector2Int, ControlId>(slot.gridPosition, id));
            }
            GraphNodes.LinkGrid(b, cells);
            b.PopContext();
        }

        private NodeVtable SlotNode(MultiplayerHubPerksUI perks, MultiplayerHubPerkSlot slot, NodeAnnouncement position)
        {
            System.Func<string> label = () => slot.perk != null ? PerkName(slot.perk) : Loc.T("perks.empty");
            System.Func<string> level = () => slot.perk != null && slot._levelIndicatorHolder.gameObject.activeSelf
                ? GameUi.Text(slot._levelIndicatorText) : null;
            System.Func<string> description = () => slot.perk != null
                ? TextUtil.StripRichText(slot.perk.GetDescription()) : LocalizationManager.GetTermTranslation("Perks_Empty");
            var node = GameUi.ItemNode(label,
                highlight: () => { _lastSlot = slot; GameUi.Highlight(slot.gameObject); },
                activate: () => OnSlot(perks, slot),
                details: () => NineKingsAccess.Screens.DetailsScreen.Open(label(), description()),
                state: level, tooltip: description, position: position,
                look: () => NineKingsAccess.Looks.Looks.Perk(slot.perk));
            node.OnDelete = () => Remove(perks, slot);
            return node;
        }

        private void BuildHand(GraphBuilder b, MultiplayerHubPerksUI perks)
        {
            var hand = perks.handPerks._handPerks;
            if (hand == null || hand.Count == 0) return;
            b.BeginStop(KingSelect.PerksScreen.HandStop).PushContext(Loc.T("perks.hand"));
            for (int i = 0; i < hand.Count; i++)
            {
                var handPerk = hand[i];
                if (handPerk == null || handPerk.perk == null) continue;
                // The placeholder for perks still to unlock shows "???" and how to unlock them.
                bool placeholder = handPerk.disableDrag;
                System.Func<string> label = () => placeholder
                    ? LocalizationManager.GetTermTranslation("Perks_UnlockTitle") : PerkName(handPerk.perk);
                System.Func<string> description = () => placeholder
                    ? LocalizationManager.GetTermTranslation("Perks_Unlock") : TextUtil.StripRichText(handPerk.perk.GetDescription());
                b.AddItem(GameUi.Id(handPerk, P), GameUi.ItemNode(label,
                    highlight: () => GameUi.Highlight(handPerk.gameObject),
                    activate: placeholder ? (System.Action)null : () => PickUpFromHand(perks, handPerk.perk),
                    details: () => NineKingsAccess.Screens.DetailsScreen.Open(label(), description()),
                    tooltip: description,
                    position: GraphNodes.Position(i + 1, hand.Count),
                    look: () => placeholder ? null : NineKingsAccess.Looks.Looks.Perk(handPerk.perk)));
            }
            b.PopContext();
        }

        // The hand's category, paged by the arrows beside it.
        private static NodeVtable CategoryNode(MultiplayerHubPerksUI perks)
        {
            System.Func<string> value = () => GameUi.Text(perks.m_CategoryDescription);
            return new NodeVtable
            {
                ControlType = ControlTypes.Slider,
                Announcements = new List<NodeAnnouncement>
                {
                    new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
                },
                StateText = value,
                OnFocus = () => GameUi.Highlight(perks.m_RightCategoryButton.gameObject),
                OnAdjust = (sign, large) => GameUi.Press(sign < 0 ? perks.m_LeftCategoryButton : perks.m_RightCategoryButton),
            };
        }

        private static bool Shown(MultiplayerHubPerkSlot slot)
            => slot != null && slot.gameObject.activeInHierarchy && slot.IsCurrentlyUnlocked;

        // Picking a perk up from the hand moves to the board, as picking up a card moves to the kingdom:
        // back to the slot last visited, else the first empty one, else the first.
        private void PickUpFromHand(MultiplayerHubPerksUI perks, Perk perk)
        {
            PickUp(perk, null);
            var land = Shown(_lastSlot) ? _lastSlot : null;
            if (land == null)
                foreach (var slot in perks.slotsManager.slots)
                {
                    if (!Shown(slot)) continue;
                    if (land == null) land = slot;
                    if (slot.perk == null) { land = slot; break; }
                }
            if (land != null) NineKingsAccess.UI.Navigation.FocusNode(GameUi.Id(land, P));
        }

        private void PickUp(Perk perk, MultiplayerHubPerkSlot from)
        {
            _held = perk;
            _heldFrom = from;
            Tts.Speak(Loc.T("drag.picked_up", new { item = PerkName(perk) }), interrupt: true);
        }

        private void OnSlot(MultiplayerHubPerksUI perks, MultiplayerHubPerkSlot slot)
        {
            if (_held == null)
            {
                if (slot.perk != null) PickUp(slot.perk, slot);
                return;
            }
            if (_heldFrom == slot)
            {
                Drop();
                Tts.Speak(Loc.T("drag.put_back"), interrupt: true);
                return;
            }
            // As the game's drop (MultiplayerHubPerksUIHoverPerk): onto an empty slot it lands; onto a
            // filled one it swaps with the slot it came from, or, from the hand, replaces it.
            var perk = _held;
            if (_heldFrom != null) _heldFrom.SetPerk(slot.perk);
            slot.SetPerk(perk);
            Drop();
            perks.slotsManager.CalculatePerks();
            perks.RefreshUI();
            GameUi.Highlight(slot.gameObject);
            Tts.Speak(Loc.T("drag.placed", new { item = PerkName(perk) }), interrupt: true);
        }

        // As the game does when a perk dragged off the board is let go away from any slot.
        private void Remove(MultiplayerHubPerksUI perks, MultiplayerHubPerkSlot slot)
        {
            if (slot.perk == null)
            {
                Tts.Speak(Loc.T("delete.no_target"), interrupt: true);
                return;
            }
            var name = PerkName(slot.perk);
            if (_heldFrom == slot) Drop();
            slot.SetPerk(null);
            perks.slotsManager.CalculatePerks();
            perks.RefreshUI();
            perks.handPerks.BlinkAllPerks(playSFX: true);
            Tts.Speak(Loc.T("perks.removed", new { perk = name }), interrupt: true);
        }

        public override bool OnBack()
        {
            if (_held != null)
            {
                Drop();
                Tts.Speak(Loc.T("drag.put_back"), interrupt: true);
                return true;
            }
            var perks = Panel();
            if (perks == null) return false;
            GameUi.Press(perks.buttons.backBtn);
            return true;
        }
    }
}
