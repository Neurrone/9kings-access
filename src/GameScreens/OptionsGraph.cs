using System.Collections.Generic;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UserInterface;

namespace NineKingsAccess.GameScreens
{
    /// <summary>
    /// The graph over the game's options panel (OptionsUI), shared by the main menu's Options and the
    /// in-game pause menu's. The panel is not tabbed, so it is a tree: each shown category is a group
    /// named with its on-screen title, and each shown row speaks its on-screen label and drives the
    /// row's own slider, toggle, dropdown or button. A category without a title (Reset Data) sits at
    /// the top level. Focusing a row selects its control and scrolls it into view, as the game's own
    /// navigation does. The bottom buttons are the second stop.
    /// </summary>
    public static class OptionsGraph
    {
        private const string Prefix = "options";

        public static void Build(GraphBuilder b, OptionsUI ui)
        {
            var content = ui.OptionsScrollRect.content;
            b.BeginStop("settings");
            foreach (Transform t in CategoriesUnder(content))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                var items = t.Find("Category Items");
                if (items == null) { Unreadable(t); continue; }
                var title = FindText(t.Find("Category Title Holder"));
                var rows = new List<Transform>();
                foreach (Transform row in items.Children()) if (row.gameObject.activeInHierarchy) rows.Add(row);
                if (rows.Count == 0) continue;

                if (title != null)
                    b.BeginGroup(GameUi.Id(t, Prefix), GraphNodes.Group(() => TextUtil.StripRichText(title.text)));
                for (int i = 0; i < rows.Count; i++)
                {
                    var node = RowNode(ui, rows[i]);
                    if (node != null) b.AddItem(GameUi.Id(rows[i], Prefix), node);
                    else Unreadable(rows[i]);
                }
                if (title != null) b.EndGroup();
            }

            b.BeginStop("buttons");
            var buttons = BottomButtons.Shown(ui.BottomHolder);
            for (int i = 0; i < buttons.Count; i++)
                b.AddItem(GameUi.Id(buttons[i], Prefix), GameUi.ButtonNode(buttons[i], position: GraphNodes.Position(i + 1, buttons.Count)));
        }

        // The categories are the children of the content's single holder.
        private static readonly GameUi.ChildrenLookup<Button> BottomButtons = new GameUi.ChildrenLookup<Button>();

        private static IEnumerable<Transform> CategoriesUnder(Transform content)
        {
            foreach (Transform holder in content.Children())
                foreach (Transform category in holder.Children())
                    yield return category;
        }

        // A row is either a bare button (Reset Data), or a label in its left panel and a control in its
        // right panel. Positions come from the tree.
        private static NodeVtable RowNode(OptionsUI ui, Transform row, NodeAnnouncement position = null)
        {
            NodeVtable node = null;
            Selectable control = row.GetComponent<Button>();
            if (control != null) node = GameUi.ButtonNode((Button)control, position: position);
            else
            {
                var labelText = FindText(row.Find("Left Panel"));
                var right = row.Find("Right Panel");
                if (labelText == null || right == null) return null;
                System.Func<string> label = () => TextUtil.StripRichText(labelText.text);
                control = right.GetComponentInChildren<Selectable>(false);
                if (control.As<Slider>() is Slider slider) node = GameUi.SliderNode(slider, label, position);
                else if (control.As<Toggle>() is Toggle toggle) node = GameUi.ToggleNode(toggle, label, position);
                else if (control.As<TMP_Dropdown>() is TMP_Dropdown dropdown) node = GameUi.DropdownNode(dropdown, label, position);
                else if (control.As<Button>() is Button button) node = GameUi.ButtonNode(button, label, position: position);
            }
            if (node == null) return null;
            var select = node.OnFocus;
            node.OnFocus = () =>
            {
                select?.Invoke();
                // OptionsUI scrolls only in the direction it moved; ask both ways so the row ends in view.
                ui.EnsureSelectableIsVisible(control, -1);
                ui.EnsureSelectableIsVisible(control, 1);
            };
            return node;
        }

        // The panel is walked by its object names; a game update that renames or regroups them drops
        // rows. Say so in the log, once per object, instead of losing them silently.
        private static readonly HashSet<int> _reported = new HashSet<int>();

        private static void Unreadable(Transform t)
        {
            if (_reported.Add(t.GetInstanceID()))
                Main.Log?.Warning("[options] can't read '" + t.name + "' (" + t.parent?.name + "): its layout is not the one OptionsGraph expects.");
        }

        private static TMP_Text FindText(Transform t)
            => t != null ? t.GetComponentInChildren<TMP_Text>(false) : null;
    }
}
