using System.Collections.Generic;
using NineKingsAccess.UI;

namespace NineKingsAccess.Screens
{
    /// <summary>
    /// Base for a navigable screen. Lifecycle (dispatched by ScreenManager from the stack diff): OnPush (entered
    /// the stack) → OnFocus (became active); OnUnfocus → OnPop on the way out. The
    /// push/focus split enables focus restoration: a covered screen gets OnUnfocus
    /// then, when re-exposed, OnFocus without another OnPush, so its built tree and
    /// remembered focus survive.
    ///
    /// Navigation/input is owned by the active Navigator (Navigation.Active), which
    /// ScreenManager attaches to the focused screen. Screens declare their graph
    /// (Build, immediate mode) and expose ScreenName.
    /// </summary>
    public abstract class Screen
    {
        /// <summary>Whether Tab wraps from the last stop back to the first, and Shift+Tab from the
        /// first to the last. On for every screen; a screen that starts unfocused returns to unfocused
        /// past the ends instead.</summary>
        public bool Wrap { get; set; } = true;

        /// <summary>Escape on this screen: what the game's own back does here (press the panel's Back
        /// button, close the page). Return true when Escape did something.</summary>
        public virtual bool OnBack() => false;

        /// <summary>A window the player opens from play (the pause menu, the in-game compendium).
        /// Closing one onto a screen that <see cref="StartUnfocused"/> (the HUD) lands back in game mode,
        /// not on the HUD control that opened it.</summary>
        public virtual bool IsPlayerWindow => false;

        /// <summary>Stable identity used for stack diffing.</summary>
        public abstract string Key { get; }

        /// <summary>The screen's graph declaration — IMMEDIATE MODE: the navigator calls this on every
        /// render; declare controls fresh from live game state each call (no retained tree, no rebuild
        /// bookkeeping); focus persists by <see cref="NineKingsAccess.UI.Graph.ControlId"/> identity.
        /// Declare nothing while the screen's content doesn't exist yet (a raw-capture screen declares
        /// nothing at all).</summary>
        public virtual void Build(NineKingsAccess.UI.Graph.GraphBuilder b) { }

        /// <summary>Keep this screen's per-screen nav state (focus, stop memory, tree expansion) when it
        /// POPS off the stack. Default false: closing a window resets it — reopening starts fresh. Override
        /// true where popping isn't really closing (a panel the game hides briefly) or where resuming your
        /// place is the point.</summary>
        public virtual bool KeepStateOnPop => false;

        /// <summary>The Tab-stop initial focus lands on when the screen first gains a cursor, when that
        /// is not the first stop. Null = the graph's start node. Declarative — unlike a FocusStop
        /// request, it can't be lost to the attach that follows OnPush.</summary>
        public virtual object InitialFocusStop => null;

        /// <summary>Spoken when the screen gains focus. Null/empty = silent.</summary>
        public virtual string ScreenName => null;

        /// <summary>The look key (<see cref="NineKingsAccess.Looks.LookBook"/>) of the picture behind
        /// the screen, which Shift+F2 describes. Null = none.</summary>
        public virtual string Scene => null;

        /// <summary>Stack layer: higher sits on top. Use a <see cref="Layers"/> constant.</summary>
        public virtual int Layer => Layers.Base;

        /// <summary>Is this screen currently showing? Evaluated every frame.</summary>
        public abstract bool IsActive();

        /// <summary>When true, the screen starts with NO focused element — input (arrows) bubbles to the
        /// global handlers, and Tab ENTERS the screen's element tree. Tabbing past the ends returns to
        /// this unfocused state. For an in-game screen whose arrows belong to play.</summary>
        public virtual bool StartUnfocused => false;

        /// <summary>Whether the game's own "press any key" checks (Core.Input.AnyKeyDown) see keys while
        /// this screen has focus. Focus mode hides keys from them everywhere else, so the first key a
        /// player presses to look around doesn't dismiss the screen. For a screen whose only control is
        /// the game's any key (the intro video).</summary>
        public virtual bool GameReadsAnyKey => false;

        /// <summary>
        /// When true (and this is the focused screen), InputManager stops dispatching so raw
        /// keys reach the game (e.g. the key-binding capture dialog, which reads input itself).
        /// </summary>
        public virtual bool CapturesRawInput => false;


        private static readonly NineKingsAccess.Input.InputCategory[] UiOnly = { NineKingsAccess.Input.InputCategory.UI };

        /// <summary>The input categories this screen uses while it's the TOP screen, in priority order
        /// (an identical chord in two categories resolves to the earlier one). Default: plain UI
        /// navigation.</summary>
        public virtual System.Collections.Generic.IReadOnlyList<NineKingsAccess.Input.InputCategory> InputCategories => UiOnly;

        /// <summary>When true, this screen blocks the input categories of screens BELOW it in the stack:
        /// only its own <see cref="InputCategories"/> (plus Global) stay live — a true modal that owns the
        /// keyboard. Default false: a screen claims just its declared categories and lets lower screens'
        /// categories pass through (a popup does not kill the keys of the screen beneath it).</summary>
        public virtual bool Exclusive => false;

        public virtual void OnPush() { }

        public virtual void OnFocus()
        {
            // Screen-change announcement (never interrupt — carried SayTheSpire preference).
            // The Navigator separately announces the focused element within the screen.
            if (!string.IsNullOrEmpty(ScreenName))
                Tts.Speak(ScreenName);
        }

        public virtual void OnUnfocus() { }
        public virtual void OnPop() { }
        /// <summary>Per-frame update for the ACTIVE (top) screen, dispatched by ScreenManager.</summary>
        public virtual void OnUpdate() { }

        // ---- child screen tree (mod-driven sub-screens within a screen) ----
        // A screen can host a single ActiveChild (which can host its own child, forming a chain) — e.g. a
        // dropdown's choice list, a details page. The focused screen is the chain's
        // deepest. The poll-driven OUTER stack lives in ScreenManager; these children are pushed/removed
        // imperatively by their parent. ScreenManager re-syncs focus each frame, so a push/remove here is
        // picked up automatically; removing an outer screen disposes its whole child subtree.

        /// <summary>The screen hosting this one as a child, or null for an outer (poll-driven) screen.</summary>
        public Screen ParentScreen { get; private set; }

        /// <summary>This screen's single active child sub-screen, or null.</summary>
        public Screen ActiveChild { get; private set; }

        /// <summary>The deepest screen in this chain (this screen if it has no active child).</summary>
        public Screen DeepestActiveScreen()
        {
            var s = this;
            while (s.ActiveChild != null) s = s.ActiveChild;
            return s;
        }

        /// <summary>Push a sub-screen as this screen's active child (replacing any existing child). The
        /// child becomes the focused screen; ScreenManager re-syncs focus on its next tick.</summary>
        public void PushChild(Screen child)
        {
            if (child == null || child == ActiveChild) return;
            if (ActiveChild != null) RemoveChild(ActiveChild);
            child.ParentScreen = this;
            ActiveChild = child;
            child.OnPush();
        }

        /// <summary>Remove this screen's active child, disposing its whole subtree first (deepest-first
        /// OnPop). Focus falls back to this screen on the next ScreenManager tick.</summary>
        public void RemoveChild(Screen child)
        {
            if (child == null || ActiveChild != child) return;
            if (child.ActiveChild != null) child.RemoveChild(child.ActiveChild); // recurse: grandchildren first
            child.OnPop();
            NineKingsAccess.UI.Navigation.ScreenClosed(child);
            child.ParentScreen = null;
            ActiveChild = null;
        }
    }
}
