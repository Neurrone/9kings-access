using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NineKingsAccess.Input;
using NineKingsAccess.Screens;
using NineKingsAccess.Settings;
using UnityEngine;

namespace NineKingsAccess
{
    /// <summary>
    /// The reloadable feature MODULE: everything the mod does, minus what can never reload (the host:
    /// entry point, Ticker, dev-server socket, module loader; see <c>src/Host/Plugin.cs</c>). The host
    /// byte-loads this assembly and drives it through <see cref="Modularity.IModModule"/>:
    /// <see cref="Load"/> once, <see cref="Tick"/> per frame, and <see cref="Dispose"/> to undo every
    /// persistent game-side hook so a fresh generation can hot-swap in without a restart. Host services
    /// are plain statics on <c>Main</c> (Log, ModDir, Enabled).
    /// </summary>
    public sealed class ModuleMain : Modularity.IModModule
    {
        private static ModLogger Log => Main.Log;
        private static bool Enabled => Main.Enabled;

        private static Harmony _harmony;

        public void Load()
        {
            try
            {
                // Focus mode engages on the first frame the game's input exists (Dispose turned the
                // previous generation's off).
                _bootFocusPending = true;
                Localization.LocalizationManager.Initialize(); // wire Message's resolver early
                MacNative.Preload(); // macOS: Loadstar by absolute path, before settings open speech
                WindowsNative.Preload(); // the same on Windows
                // Per-GENERATION Harmony id: Dispose unpatches by id, and a fixed id would strip a newer
                // generation's patches if an old Dispose ever ran late.
                _harmony = new Harmony("NineKingsAccess.gen" + Modularity.ModuleLoader.Generation);
                _harmony.PatchAll(Assembly.GetExecutingAssembly());
#if IL2CPP
                GameScreens.Gameplay.TroopDamageDetour.Install(); // a native detour, not a patch; see there
#endif
                RegisterInput();
                // Settings tree (the mod menu's tabs are its top-level categories). Built before load so
                // saved config overrides the defaults.
                BuildSettings();
                ModSettings.Initialize(System.IO.Path.Combine(Application.persistentDataPath, "NineKingsAccess"));
                // Speech comes up AFTER settings load so the persisted voice choices apply.
                Speech.SpeechManager.Initialize();
                ScreenManager.Initialize();

#if DEBUG
                // Module-owned dev routes on the host's dev server (inert unless the server started).
                Dev.DevModuleRoutes.Register();
#endif

                Log.Log("NineKingsAccess module initialized. " + BuildStamp());
                Tts.Speak(Loc.T("app.loaded"));
            }
            catch (Exception e)
            {
                Log.Error("Module initialization failed: " + e);
            }
        }

        /// <summary>Undo every persistent game-side hook Load created (see IModModule docs). Runs BEFORE
        /// the next generation loads: our systems are process-global, and two live generations would
        /// double-subscribe and double-speak.</summary>
        public void Dispose()
        {
            try { ScreenManager.Shutdown(); } catch (Exception e) { Log?.Error("[dispose] screens: " + e); }
            try { FocusMode.Set(false); } catch (Exception e) { Log?.Error("[dispose] focus: " + e); }
            try { Speech.SpeechManager.Shutdown(); } catch (Exception e) { Log?.Error("[dispose] speech: " + e); }
            try { _harmony?.UnpatchSelf(); } catch (Exception e) { Log?.Error("[dispose] harmony: " + e); }
#if IL2CPP
            try { GameScreens.Gameplay.TroopDamageDetour.Uninstall(); } catch (Exception e) { Log?.Error("[dispose] damage detour: " + e); }
#endif
            _harmony = null;
#if DEBUG
            try { Dev.DevModuleRoutes.Unregister(); } catch (Exception e) { Log?.Error("[dispose] dev routes: " + e); }
#endif
        }

        // The loaded DLL's build time, logged at startup to confirm which build is running.
        private static string BuildStamp()
        {
            var asm = Assembly.GetExecutingAssembly();
            return "Build " + asm.GetName().Name;
        }

        // Focus mode starts ON, engaged on the first frame the game's input exists. One-shot per load: a
        // later manual toggle-off stays off.
        private static bool _bootFocusPending = true;

        // React to the host's master switch: drop focus mode once so the game's own keyboard comes back,
        // then idle.
        private static bool _wasEnabled = true;

        public void Tick()
        {
            if (!Enabled)
            {
                if (_wasEnabled)
                {
                    _wasEnabled = false;
                    try { FocusMode.Set(false); } catch (Exception e) { Log?.Error("[tick] focus off: " + e); }
                }
                return;
            }
            _wasEnabled = true;
            if (_bootFocusPending && Core.Input.InputClass != null)
            {
                _bootFocusPending = false;
                FocusMode.Set(true); // silent: the first screen announcement signals we're live
            }
            Localization.LocalizationManager.Tick(); // pick up a live game-language swap
            FocusMode.Tick(); // mute any input asset the game created since the last frame
            InputManager.Tick();
            ScreenManager.Tick();
            GameScreens.TutorialPopups.Tick(); // the game's tutorial boxes, whatever screen is up
        }

        private static void BuildSettings()
        {
            var bindings = new CategorySetting("bindings", "Input", localizationKey: "category.input");
            // DISPLAY tree only: registration categories (the input semantics: claim chain, conflict
            // scope) are untouched.
            var displayCats = new[]
            {
                ("general", "General", new[] { InputCategory.Global }),
                ("ui", "Menus", new[] { InputCategory.UI }),
                ("battle", "Battle", new[] { InputCategory.Battle }),
            };
            foreach (var (key, label, cats) in displayCats)
            {
                var catGroup = new CategorySetting(key, label, localizationKey: "input." + key);
                // Ungrouped actions sit at the category root; grouped ones nest in named sub-trees.
                // Display order: the sub-trees first (alphabetical by localized label), then the root
                // rebind rows (alphabetical too).
                var leaves = new List<BindingSetting>();
                var subGroups = new Dictionary<string, List<BindingSetting>>();
                foreach (var a in InputManager.Actions)
                {
                    if (Array.IndexOf(cats, a.Category) < 0) continue;
                    var row = new BindingSetting(a);
                    if (a.Group == null) { leaves.Add(row); continue; }
                    if (!subGroups.TryGetValue(a.Group, out var rows))
                        subGroups[a.Group] = rows = new List<BindingSetting>();
                    rows.Add(row);
                }
                foreach (var g in subGroups.Keys.OrderBy(
                    k => Localization.LocalizationManager.GetOrDefault("settings", "input.group." + k, k),
                    StringComparer.CurrentCultureIgnoreCase))
                {
                    var sub = new CategorySetting(g, g, localizationKey: "input.group." + g);
                    foreach (var b in subGroups[g].OrderBy(r => r.Label, StringComparer.CurrentCultureIgnoreCase))
                        sub.Add(b);
                    catGroup.Add(sub);
                }
                foreach (var b in leaves.OrderBy(r => r.Label, StringComparer.CurrentCultureIgnoreCase))
                    catGroup.Add(b);
                bindings.Add(catGroup);
            }
            ModSettings.Root.Add(bindings);

            // UI = per-announcement settings (global toggles) + per-element-type overrides, discovered by
            // reflection. Creates "announcements" + "ui" categories under the settings Root.
            UI.Announcements.AnnouncementRegistry.RegisterDefaults();
            // The graph announcer consults the same announcement settings (per control type + per kind).
            UI.Graph.GraphAnnouncer.PartFilter = (type, part) =>
                UI.Announcements.AnnouncementRegistry.PartEnabled(type?.Key, part.Kind);
            // Group headers speak their expanded/collapsed state.
            UI.Graph.GraphAnnouncer.ExpandedStateText = expanded =>
                Loc.T(expanded ? "role.expanded" : "role.collapsed");
            UI.Graph.GraphAnnouncer.PositionText = (index, count) =>
                Loc.T("nav.position", new { index, count });

            // Speech tab: the voice pick + its settings subtree.
            var speech = new CategorySetting("speech", "Speech", localizationKey: "category.speech");
            Speech.SpeechManager.RegisterSettings(speech);
            ModSettings.Root.Add(speech);
        }

        private static bool InBattle() => GameScreens.Gameplay.Battle.Bar() != null;

        private static void RegisterInput()
        {
            // ---- Global: always live, even when focus mode is off (handlers self-gate as needed) ----
            // Mod menu: Ctrl+M, available everywhere (fires in either focus mode).
            InputManager.Register("mod.menu", "Open mod menu", InputCategory.Global,
                () => ModMenuScreen.Toggle()).AddBinding(KeyCode.M, ctrl: true);

            // Shift+Slash (question mark): the keys that work on this screen.
            InputManager.Register("ui.keys", "List keys", InputCategory.Global,
                () => KeyList.Open()).AddBinding(KeyCode.Slash, shift: true);

            // ---- UI: screen/menu navigation (dispatched into the active navigator) ----
            InputManager.Register("ui.up", "Navigate up", InputCategory.UI).ListedWith("move").AddBinding(KeyCode.UpArrow).Repeating();
            InputManager.Register("ui.down", "Navigate down", InputCategory.UI).ListedWith("move").AddBinding(KeyCode.DownArrow).Repeating();
            InputManager.Register("ui.left", "Navigate left", InputCategory.UI).ListedWith("move").AddBinding(KeyCode.LeftArrow).Repeating();
            InputManager.Register("ui.right", "Navigate right", InputCategory.UI).ListedWith("move").AddBinding(KeyCode.RightArrow).Repeating();
            InputManager.Register("ui.next", "Next region", InputCategory.UI).ListedWith("region").AddBinding(KeyCode.Tab).Repeating();
            InputManager.Register("ui.prev", "Previous region", InputCategory.UI).ListedWith("region").AddBinding(KeyCode.Tab, shift: true).Repeating();
            // Home/End jump to the first/last item: a list's ends, a tree's current depth's ends, a
            // sheet's very first/last cell (and a live search's first/last hit).
            InputManager.Register("ui.home", "Jump to first item", InputCategory.UI).ListedWith("ends").AddBinding(KeyCode.Home);
            InputManager.Register("ui.end", "Jump to last item", InputCategory.UI).ListedWith("ends").AddBinding(KeyCode.End);
            InputManager.Register("ui.activate", "Activate control", InputCategory.UI)
                .AddBinding(KeyCode.Return).AddBinding(KeyCode.KeypadEnter);
            InputManager.Register("ui.secondary", "Secondary action", InputCategory.UI).AddBinding(KeyCode.Backspace);
            InputManager.Register("ui.back", "Back", InputCategory.UI).AddBinding(KeyCode.Escape);
            InputManager.Register("ui.tooltip", "Read details", InputCategory.UI)
                .AddBinding(KeyCode.Space);
            // F2 describes the picture of the focused thing; Shift+F2 the one behind the screen.
            InputManager.Register("ui.look", "Describe picture", InputCategory.UI).AddBinding(KeyCode.F2);
            InputManager.Register("ui.look_scene", "Describe background", InputCategory.UI).AddBinding(KeyCode.F2, shift: true);
            // F1 reads the game's tutorial box again (the one showing, else the last one).
            InputManager.Register("ui.tutorial", "Read tutorial again", InputCategory.UI,
                () => GameScreens.TutorialPopups.Reread()).AddBinding(KeyCode.F1);
            // Backslash: keyboard drag-and-drop where a control declares OnDrag.
            InputManager.Register("ui.drag", "Pick up or place", InputCategory.UI)
                .AddBinding(KeyCode.Backslash);
            InputManager.Register("ui.delete", "Remove", InputCategory.UI).AddBinding(KeyCode.Delete);
            // Any screen's grid (the kingdom, the merchant's wares, the perks board); again for the next.
            InputManager.Register("ui.go_grid", "Go to grid", InputCategory.UI, () =>
            {
                if (!NineKingsAccess.UI.Navigation.JumpToGrid()) Tts.Speak(Loc.T("nav.no_grid"), interrupt: true);
            }).AddBinding(KeyCode.G);
            // Ctrl+Up/Down jump between regions of a sheet (handled only when focus is inside one).
            InputManager.Register("ui.regionPrev", "Previous sheet region", InputCategory.UI).ListedWith("sheet")
                .AddBinding(KeyCode.UpArrow, ctrl: true).Repeating();
            InputManager.Register("ui.regionNext", "Next sheet region", InputCategory.UI).ListedWith("sheet")
                .AddBinding(KeyCode.DownArrow, ctrl: true).Repeating();

            // ---- Battle: the base attack, on the kingdom screen ----
            InputManager.Register("battle.prev_target", "Previous target", InputCategory.Battle,
                () => GameScreens.Gameplay.Battle.StepTarget(-1)).AddBinding(KeyCode.LeftBracket).AvailableWhen(InBattle);
            InputManager.Register("battle.next_target", "Next target", InputCategory.Battle,
                () => GameScreens.Gameplay.Battle.StepTarget(1)).AddBinding(KeyCode.RightBracket).AvailableWhen(InBattle);
            InputManager.Register("battle.fire", "Fire base attack", InputCategory.Battle,
                () => GameScreens.Gameplay.Battle.Fire()).AddBinding(KeyCode.Backslash).AvailableWhen(InBattle);

            // ---- Kingdom: the speed controls, top right (1 to 3 are the game's own speed keys) ----
            InputManager.Register("kingdom.pause", "Pause", InputCategory.Kingdom,
                () => GameScreens.Gameplay.Hud.PressSpeed(GameScreens.Gameplay.Hud.SpeedKey.Pause)).AddBinding(KeyCode.BackQuote);
            InputManager.Register("kingdom.speed_normal", "Normal speed", InputCategory.Kingdom,
                () => GameScreens.Gameplay.Hud.PressSpeed(GameScreens.Gameplay.Hud.SpeedKey.Normal)).AddBinding(KeyCode.Alpha1);
            InputManager.Register("kingdom.speed_fast", "Fast speed", InputCategory.Kingdom,
                () => GameScreens.Gameplay.Hud.PressSpeed(GameScreens.Gameplay.Hud.SpeedKey.Fast)).AddBinding(KeyCode.Alpha2);
            InputManager.Register("kingdom.speed_fastest", "Fastest speed", InputCategory.Kingdom,
                () => GameScreens.Gameplay.Hud.PressSpeed(GameScreens.Gameplay.Hud.SpeedKey.Fastest)).AddBinding(KeyCode.Alpha3);
            InputManager.Register("kingdom.auto_attack", "Auto attack", InputCategory.Kingdom,
                () => GameScreens.Gameplay.Hud.PressSpeed(GameScreens.Gameplay.Hud.SpeedKey.Auto)).AddBinding(KeyCode.Alpha4);
            // Jumps to the kingdom screen's stops.
            InputManager.Register("kingdom.go_hand", "Go to hand", InputCategory.Kingdom,
                () => GameScreens.Gameplay.KingdomScreen.JumpToHand()).AddBinding(KeyCode.H);
            InputManager.Register("kingdom.go_pit", "Go to the Pit", InputCategory.Kingdom,
                () => GameScreens.Gameplay.KingdomScreen.JumpToPit()).AddBinding(KeyCode.P);
            InputManager.Register("kingdom.go_status", "Go to status", InputCategory.Kingdom,
                () => GameScreens.Gameplay.KingdomScreen.Jump(GameScreens.Gameplay.KingdomScreen.StatusStop, "game.status")).AddBinding(KeyCode.S);
            InputManager.Register("kingdom.go_timeline", "Go to timeline", InputCategory.Kingdom,
                () => GameScreens.Gameplay.KingdomScreen.Jump(GameScreens.Gameplay.Hud.TimelineStop, "game.timeline")).AddBinding(KeyCode.T);

            // ---- Perks: a king's perks, in single player and before a multiplayer game ----
            InputManager.Register("perks.go_hand", "Go to hand", InputCategory.Perks,
                () => GameScreens.Gameplay.KingdomScreen.Jump(GameScreens.KingSelect.PerksScreen.HandStop, "perks.hand")).AddBinding(KeyCode.H);
        }
    }
}
