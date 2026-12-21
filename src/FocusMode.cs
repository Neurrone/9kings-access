using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace NineKingsAccess
{
    /// <summary>
    /// While active, the game's own keyboard does nothing and the mod owns every key. The game reads its
    /// keys through Unity Input System actions: its gameplay actions (<c>Core.Input.InputClass</c>, a
    /// <c>GameInput</c>), the UI module's navigate/submit/cancel actions, and private <c>GameInput</c>
    /// copies that components make for themselves (<c>UIFocusSimple</c>, whose Escape presses a panel's
    /// back button). Focus mode overrides every <c>&lt;Keyboard&gt;</c> binding in every enabled asset
    /// with an empty path, so the game sees no key at all; the game's "any key" checks, which read
    /// Unity's legacy input, are patched to see nothing either, unless the focused screen opts in
    /// (<see cref="Screens.Screen.GameReadsAnyKey"/>);
    /// mouse and gamepad bindings stay. Releasing removes the overrides. The game has no rebinding of its
    /// own, so removing all overrides restores exactly its bindings.
    ///
    /// Our own keys are read by <see cref="Input.InputManager"/> straight from the keyboard, independent of
    /// this. Text fields read typed characters through Unity's text events, which this does not touch.
    /// </summary>
    public static class FocusMode
    {
        private static bool _on;
#if !IL2CPP
        private static readonly List<InputActionAsset> _muted = new List<InputActionAsset>();
        private static readonly List<InputAction> _enabled = new List<InputAction>();
        private static readonly HashSet<InputActionAsset> _live = new HashSet<InputActionAsset>();
#endif

        public static bool Active => _on;

        /// <summary>Whether the game's "any key" checks see the keyboard right now: always with focus
        /// mode off or no mod screen up, else only when the focused screen opts in.</summary>
        public static bool GameSeesAnyKey
        {
            get
            {
                if (!_on) return true;
                var screen = Screens.ScreenManager.Current;
                return screen == null || screen.GameReadsAnyKey;
            }
        }

        public static void Set(bool on)
        {
            if (on == _on) return;
            _on = on;
            if (on) Apply();
            else Release();
        }

        /// <summary>Per frame: mute any asset the game created since the last frame (a scene load builds a
        /// fresh UI module; the game rebuilds its <c>GameInput</c> on reinitialisation).</summary>
        public static void Tick()
        {
            if (!_on) return;
            Apply();
#if IL2CPP
            KeyboardInUse();
#endif
        }

#if IL2CPP
        // IL2CPP: the game's build stripped Unity's binding-override methods (ApplyBindingOverride,
        // RemoveAllBindingOverrides, ListEnabledActions), so the Input System's keyboard device is
        // switched off instead. The game's actions then see no key, as with the overrides; the mod reads
        // keys through Unity's legacy input, which the device does not feed. Mouse and gamepad stay.
        private static Keyboard _keyboard;

        private static void Apply()
        {
            var keyboard = Keyboard.current ?? _keyboard;
            if (keyboard == null) return;
            if (_keyboard != null && _keyboard.Pointer != keyboard.Pointer) Release(); // a new keyboard device
            _keyboard = keyboard;
            if (!keyboard.enabled)
                return;
            InputSystem.DisableDevice(keyboard);
            Main.Log?.Log("FocusMode: disabled the game's keyboard device " + keyboard.name);
        }

        // The game goes into gamepad mode while a card is held by the gamepad pick-up (which CardDrag
        // uses), and back when it sees a key (Core.Input.UpdateInputType). With the keyboard device off
        // it never sees one, and stays in gamepad mode: the tutorial then waits for a gamepad button. So
        // a key press makes the same change here, in the same way: set the device, tell the listeners.
        private static void KeyboardInUse()
        {
            if (!UnityEngine.Input.anyKey || Core.Input.InputDevice != Core.InputType.Gamepad) return;
            if (GameplayInterface.GameplayUI_HoverCardView.m_GamepadDragOwner != null) return;
            Core.Input.InputDevice = Core.InputType.Keyboard;
            Core.Input.OnInputDeviceChange?.Invoke(Core.InputType.Gamepad, Core.InputType.Keyboard);
        }

        private static void Release()
        {
            var keyboard = _keyboard;
            _keyboard = null;
            if (keyboard == null || keyboard.enabled) return;
            try { InputSystem.EnableDevice(keyboard); }
            catch (Exception e) { Main.Log?.Error("FocusMode: could not enable the keyboard: " + e.Message); }
        }
#else
        private static void Apply()
        {
            CollectGameAssets();

            // Restore and forget assets the game has stopped using (a UIFocusSimple makes a fresh
            // GameInput each time its panel opens), so the list doesn't grow over a session.
            for (int i = _muted.Count - 1; i >= 0; i--)
            {
                var asset = _muted[i];
                if (asset != null && _live.Contains(asset)) continue;
                if (asset != null) Restore(asset);
                _muted.RemoveAt(i);
            }

            foreach (var asset in _live)
            {
                if (_muted.Contains(asset)) continue;
                int count = Mute(asset);
                _muted.Add(asset);
                if (count > 0) Main.Log?.Log("FocusMode: muted " + count + " keyboard bindings in " + asset.name);
            }
        }

        private static void Release()
        {
            foreach (var asset in _muted)
                if (asset != null) Restore(asset);
            _muted.Clear();
        }

        private static void Restore(InputActionAsset asset)
        {
            try { asset.RemoveAllBindingOverrides(); }
            catch (Exception e) { Main.Log?.Error("FocusMode: could not restore " + asset.name + ": " + e.Message); }
        }

        // Into _live: the game's assets, plus every other enabled asset (the private GameInput copies
        // components make for themselves).
        private static void CollectGameAssets()
        {
            _live.Clear();
            var gameInput = Core.Input.InputClass;
            if (gameInput != null && gameInput.asset != null) _live.Add(gameInput.asset);
            var es = EventSystem.current;
            if (es != null && es.currentInputModule is InputSystemUIInputModule ui && ui.actionsAsset != null)
                _live.Add(ui.actionsAsset);
            _enabled.Clear();
            InputSystem.ListEnabledActions(_enabled);
            for (int i = 0; i < _enabled.Count; i++)
            {
                var asset = _enabled[i].actionMap?.asset;
                if (asset != null) _live.Add(asset);
            }
        }

        private static int Mute(InputActionAsset asset)
        {
            int count = 0;
            foreach (var action in asset)
            {
                var bindings = action.bindings;
                for (int i = 0; i < bindings.Count; i++)
                {
                    var path = bindings[i].path;
                    if (path == null || !path.StartsWith("<Keyboard>", StringComparison.OrdinalIgnoreCase)) continue;
                    action.ApplyBindingOverride(i, "");
                    count++;
                }
            }
            return count;
        }
#endif
    }

    // The game's "press any key" checks (end screens, quest completion, the intro) read Unity's legacy
    // input through these two getters. Focus mode hides keys from them; see FocusMode.GameSeesAnyKey.
    [HarmonyLib.HarmonyPatch(typeof(Core.Input), nameof(Core.Input.AnyKeyDown), HarmonyLib.MethodType.Getter)]
    internal static class AnyKeyDownPatch
    {
        private static bool Prefix(ref bool __result)
        {
            if (FocusMode.GameSeesAnyKey) return true;
            __result = false;
            return false;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(Core.Input), nameof(Core.Input.AnyKey), HarmonyLib.MethodType.Getter)]
    internal static class AnyKeyPatch
    {
        private static bool Prefix(ref bool __result)
        {
            if (FocusMode.GameSeesAnyKey) return true;
            __result = false;
            return false;
        }
    }
}
