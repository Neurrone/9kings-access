using System;
using System.Collections.Generic;
using Loadstar;
using Loadstar.Speech;
using NineKingsAccess.Settings;

namespace NineKingsAccess.Speech
{
    /// <summary>
    /// Owns the Loadstar speech context (<c>libloadstar.dylib</c> in the plugin's Native folder, with <c>libprism.dylib</c> for
    /// the screen readers) and the UI queue (0, sequential; never interrupts by default). The DEFAULT
    /// config is the root Speech settings and drives all speech. Every utterance is a flat profile
    /// handed to the library, which resolves it against its voice tree off the game thread — nothing
    /// here blocks, renders, or touches COM. <see cref="Tts"/> is the call-site facade.
    /// </summary>
    public static class SpeechManager
    {
        private const uint ExpectedAbi = 1;
        private static bool _initialized;
        private static StringSetting _voiceSetting; // the DEFAULT config's voice pick
        private static List<SpeechCategory> _tree;
        private static ulong _treeGeneration;

        /// <summary>The live library context; null until <see cref="EnsureContext"/> opened it (or if
        /// loadstar.dll is missing — then the mod is mute and says so in the log).</summary>
        public static SpeechContext Context { get; private set; }

        /// <summary>The sequential queue every announcement goes through (queue 0 always exists).</summary>
        public const uint UiQueue = 0;

        /// <summary>The default speech config — the root Speech settings; everything speaks through it.</summary>
        public static SpeechConfig Default { get; private set; }

        /// <summary>Open the library context once (settings-build time, so the voice tree can be shown).
        /// Waits briefly for the first probe — tens of milliseconds; the library never blocks after that.</summary>
        public static void EnsureContext()
        {
            if (Context != null) return;
            try
            {
                // The bindings in src/Audio/Loadstar match one ABI; a library built for another would
                // misread every call.
                uint abi = Loadstar.Native.ls_abi_version();
                if (abi != ExpectedAbi)
                {
                    Main.Log?.Error("[speech] libloadstar ABI " + abi + " does not match the bindings' ABI " + ExpectedAbi + " — no speech. Re-copy the bindings from external/loadstar.");
                    return;
                }
                var ctx = SpeechContext.Open(); // Loadstar finds Prism beside itself
                var t0 = DateTime.UtcNow;
                while (ctx.Generation == 0 && (DateTime.UtcNow - t0).TotalMilliseconds < 2000)
                    System.Threading.Thread.Sleep(2);
                Context = ctx;
                _tree = null;
                Main.Log?.Log("[speech] loadstar speech open in " + (DateTime.UtcNow - t0).TotalMilliseconds.ToString("F0") + " ms; prism: "
                    + (string.IsNullOrEmpty(ctx.PrismVersion) ? "not loaded" : ctx.PrismVersion));
            }
            catch (DllNotFoundException e) { Main.Log?.Error("[speech] Loadstar could not be loaded from the plugin folder (missing, or a library it needs is missing) — no speech. " + e.Message); }
            catch (EntryPointNotFoundException e) { Main.Log?.Error("[speech] loadstar.dll is too old (missing lv_* exports) — no speech. " + e.Message); }
            catch (Exception e) { Main.Log?.Error("[speech] speech context failed to open — no speech. " + e); }
        }

        /// <summary>The voice tree snapshot (categories in rank order with their voices), re-read when
        /// the library publishes a new generation.</summary>
        public static IReadOnlyList<SpeechCategory> Tree()
        {
            if (Context == null) return Array.Empty<SpeechCategory>();
            ulong g = Context.Generation;
            if (_tree == null || g != _treeGeneration)
            {
                _tree = Context.GetTree();
                _treeGeneration = g;
            }
            return _tree;
        }

        /// <summary>Build the DEFAULT config into the Speech category (voice pick + synthesizer params),
        /// and adopt it as <see cref="Default"/>.</summary>
        public static void RegisterSettings(CategorySetting speechCategory)
        {
            EnsureContext();
            BuildConfigSchema(speechCategory);
            _voiceSetting = speechCategory.Get<StringSetting>("voice");
            if (_voiceSetting != null) _voiceSetting.Changed += OnDefaultVoiceChanged;
            Default = new SpeechConfig(speechCategory);
        }

        /// <summary>The speech config's schema: the hidden voice pick + the voice settings (rate, pitch,
        /// volume — each shown only when the resolved voice supports it).</summary>
        private static void BuildConfigSchema(CategorySetting into)
        {
            into.Add(new StringSetting("voice", "Voice", "", "speech.voice") { Hidden = true });
            var prm = new CategorySetting("params", "Voice settings", localizationKey: "speech.params");
            BuildParams(prm);
            into.Add(prm);
        }

        // Loadstar's own scale: 0..100 maps to the library's 0..1, 50 = the voice's default rate/pitch.
        private static void BuildParams(CategorySetting into)
        {
            into.Add(new IntSetting("rate", "Rate", 60, 0, 100, 5, "speech.params.rate"));
            into.Add(new IntSetting("pitch", "Pitch", 50, 0, 100, 5, "speech.params.pitch"));
            into.Add(new IntSetting("volume", "Volume", 100, 0, 100, 5, "speech.params.volume"));
        }

        /// <summary>Arm speech after settings load (the persisted pick applies from the first word).</summary>
        public static void Initialize()
        {
            _initialized = true;
            if (Context != null && Default != null)
            {
                var st = Context.Resolve(Default.Profile, SpeechFeature.Speak, out var voice, out var fellBack, out _);
                Main.Log?.Log("[speech] default voice pick '" + Default.VoiceId + "' -> " + voice.ToString("x")
                    + " (" + (Context.GetVoice(voice)?.Name ?? "?") + ")" + (fellBack ? " [fell back]" : "") + " " + st);
            }
        }

        public static bool Ready => _initialized && Default != null && Context != null;

        /// <summary>True while the dev rig's mute is on (Debug builds only): every output path returns
        /// before calling the library, so a test rig never talks over the owner's screen reader. The
        /// dev server's /speech tap still records each line.</summary>
#if DEBUG
        public static bool Muted => Main.SpeechMuted;
#else
        public static bool Muted => false;
#endif

        /// <summary>Close the library context (module hot-reload teardown): joins its worker, releases
        /// every voice. The next generation re-opens from the persisted settings.</summary>
        public static void Shutdown()
        {
            _initialized = false;
            try { Context?.Dispose(); } catch (Exception e) { Main.Log?.Error("[speech] dispose: " + e.Message); }
            Context = null;
            _tree = null;
        }

        // ---- the speak API ----

        public static void Speak(string text, bool interrupt = false) { Tap(text); if (Ready) Default.Speak(text, interrupt); }
        public static void Output(string text, bool interrupt = false) { Tap(text); if (Ready) Default.Output(text, interrupt); }

#if DEBUG
        /// <summary>Dev-only tap: every string spoken through the default path is mirrored here so the dev
        /// server's /speech log can read back what was said. Null in a normal run; set by the dev server.</summary>
        public static Action<string> Observer;
        internal static void Tap(string text) { if (!string.IsNullOrEmpty(text)) Observer?.Invoke(text); }
#else
        internal static void Tap(string text) { } // no-op; the dev speech tap exists only in Debug builds
#endif
        public static void Silence() { if (Ready) Default.Silence(); }

        private static void OnDefaultVoiceChanged(string voiceId)
        {
            if (!_initialized || !Ready) return; // pre-init writes are just the settings file loading
            var name = Default.ResolvedVoiceName;
            if (string.IsNullOrEmpty(name)) name = Default.VoiceLabel;
            var line = Message.Localized("ui", "speech.voice_changed", new { voice = name }).Resolve();
            Tap(line);
            Default.Output(line);
        }

    }
}
