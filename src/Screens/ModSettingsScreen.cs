using System.Collections.Generic;
using System.Linq;
using NineKingsAccess.Settings;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.Screens
{
    /// <summary>
    /// The mod's settings screen — the tabbed category browser. Opened from the <see cref="ModMenuScreen"/>
    /// launcher (Settings entry), not bound directly to a key. Mod-pushed: <see cref="IsActive"/> reads a
    /// static flag <see cref="Open"/> sets. Graph-native: a CATEGORIES tab stop, the selected category's
    /// settings tree (content keys carry the tab, so switching re-keys content only and expansion is
    /// remembered per tab), then the two Reset stops. Escape closes.
    /// </summary>
    public sealed class ModSettingsScreen : Screen
    {
        private static bool s_open;
        public static void Open() { s_open = true; }
        public static void CloseMenu() { s_open = false; }

        public override string Key => "overlay.modsettings";
        public override string ScreenName => Message.Localized("ui", "screen.all_settings").Resolve();
        public override int Layer => Layers.ModSettings;
        public override bool IsActive() => s_open;

        private int _active; // the selected category tab (view state)

        // Explicit tabs (the settings Root holds bindings/announcements/ui, which don't map 1:1 to tabs:
        // the UI tab composes the global announcement settings + the per-element-type overrides).
        // Alphabetical by label, so the tab list is easy to scan.
        private static readonly (string key, string label, string loc)[] Tabs =
        {
            ("input", "Input", "category.input"),
            ("speech", "Speech", "category.speech"),
            ("ui", "UI", "category.ui"),
        };

        // Focus mode is owned by the ModMenuScreen launcher (always open beneath us), so we don't touch it.
        public override void OnPush() { _active = 0; }

        // Escape closes the whole menu.
        public override bool OnBack() { CloseMenu(); return true; }


        public override void Build(GraphBuilder b)
        {
            // The category tabs.
            b.BeginStop("tabs").PushContext(Loc.S("menu.categories", "Categories"), Loc.T("role.list"));
            for (int i = 0; i < Tabs.Length; i++)
            {
                int idx = i;
                b.AddItem(ControlId.Structural("modset:tab:" + Tabs[i].key),
                    GraphNodes.Tab(TabLabelFunc(i), () => _active == idx, () => _active = idx));
            }
            b.PopContext();

            // The selected category's settings tree. Keys are settings PATHS under a per-tab prefix, so a
            // tab switch re-keys the content (tab focus survives) and expansion is remembered per tab.
            string tabKey = _active >= 0 && _active < Tabs.Length ? Tabs[_active].key : null;
            b.BeginStop("content");
            BuildTab(b, tabKey, "modset:" + tabKey + ":");

            // Two standing stops after the tree: reset THIS tab, and reset everything.
            b.BeginStop("resettab").AddItem(ControlId.Structural("modset:resettab"),
                GraphNodes.Button(
                    () => Message.Localized("settings", "reset.tab", new { name = ActiveTabLabel() }).Resolve(),
                    ResetActiveTab));
            b.BeginStop("resetall").AddItem(ControlId.Structural("modset:resetall"),
                GraphNodes.Button(
                    () => Message.Localized("settings", "reset.all").Resolve(),
                    ResetAllSettings));
        }

        private static System.Func<string> TabLabelFunc(int i) => () => Loc.S(Tabs[i].loc, Tabs[i].label);

        private void BuildTab(GraphBuilder b, string key, string k)
        {
            if (key == "input")
            {
                var bindings = ModSettings.Root.Get<CategorySetting>("bindings");
                if (bindings != null)
                    foreach (var s in bindings.Children) ModSettingNodes.Emit(b, s, k);
            }
            else if (key == "ui")
            {
                var annRoot = ModSettings.Root.Get<CategorySetting>("announcements");

                // Announcements: a verbosity preset + a plain on/off per announcement type — the 90%
                // case, first. The full per-type detail (suffix etc.) lives under Per-element overrides.
                if (annRoot != null)
                {
                    b.BeginGroup(ControlId.Structural(k + "announcements"),
                        GraphNodes.Group(() => Loc.S("ui.announcements", "Announcements")));
                    b.AddItem(ControlId.Structural(k + "verbosity"), BuildVerbosityDropdown(annRoot));
                    foreach (var child in annRoot.Children)
                    {
                        if (!(child is CategorySetting annCat) || annCat.Hidden) continue;
                        var enabled = annCat.Get<BoolSetting>("enabled");
                        if (enabled != null)
                        {
                            var en = enabled;
                            b.AddItem(ControlId.Structural(k + "ann." + annCat.Key),
                                GraphNodes.Toggle(() => annCat.Label, en.Get, () => en.Set(!en.Get())));
                        }
                    }
                    b.EndGroup();
                }

                // Per-element overrides, tucked at the bottom: the Global node carries each announcement
                // type's FULL settings (suffix punctuation etc.); then every element type's tri-state
                // inherit/on/off overrides, alphabetical.
                b.BeginGroup(ControlId.Structural(k + "overrides"),
                    GraphNodes.Group(() => Loc.S("ui.element_overrides", "Per-element overrides")));
                if (annRoot != null)
                {
                    b.BeginGroup(ControlId.Structural(k + "overrides.global"),
                        GraphNodes.Group(() => Loc.S("global.group", "Global")));
                    foreach (var s in annRoot.Children) ModSettingNodes.Emit(b, s, k + "g.");
                    b.EndGroup();
                }
                var ui = ModSettings.Root.Get<CategorySetting>("ui");
                if (ui != null)
                    foreach (var s in ui.Children.OrderBy(c => c.Label, System.StringComparer.CurrentCultureIgnoreCase))
                        ModSettingNodes.Emit(b, s, k + "o.");
                b.EndGroup();
            }
            else if (key == "speech")
            {
                // The voice picker, then the settings of the voice it RESOLVES to. Picking a different
                // voice re-renders the params next frame.
                var speech = ModSettings.Root.Get<CategorySetting>("speech");
                if (speech != null)
                {
                    foreach (var s in speech.Children)
                    {
                        if (NineKingsAccess.Speech.SpeechVoicePicker.TryEmit(b, s, NineKingsAccess.Speech.SpeechManager.Default, k)) continue;
                        if (EmitParamsInline(b, s, NineKingsAccess.Speech.SpeechManager.Default, k)) continue;
                        ModSettingNodes.Emit(b, s, k);
                    }
                }
            }
        }

        // Verbosity presets: each names the announcement types it turns OFF (everything else on).
        // The dropdown derives its state from the live toggles — hand-edits read as "Custom".
        private static readonly (string label, string loc, string[] off)[] VerbosityPresets =
        {
            ("Verbose", "preset.verbose", new string[0]),
            ("Standard", "preset.standard", new[] { "position" }),
            ("Concise", "preset.concise", new[] { "role", "tooltip", "position" }),
        };

        internal static NodeVtable BuildVerbosityDropdown(CategorySetting annRoot, string labelOverride = null)
        {
            var visible = annRoot.Children.OfType<CategorySetting>().Where(c => !c.Hidden)
                .Select(c => (Key: c.Key, Enabled: c.Get<BoolSetting>("enabled")))
                .Where(t => t.Enabled != null).ToList();

            var labels = VerbosityPresets.Select(p => Loc.S(p.loc, p.label)).ToList();
            labels.Add(Loc.S("preset.custom", "Custom"));

            int Current()
            {
                for (int i = 0; i < VerbosityPresets.Length; i++)
                {
                    var off = VerbosityPresets[i].off;
                    bool match = true;
                    foreach (var t in visible)
                        if (t.Enabled.Get() == System.Array.IndexOf(off, t.Key) >= 0) { match = false; break; }
                    if (match) return i;
                }
                return VerbosityPresets.Length; // Custom
            }

            void Apply(int idx)
            {
                if (idx < 0 || idx >= VerbosityPresets.Length) return; // choosing Custom = keep as-is
                var off = VerbosityPresets[idx].off;
                foreach (var t in visible)
                    t.Enabled.Set(System.Array.IndexOf(off, t.Key) < 0);
            }

            // "Custom" is a derived display state, not a choice — mark it virtual.
            return ModSettingNodes.ChoiceDropdown(labelOverride ?? Loc.S("ui.verbosity", "Verbosity"),
                labels, Current, Apply, selectableCount: VerbosityPresets.Length);
        }

        private string ActiveTabLabel()
            => _active >= 0 && _active < Tabs.Length ? Loc.S(Tabs[_active].loc, Tabs[_active].label) : "";

        // The settings subtrees each tab renders — what its Reset button restores.
        private static string[] ResetRootsFor(string key)
        {
            switch (key)
            {
                case "input": return new[] { "bindings" };
                case "speech": return new[] { "speech" };
                case "ui": return new[] { "announcements", "ui" };
                default: return new string[0];
            }
        }

        private void ResetActiveTab()
        {
            var key = _active >= 0 && _active < Tabs.Length ? Tabs[_active].key : null;
            if (key == null) return;
            ModSettings.Batch(() =>
            {
                foreach (var path in ResetRootsFor(key))
                    ModSettings.GetCategory(path)?.ResetToDefault();
            });
            Tts.Speak(Message.Localized("settings", "reset.tab_done", new { name = ActiveTabLabel() }).Resolve());
        }

        private void ResetAllSettings()
        {
            ModSettings.Batch(() =>
            {
                foreach (var s in ModSettings.Root.Children) s.ResetToDefault();
            });
            Tts.Speak(Message.Localized("settings", "reset.all_done").Resolve());
        }

        // Render a config's voice settings FLAT beside the voice picker — only the ones the voice it
        // currently resolves to takes (no rate/volume while a screen reader speaks). Returns true when
        // the setting was the params subtree so the caller skips it.
        internal static bool EmitParamsInline(GraphBuilder b, Setting s, NineKingsAccess.Speech.SpeechConfig config, string prefix)
        {
            if (!(s is CategorySetting pc) || pc.Key != "params") return false;
            if (config != null)
                foreach (var c in pc.Children)
                    if (config.ParamApplies(c.Key))
                        ModSettingNodes.Emit(b, c, prefix + pc.Key + "."); // keys keep the subtree path (stable ids)
            return true;
        }
    }
}
