using NineKingsAccess.Input;
using NineKingsAccess.Screens;
using NineKingsAccess.UI.Announcements;

namespace NineKingsAccess.UI
{
    /// <summary>
    /// The navigation contract <see cref="Navigation"/> drives: bind to a screen, consume input, keep
    /// focus established, and announce focus changes. The active implementation is
    /// <see cref="GraphNavigator"/> (the key-graph core), where
    /// announcements are PULL-based: focus is diffed per frame and a change speaks exactly once no
    /// matter what caused it — so implementations and screens never make per-callsite announce
    /// decisions. The base carries only the shared focus-restore rules (remembered/selected descent)
    /// and the speech chokepoint.
    /// </summary>
    public abstract class Navigator
    {
        protected Screen Screen { get; set; }

        /// <summary>True when the navigator owns the keys (something is focused) — false in the
        /// unfocused exploration state.</summary>
        public abstract bool HasFocus { get; }

        /// <summary>Bind to a screen. Re-attaching the SAME screen means "content changed" (focus and
        /// announce memory survive); a new screen resets both.</summary>
        public abstract void Attach(Screen screen);

        /// <summary>Drop focus back to the screen's unfocused state — the same place Tab-off-the-end
        /// lands. On a <see cref="Screen.StartUnfocused"/> screen the keyboard returns to exploration
        /// and stays there; on other screens focus re-establishes next frame, so callers should only
        /// blur exploration-capable screens.</summary>
        public abstract void Blur();

        /// <summary>The per-frame pull, called after the focused screen updates: (re)establish focus
        /// when the screen has focusable content, and announce any focus change exactly once.</summary>
        public abstract void EnsureFocus();

        public abstract bool OnInputJustPressed(InputAction action);

        /// <summary>Whether a UI key does something where focus is now (a node with details for Space,
        /// a picture for F2, a grid for G), for the key list. True when it can't tell.</summary>
        public virtual bool Applies(InputAction action) => true;


        /// <summary>Announce the current focus in full (the container hierarchy down to the element) —
        /// e.g. when focus mode engages.</summary>
        public abstract void AnnounceCurrent();


        /// <summary>A screen closed (stack pop without <see cref="Screen.KeepStateOnPop"/>, or a child
        /// page removed): drop its per-screen state so reopening starts fresh (and the map doesn't
        /// leak one-shot child instances). Covered-but-alive screens always keep theirs.</summary>
        public virtual void ScreenClosed(Screen screen) { }

        /// <summary>Move focus to a graph node by id (graph-native screens' analog of
        /// <see cref="Focus"/>) — applied when the node exists in a render, with one retry frame for
        /// content that appears mid-build (e.g. focusing a node just added by an action).</summary>
        public virtual void FocusNode(Graph.ControlId id, bool announce = true) { }

        /// <summary>Move focus to the FIRST node of a Tab-stop (a wizard landing on the new page's
        /// content after Next; a screen seating a section whose node keys vary per state).</summary>
        public virtual void FocusStop(object stopKey) { }

        /// <summary>A hotkey's jump to a Tab-stop: land on it now (its remembered position, else its
        /// first node) and say it, interrupting. False when the screen shows no such stop.</summary>
        public virtual bool JumpToStop(object stopKey) => false;

        /// <summary>A hotkey's jump to one node: land on it now and say it, interrupting. False when the
        /// screen doesn't show it.</summary>
        public virtual bool JumpToNode(Graph.ControlId id) => false;

        /// <summary>G: jump to the next Tab-stop holding a grid, after the focused one and round to the
        /// first. False when the screen shows no grid.</summary>
        public virtual bool JumpToGrid() => false;

        /// <summary>The Tab-stop the focused node belongs to, or null (screen logic that branches on
        /// where focus is — e.g. Escape drills back only from the page stop, closes from the tree).</summary>
        public virtual object FocusedStopKey => null;

        /// <summary>Take the focused node's live parts as already said, so a change made while they were
        /// held is not read out.</summary>
        public virtual void RebaselineLive() { }

        // interrupt: true for focus MOVES (so held key-repeat reads the item you land on instead of
        // backing up a queue); false for screen-entry / landing readouts.
        protected static void Speak(string text, bool interrupt = false)
        {
            if (!string.IsNullOrEmpty(text)) Tts.Speak(text, interrupt);
        }
    }
}
