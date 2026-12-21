using NineKingsAccess.Input;
using NineKingsAccess.Screens;

namespace NineKingsAccess.UI
{
    /// <summary>
    /// Holds the active Navigator (swappable by user preference later) and is the
    /// entry point input dispatches into. ScreenManager re-attaches it on screen change.
    /// </summary>
    public static class Navigation
    {
        public static Navigator Active = new GraphNavigator();

        public static void Attach(Screen screen) => Active?.Attach(screen);

        /// <summary>True when something is focused (the navigator owns the keys). False in an unfocused
        /// screen like exploration, where arrows bubble to the overlay.</summary>
        public static bool HasFocus => Active != null && Active.HasFocus;

        public static bool DispatchJustPressed(InputAction action) =>
            Active != null && Active.OnInputJustPressed(action);


        /// <summary>Whether a UI key does something where focus is now (see <see cref="Navigator.Applies"/>).</summary>
        public static bool Applies(InputAction action) => Active == null || Active.Applies(action);

        public static void AnnounceCurrent() => Active?.AnnounceCurrent();

        /// <summary>Re-establish initial focus if the focused screen has focusable content but nothing is
        /// focused yet (e.g. a screen that built its content lazily after attach). Ticked each frame.</summary>
        public static void EnsureFocus() => Active?.EnsureFocus();


        /// <summary>Return to the unfocused (exploration) state — see <see cref="Navigator.Blur"/>.</summary>
        public static void Blur() => Active?.Blur();

        /// <summary>Notify that a screen closed (its per-screen nav state is dropped).</summary>
        public static void ScreenClosed(Screens.Screen screen) => Active?.ScreenClosed(screen);

        /// <summary>Move focus to a graph node by id (graph-native screens).</summary>
        public static void FocusNode(UI.Graph.ControlId id, bool announce = true) => Active?.FocusNode(id, announce);

        /// <summary>Move focus to the first node of a Tab-stop (graph-native screens).</summary>
        public static void FocusStop(object stopKey) => Active?.FocusStop(stopKey);

        /// <summary>Jump to a Tab-stop for a hotkey, said at once; false when it isn't shown.</summary>
        public static bool JumpToStop(object stopKey) => Active != null && Active.JumpToStop(stopKey);

        /// <summary>Jump to a node for a hotkey, said at once; false when it isn't shown.</summary>
        public static bool JumpToNode(UI.Graph.ControlId id) => Active != null && Active.JumpToNode(id);

        /// <summary>Jump to the next stop holding a grid; false when there is none.</summary>
        public static bool JumpToGrid() => Active != null && Active.JumpToGrid();

        /// <summary>The Tab-stop the focused node belongs to, or null.</summary>
        public static object FocusedStopKey => Active?.FocusedStopKey;

        /// <summary>Take the focused node's live parts as already said (see Navigator.RebaselineLive).</summary>
        public static void RebaselineLive() => Active?.RebaselineLive();
    }
}
