using System;
using System.Collections.Generic;

namespace NineKingsAccess.Screens
{
    /// <summary>
    /// Resolves the active screen stack each frame by asking every registered screen whether it is
    /// shown (poll-and-diff, robust to the game rebuilding its panels) and dispatches lifecycle events.
    /// The stack is ordered bottom→top by Layer; Current is the top (the focused screen). Ticked from
    /// the module's Tick.
    /// </summary>
    public static class ScreenManager
    {
        // Registered screens, kept sorted by Layer (stable: equal layers keep registration order), so a
        // frame's resolve needs no sort.
        private static readonly List<Screen> _registered = new List<Screen>();
        // The stack, and the buffer the next frame's active set is resolved into; swapped after each diff.
        private static List<Screen> _stack = new List<Screen>();
        private static List<Screen> _next = new List<Screen>();
        private static readonly List<Screen> _chain = new List<Screen>();
        private static Screen _focused; // the deepest screen the navigator is currently attached to

        /// <summary>The screen focus just moved AWAY from (set before the new screen's OnFocus) — lets a
        /// screen react to what it's returning from.</summary>
        public static Screen PreviousFocused { get; private set; }

        // The focused screen = the deepest active child of the top outer screen (== the top when no
        // child sub-screens are pushed).
        public static Screen Current => _stack.Count > 0 ? _stack[_stack.Count - 1].DeepestActiveScreen() : null;
        public static IReadOnlyList<Screen> Stack => _stack;

        /// <summary>Fill <paramref name="into"/> with the active screens in focus-priority order — the
        /// focused screen first (top outer screen's deepest child), then outward/down to the base. This is
        /// the order the input claim-chain walks: a deeper screen's categories shadow a shallower one's.</summary>
        public static void FocusedFirst(List<Screen> into)
        {
            into.Clear();
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                _chain.Clear();
                for (var s = _stack[i]; s != null; s = s.ActiveChild) _chain.Add(s); // outer → deepest
                for (int j = _chain.Count - 1; j >= 0; j--) into.Add(_chain[j]);    // deepest → outer
            }
        }

        public static void Register(Screen screen)
        {
            int at = _registered.Count;
            while (at > 0 && _registered[at - 1].Layer > screen.Layer) at--;
            _registered.Insert(at, screen);
        }

        public static void Tick()
        {
            Resolve();            // poll the outer (game-driven) screens into _next
            ApplyDiff();          // push/pop on the persistent stack
            SyncFocus();          // focus the deepest screen (outer changes; before OnUpdate)
            Current?.OnUpdate();  // may push/remove child sub-screens
            SyncFocus();          // re-sync if OnUpdate (or this frame's input) changed the child tree
            // Standardized first-focus: once the focused screen has built its content (some build lazily in
            // OnUpdate), make sure something is focused. No-op when focus already exists or the screen is
            // intentionally unfocused.
            NineKingsAccess.UI.Navigation.EnsureFocus();
        }

        /// <summary>Module unload: close every screen (deepest first), so each screen's OnPop runs
        /// before the next generation registers its own.</summary>
        public static void Shutdown()
        {
            for (int i = _stack.Count - 1; i >= 0; i--) PopTree(_stack[i]);
            _stack.Clear();
            _next.Clear();
            _registered.Clear();
            _focused = null;
            PreviousFocused = null;
        }

        // Active screens, bottom (low layer) → top (high layer).
        private static void Resolve()
        {
            _next.Clear();
            for (int i = 0; i < _registered.Count; i++)
                if (SafeIsActive(_registered[i])) _next.Add(_registered[i]);
        }

        private static bool SafeIsActive(Screen s)
        {
            try { return s.IsActive(); }
            catch (Exception e)
            {
                Main.Log?.Error("Screen.IsActive threw for '" + s.Key + "': " + e.Message);
                return false;
            }
        }

        // Diff the polled active set against the persistent stack: pop outer screens that went inactive
        // (each with its whole child subtree, top→bottom) and push newly-active ones (bottom→top). Focus
        // is handled separately by SyncFocus so child-tree changes and outer changes go through one path.
        private static void ApplyDiff()
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
                if (!_next.Contains(_stack[i])) PopTree(_stack[i]);
            for (int i = 0; i < _next.Count; i++)
                if (!_stack.Contains(_next[i])) { var s = _next[i]; Safe(() => s.OnPush(), s, "OnPush"); }
            var swap = _stack;
            _stack = _next;
            _next = swap;
        }

        // An outer screen leaving the stack disposes its child subtree (deepest-first), then OnPops itself.
        private static void PopTree(Screen s)
        {
            if (s.ActiveChild != null) s.RemoveChild(s.ActiveChild);
            Safe(() => s.OnPop(), s, "OnPop");
            // Closing a screen clears its nav state (reopening starts fresh), except screens that opt out.
            if (!s.KeepStateOnPop) NineKingsAccess.UI.Navigation.ScreenClosed(s);
        }

        // Re-attach the navigator whenever the deepest (focused) screen changes — from an outer push/pop
        // OR a child-tree push/remove. Idempotent (no-op when the focused screen is unchanged).
        private static void SyncFocus()
        {
            var cur = Current;
            if (ReferenceEquals(cur, _focused)) return;
            _focused?.OnUnfocus();
            PreviousFocused = _focused;
            _focused = cur;
            Safe(() => cur?.OnFocus(), cur, "OnFocus"); // speaks the screen name
            // Bind the navigator; the initial-focus landing is announced by EnsureFocus once the screen's
            // content exists (handles lazy builds + build-time silent Attach uniformly).
            NineKingsAccess.UI.Navigation.Attach(cur);
            // Closing a window the player opened from play back onto a screen that starts unfocused (the
            // HUD) lands in game mode, not on the HUD control that opened it. Right after Attach restores
            // the HUD state, before EnsureFocus announces it.
            if (cur != null && cur.StartUnfocused && PreviousFocused != null && PreviousFocused.IsPlayerWindow)
                NineKingsAccess.UI.Navigation.Blur();
        }

        private static void Safe(Action a, Screen s, string hook)
        {
            try { a(); }
            catch (Exception e) { Main.Log?.Error("Screen." + hook + " threw for '" + (s?.Key ?? "?") + "': " + e); }
        }

        public static void Initialize()
        {
            _registered.Clear();
            NineKingsAccess.GameScreens.FrontEndScreens.Register();
            NineKingsAccess.GameScreens.KingSelect.KingSelectScreens.Register();
            NineKingsAccess.GameScreens.RunStart.RunStartScreens.Register();
            NineKingsAccess.GameScreens.Gameplay.GameplayScreens.Register();
            NineKingsAccess.GameScreens.AfterGame.AfterGameScreens.Register();
            NineKingsAccess.GameScreens.Multiplayer.MultiplayerScreens.Register();
            NineKingsAccess.GameScreens.Challenges.ChallengeScreens.Register();
            Register(new ModMenuScreen());
            Register(new ModSettingsScreen());
            // ModKeyCaptureScreen, VoiceTreeScreen, ChoiceSubmenuScreen and DetailsScreen are CHILD
            // screens pushed on the current screen via their static Open(...), never registered.

            Main.Log?.Log("ScreenManager: " + _registered.Count + " screens registered.");
        }
    }
}
