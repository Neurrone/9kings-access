using System.Collections.Generic;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using PerkSystem;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The perks of the run (GameplayUI_PerkShowcase), opened from the pause menu and named by its
    /// title ("Nothing Perks"). The first stop is the perk board as the king's perk screen lays it out,
    /// a grid with coordinates (1, 1 at the bottom left), only the unlocked slots shown, as in the game;
    /// each slot reads its perk and level, or empty, with the description the game shows under the
    /// board for the selected slot, which Space opens. Nothing can be moved here. The second stop is
    /// Back, which returns to the pause menu, and Escape presses it, as the game's back does.
    /// </summary>
    public sealed class PerkShowcaseScreen : PanelScreen<GameplayUI_PerkShowcase>
    {
        private const string P = "perkshow";

        public override string Key => "game.perk_showcase";
        public override int Layer => NineKingsAccess.Screens.Layers.SubPanel;
        public override bool IsPlayerWindow => true;
        public override string ScreenName => GameUi.Text(Panel()?.screenTitle);

        protected override GameplayUI_PerkShowcase Find()
            => GameplayUI.Instance != null ? GameplayUI.PerkShowcase : null;

        protected override Button BackButton(GameplayUI_PerkShowcase panel) => panel.backBtn;

        private static string PerkName(Perk perk) => perk != null ? LocalizationManager.GetTermTranslation(perk.Name) : null;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null || panel.slots == null) return;
            BuildBoard(b, panel);
            if (GameUi.Shown(panel.backBtn) != null)
                b.BeginStop("back").AddItem(GameUi.Id(panel.backBtn, P), GameUi.ButtonNode(panel.backBtn));
        }

        // Top row first, as on screen (grid y is highest at the top).
        private static void BuildBoard(GraphBuilder b, GameplayUI_PerkShowcase panel)
        {
            var shown = new List<GameplayUI_PerkShowcase_PerkSlot>();
            int minX = int.MaxValue, minY = int.MaxValue;
            foreach (var slot in panel.slots)
            {
                if (slot == null || !slot.gameObject.activeInHierarchy || !slot.IsCurrentlyUnlocked) continue;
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
                b.AddNode(id, SlotNode(slot,
                    GraphNodes.GridPosition(slot.gridPosition.x - minX + 1, slot.gridPosition.y - minY + 1)));
                cells.Add(new KeyValuePair<Vector2Int, ControlId>(slot.gridPosition, id));
            }
            GraphNodes.LinkGrid(b, cells);
            b.PopContext();
        }

        private static NodeVtable SlotNode(GameplayUI_PerkShowcase_PerkSlot slot, NodeAnnouncement position)
        {
            System.Func<string> label = () => slot.perk != null ? PerkName(slot.perk) : Loc.T("perks.empty");
            System.Func<string> level = () => slot.perk != null && slot._levelIndicatorHolder.gameObject.activeSelf
                ? GameUi.Text(slot._levelIndicatorText) : null;
            System.Func<string> description = () => slot.perk != null
                ? TextUtil.StripRichText(slot.perk.GetDescription()) : null;
            return GameUi.ItemNode(label,
                highlight: () => GameUi.Highlight(slot.gameObject),
                details: () => { if (slot.perk != null) NineKingsAccess.Screens.DetailsScreen.Open(label(), description()); },
                state: level, tooltip: description, position: position,
                look: () => NineKingsAccess.Looks.Looks.Perk(slot.perk));
        }
    }
}
