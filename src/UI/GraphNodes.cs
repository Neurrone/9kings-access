using System;
using System.Collections.Generic;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.UI
{
    /// <summary>
    /// Node factories for graph-native screens: assemble <see cref="NodeVtable"/>s with the same spoken
    /// conventions everywhere: role words through the <c>role.*</c> locale keys, <c>state.disabled</c>,
    /// <c>nav.position</c> "n of m". Factories over the game's own controls live beside the screens
    /// that use them.
    /// </summary>
    public static class GraphNodes
    {
        /// <summary>An "index of count" announcement part (lists spoke their children's position).</summary>
        public static NodeAnnouncement Position(int index, int count)
            => new NodeAnnouncement(() => Loc.T("nav.position", new { index, count }), kind: AnnouncementKinds.Position);

        /// <summary>A grid cell's coordinates, "x, y": column then row, 1, 1 at the bottom left. Put a grid's
        /// cells under a context made with <see cref="GridContext"/>, which names it a grid and turns off the
        /// "n of m" positions.</summary>
        public static NodeAnnouncement GridPosition(int x, int y)
            => new NodeAnnouncement(() => Loc.T("nav.grid_position", new { x, y }), kind: AnnouncementKinds.Coordinates);

        /// <summary>Open a grid: a context read "<label>, grid" on entry, whose cells carry
        /// <see cref="GridPosition"/> instead of "n of m". Close it with PopContext.</summary>
        public static GraphBuilder GridContext(GraphBuilder b, string label)
            => b.PushContext(label, Loc.T("role.grid"), positions: false, grid: true);

        /// <summary>Wire a grid whose rows can have gaps or differ in length (a perk board the Expander
        /// widened): each arrow goes to the nearest cell that way in the same row or column, so up and
        /// down keep the column. Add the cells with AddNode first; this only connects them.</summary>
        public static void LinkGrid(GraphBuilder b, IList<KeyValuePair<UnityEngine.Vector2Int, ControlId>> cells)
        {
            foreach (var from in cells)
            {
                LinkNearest(b, cells, from, 0, 1, GraphDir.Up);
                LinkNearest(b, cells, from, 0, -1, GraphDir.Down);
                LinkNearest(b, cells, from, -1, 0, GraphDir.Left);
                LinkNearest(b, cells, from, 1, 0, GraphDir.Right);
            }
        }

        private static void LinkNearest(GraphBuilder b, IList<KeyValuePair<UnityEngine.Vector2Int, ControlId>> cells,
            KeyValuePair<UnityEngine.Vector2Int, ControlId> from, int dx, int dy, GraphDir dir)
        {
            ControlId best = null;
            int bestDistance = int.MaxValue;
            var g = from.Key;
            foreach (var to in cells)
            {
                var d = to.Key - g;
                // Same line only: along x for left and right, along y for up and down.
                int distance = dx != 0 ? (d.y == 0 ? d.x * dx : 0) : (d.x == 0 ? d.y * dy : 0);
                if (distance > 0 && distance < bestDistance) { best = to.Value; bestDistance = distance; }
            }
            if (best != null) b.Connect(from.Value, dir, best);
        }

        /// <summary>The label part (always first in the standard order).</summary>
        public static NodeAnnouncement LabelPart(Func<string> label)
            => new NodeAnnouncement(label, kind: AnnouncementKinds.Label);

        /// <summary>The disabled-state part: silent while enabled, "disabled" otherwise — LIVE, so a
        /// control graying out under focus announces it.</summary>
        public static NodeAnnouncement DisabledPart(Func<bool> enabled)
            => new NodeAnnouncement(() => enabled == null || enabled() ? null : Loc.T("state.disabled"),
                live: true, kind: AnnouncementKinds.Enabled);

        /// <summary>The selected-state part: "selected" when selected, silent otherwise — LIVE, so a
        /// selection moving under focus (another option chosen elsewhere) announces it.</summary>
        public static NodeAnnouncement SelectedPart(Func<bool> selected)
            => new NodeAnnouncement(() => selected != null && selected() ? Loc.T("state.selected") : null,
                live: true, kind: AnnouncementKinds.Selected);

        /// <summary>The spoken tooltip/description part ("what this setting does", read after the value —
        /// the old TooltipAnnouncement). User-togglable via the "tooltip" kind settings.</summary>
        public static NodeAnnouncement TooltipPart(Func<string> description)
            => new NodeAnnouncement(description, kind: AnnouncementKinds.Tooltip);

        /// <summary>Add parts to a node a factory built (a disabled state, a description, a position).
        /// The announcer orders parts by kind, so where they land in the list doesn't matter.</summary>
        /// <summary>Give the node the picture F2 describes (a look key, see Looks.LookBook).</summary>
        public static NodeVtable WithLook(this NodeVtable node, Func<string> key)
        {
            node.Look = key;
            return node;
        }

        public static NodeVtable With(this NodeVtable node, params NodeAnnouncement[] parts)
        {
            var anns = node.Announcements != null ? new List<NodeAnnouncement>(node.Announcements) : new List<NodeAnnouncement>();
            anns.AddRange(parts);
            node.Announcements = anns;
            return node;
        }

        /// <summary>A heading line ("<text>, heading") — story titles, grid section heads.</summary>
        public static NodeVtable Heading(Func<string> text) => new NodeVtable
        {
            ControlType = ControlTypes.Text,
            Announcements = new List<NodeAnnouncement>
            {
                LabelPart(text),
                new NodeAnnouncement(() => Loc.T("role.heading"), kind: AnnouncementKinds.Role),
            },
        };

        /// <summary>A plain read-only text line (the modal body, a help paragraph), optionally carrying
        /// a details drill-in on Space (resolved live per press).</summary>
        public static NodeVtable Text(Func<string> text, Action tooltip = null) => new NodeVtable
        {
            ControlType = ControlTypes.Text,
            Announcements = new[] { LabelPart(text) },
            OnTooltip = tooltip,
        };

        /// <summary>A push button: "label, button[, disabled][, n of m]" — the role word, ordering, and
        /// per-type announcement settings ride <see cref="ControlTypes.Button"/>. A disabled button consumes activation silently.</summary>
        public static NodeVtable Button(Func<string> label, Action activate, Func<bool> enabled = null,
            NodeAnnouncement position = null)
        {
            var anns = new List<NodeAnnouncement>
            {
                LabelPart(label),
                DisabledPart(enabled),
            };
            if (position != null) anns.Add(position);
            return new NodeVtable
            {
                ControlType = ControlTypes.Button,
                Announcements = anns,
                OnActivate = () =>
                {
                    if (enabled != null && !enabled()) return;
                    activate?.Invoke();
                },
            };
        }

        /// <summary>A checkbox over an arbitrary boolean ("label, toggle, on/off[, disabled]").
        /// Activation flips it and re-announces the new value synchronously
        /// (StateText) — for toggles whose effect settles ASYNCHRONOUSLY in the game, pass
        /// <paramref name="announceOnActivate"/> false and let a state watcher speak the settled truth.
        /// The value part is LIVE, so a game-driven flip under focus announces itself.</summary>
        public static NodeVtable Toggle(Func<string> label, Func<bool> isChecked, Action onToggle,
            Func<bool> enabled = null, NodeAnnouncement position = null, bool announceOnActivate = true)
        {
            Func<string> value = () => Loc.T(isChecked != null && isChecked() ? "value.on" : "value.off");
            var anns = new List<NodeAnnouncement>
            {
                LabelPart(label),
                // Always LIVE: a game-driven flip under focus announces itself. Safe alongside the
                // synchronous StateText — VtableActivate rebaselines the live watch after speaking.
                new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
                DisabledPart(enabled),
            };
            if (position != null) anns.Add(position);
            return new NodeVtable
            {
                ControlType = ControlTypes.Toggle,
                Announcements = anns,
                StateText = announceOnActivate ? value : null,
                OnActivate = () =>
                {
                    if (enabled != null && !enabled()) return;
                    onToggle?.Invoke();
                },
            };
        }

        /// <summary>One option of a single-select group ("label, radio button[, selected][, n of m]") —
        /// a dropdown option, a tab. Activation selects it.</summary>
        public static NodeVtable ChoiceOption(Func<string> label, Func<bool> selected, Action select,
            NodeAnnouncement position = null)
        {
            var anns = new List<NodeAnnouncement>
            {
                LabelPart(label),
                SelectedPart(selected),
            };
            if (position != null) anns.Add(position);
            return new NodeVtable
            {
                ControlType = ControlTypes.RadioButton,
                Announcements = anns,
                OnActivate = () =>
                {
                    select?.Invoke();
                },
            };
        }

        /// <summary>An expandable group header (a tree section): label only — the announcer appends the
        /// expanded/collapsed state word. Use with <see cref="GraphBuilder.BeginGroup"/>.</summary>
        public static NodeVtable Group(Func<string> label) => new NodeVtable
        {
            ControlType = ControlTypes.Group,
            Announcements = new[] { LabelPart(label) },
        };

        /// <summary>A dropdown ("label, combo box, current option[, disabled]"): activation opens the
        /// option submenu — deliberately NOT Left/Right adjust (in a tree those are collapse/ascend).
        /// The value part is LIVE, so returning from the submenu with a new pick announces it.</summary>
        public static NodeVtable Dropdown(Func<string> label, Func<string> value, Action openSubmenu,
            Func<bool> enabled = null, Func<string> description = null, NodeAnnouncement position = null)
        {
            var anns = new List<NodeAnnouncement>
            {
                LabelPart(label),
                new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
                DisabledPart(enabled),
            };
            if (description != null) anns.Add(TooltipPart(description));
            if (position != null) anns.Add(position);
            Action tooltip = null;
            if (description != null)
                tooltip = () => OpenSimpleTooltip(label != null ? label() : null, description());
            return new NodeVtable
            {
                ControlType = ControlTypes.ComboBox,
                Announcements = anns,
                OnActivate = () =>
                {
                    if (enabled != null && !enabled()) return;
                    openSubmenu?.Invoke();
                },
                OnTooltip = tooltip,
            };
        }

        /// <summary>A generic tab ("label, tab[, selected][, n of m]"): activation selects it and
        /// announces "selected" synchronously.</summary>
        public static NodeVtable Tab(Func<string> label, Func<bool> selected, Action select)
        {
            return new NodeVtable
            {
                ControlType = ControlTypes.Tab,
                Announcements = new List<NodeAnnouncement>
                {
                    LabelPart(label),
                    SelectedPart(selected),
                },
                StateText = () => selected != null && selected() ? Loc.T("state.selected") : null,
                OnActivate = () =>
                {
                    select?.Invoke();
                },
            };
        }

        /// <summary>Placeholder for setting kinds without a factory yet: "label, setting, not accessible yet".</summary>
        public static NodeVtable UnsupportedSetting(Func<string> label) => new NodeVtable
        {
            ControlType = ControlTypes.Text,
            Announcements = new[]
            {
                LabelPart(label),
                new NodeAnnouncement(() => Loc.T("role.setting"), kind: AnnouncementKinds.Role),
                new NodeAnnouncement(() => Loc.T("value.not_accessible"), kind: AnnouncementKinds.Value),
            },
        };

        private static void OpenSimpleTooltip(string title, string description)
            => Screens.DetailsScreen.Open(title, description);
    }
}
