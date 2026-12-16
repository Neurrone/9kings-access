using System;
using System.Collections.Generic;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.Screens
{
    /// <summary>
    /// The mod's top-level menu (Ctrl+M, available everywhere): a short list of entries, for now only
    /// Settings. Mod-pushed (static open flag). Picking Settings opens that screen ON TOP (it sits at a
    /// higher layer), so closing it returns here. Opening engages focus mode so it owns the keyboard
    /// everywhere; Escape closes. The settings browser itself lives in <see cref="ModSettingsScreen"/>.
    /// Graph-native.
    /// </summary>
    public sealed class ModMenuScreen : Screen
    {
        private static bool s_open;
        public static void Toggle() { s_open = !s_open; }
        public static void CloseMenu() { s_open = false; }

        public override string Key => "overlay.modmenu";
        public override string ScreenName => Loc.T("screen.mod_menu");
        public override int Layer => Layers.ModMenu;
        public override bool IsActive() => s_open;

        private bool _priorFocus;

        public override void OnPush()
        {
            _priorFocus = FocusMode.Active;
            FocusMode.Set(true); // own the keyboard everywhere while the menu is up
        }

        public override void OnPop() { FocusMode.Set(_priorFocus); }

        // Escape closes the menu.
        public override bool OnBack() { CloseMenu(); return true; }


        public override void Build(GraphBuilder b)
        {
            // Settings opens ON TOP (higher layer) and returns here when closed; the launcher stays open
            // beneath it. (We don't close it on pick — the layering is the back-stack.)
            Item(b, 1, "menu.settings", ModSettingsScreen.Open);
        }

        private const int EntryCount = 1;

        private static void Item(GraphBuilder b, int index, string labelKey, Action activate)
            => b.AddItem(ControlId.Structural("modmenu:" + labelKey),
                GraphNodes.Button(() => Loc.T(labelKey), activate, position: GraphNodes.Position(index, EntryCount)));
    }
}
