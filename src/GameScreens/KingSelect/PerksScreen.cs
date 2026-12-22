using System.Collections.Generic;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using PerkSystem;
using PerksUserInterface;
using UnityEngine;

namespace NineKingsAccess.GameScreens.KingSelect
{
    /// <summary>
    /// A king's perks (PerksUI), named by its title ("Nothing Perks"). Stops: the perk board, a grid of
    /// the slots the game shows, read with coordinates (1, 1 at the bottom left) (locked slots are hidden, as in the game), read as the perk in each
    /// slot with its level, or empty; the perks in hand; the category arrows when the game pages the
    /// hand; the three loadouts (Slot 1 to 3), the loaded one selected; Reset and Back.
    ///
    /// The game places perks by dragging them with the mouse. Here, Enter on a perk in hand or on the
    /// board picks it up (from the hand, focus moves to the board), and Enter on a slot puts it there, with the game's own rules: a perk dropped on
    /// a filled slot from the hand replaces it, and from another slot swaps with it. Delete takes a perk
    /// off the board. Focus starts in the hand, as in the game, and H goes back to it. Escape drops a held perk, else goes back to the king's page as the game's does.
    /// A perk's description, which the game shows under the board for the focused perk or slot,
    /// is read with it, and Space opens it.
    /// </summary>
    public sealed class PerksScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "perks";

        // The perk the player picked up, and the slot it came from (null: from the hand).
        private Perk _held;
        private PerkSlot _heldFrom;
        private PerkSlot _lastSlot; // the slot last focused, where picking up a perk from the hand lands

        // The stop H jumps to, on both perks screens.
        internal static readonly object HandStop = "hand";

        private static readonly NineKingsAccess.Input.InputCategory[] Categories =
            { NineKingsAccess.Input.InputCategory.Perks, NineKingsAccess.Input.InputCategory.UI };

        public override string Key => "game.perks";
        public override int Layer => NineKingsAccess.Screens.Layers.Panel;

        public override bool IsActive() => Perks() != null;

        private static PerksUI Perks()
        {
            var ks = KingSelectScreens.Controller();
            if (ks == null || ks.introductionPending) return null;
            var perks = ks.Perks;
            return perks != null && perks.isActiveAndEnabled && perks.selectedKing != null ? perks : null;
        }

        public override string ScreenName
        {
            get
            {
                var perks = Perks();
                return perks != null ? GameUi.Text(perks.texts.screenTitle) : null;
            }
        }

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
            var perks = Perks();
            if (perks == null) return;

            BuildBoard(b, perks);
            BuildHand(b, perks);
            // The game starts on the hand, on the perk last picked there (else the middle one).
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
            var reset = perks.buttons.resetBtn;
            if (GameUi.Shown(reset) != null)
                b.AddItem(GameUi.Id(reset, P), GameUi.ButtonNode(reset, () => LocalizationManager.GetTermTranslation("Text_Reset")));
            b.AddItem(GameUi.Id(perks.buttons.backBtn, P), GameUi.ButtonNode(perks.buttons.backBtn));
        }

        // The board, a grid read with coordinates (1, 1 at the bottom left), top row first as the game
        // lays it out (grid y runs 1 at the top to -1 at the bottom). Where a perk sits matters: some
        // perks act on their neighbours or on the corners.
        private void BuildBoard(GraphBuilder b, PerksUI perks)
        {
            var slots = perks.slotsManager.slots;
            if (slots == null) return;
            var shown = new List<PerkSlot>();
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

            // The Expander opens slots beside the board row by row, so rows differ in length: the arrows
            // go by the slots' places, not their order in a row.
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

        private NodeVtable SlotNode(PerksUI perks, PerkSlot slot, NodeAnnouncement position)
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

        private void BuildHand(GraphBuilder b, PerksUI perks)
        {
            var hand = perks.handPerks._handPerks;
            if (hand == null || hand.Count == 0) return;
            b.BeginStop(HandStop).PushContext(Loc.T("perks.hand"));
            for (int i = 0; i < hand.Count; i++)
            {
                var handPerk = hand[i];
                if (handPerk == null || handPerk.perk == null) continue;
                // The placeholder for perks still to unlock shows "???" and how to unlock them. Focusing a
                // perk shows its description under the board, so it is read with the name.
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

        // The hand's category, paged by the arrows beside it (shown when the king has perks of several
        // kings to choose from).
        private static NodeVtable CategoryNode(PerksUI perks)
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

        private static bool Shown(PerkSlot slot)
            => slot != null && slot.gameObject.activeInHierarchy && slot.IsCurrentlyUnlocked;

        // Picking a perk up from the hand moves to the board, as picking up a card moves to the kingdom:
        // back to the slot last visited, else the first empty one, else the first.
        private void PickUpFromHand(PerksUI perks, Perk perk)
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

        private void PickUp(Perk perk, PerkSlot from)
        {
            _held = perk;
            _heldFrom = from;
            Tts.Speak(Loc.T("drag.picked_up", new { item = PerkName(perk) }), interrupt: true);
        }

        private void OnSlot(PerksUI perks, PerkSlot slot)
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
            // As the game's drop (PerksUIHoverPerk): onto an empty slot it lands; onto a filled one it
            // swaps with the slot it came from, or, from the hand, replaces it (the old perk goes back to
            // the hand when the board is redrawn).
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
        private void Remove(PerksUI perks, PerkSlot slot)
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
            var perks = Perks();
            if (perks == null) return false;
            perks.BackToKingPreview();
            return true;
        }
    }
}
