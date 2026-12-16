using Loadstar;
using Loadstar.Speech;
using NineKingsAccess.Settings;

namespace NineKingsAccess.Speech
{
    /// <summary>
    /// A way to speak — a voice pick (<see cref="SpeechVoices"/>) plus the voice settings (rate, pitch,
    /// volume), held in a settings subtree and turned into a Loadstar <see cref="Profile"/> on every
    /// call (profiles are flat values; the library resolves them against its voice tree). The DEFAULT
    /// config is the root Speech settings and drives all speech. An empty voice pick means automatic.
    /// </summary>
    public sealed class SpeechConfig
    {
        /// <summary>The config's settings subtree: a hidden "voice" pick + the "params" subnode.</summary>
        public CategorySetting Tree { get; }

        public SpeechConfig(CategorySetting tree) { Tree = tree; }

        /// <summary>The pick as saved ("" = automatic).</summary>
        public string RawVoiceId => Tree?.Get<StringSetting>("voice")?.Get() ?? "";

        /// <summary>The effective pick: "auto" when unset.</summary>
        public string VoiceId => SpeechVoices.IsUnset(RawVoiceId) ? SpeechVoices.Auto : RawVoiceId;

        /// <summary>What the pick reads as in the UI.</summary>
        public string VoiceLabel => SpeechVoices.Label(RawVoiceId);

        private int Int(string key, int fallback)
            => Tree?.Get<CategorySetting>("params")?.Get<IntSetting>(key)?.Get() ?? fallback;

        /// <summary>The flat Loadstar profile this config speaks through right now. Rate/pitch/volume
        /// only matter on voices that take them (the library ignores them on a screen reader, whose user
        /// owns its voice); the settings' 0..100 map onto the library's 0..1.</summary>
        public Profile Profile
        {
            get
            {
                var p = Profile.Default;
                p.Voice = SpeechVoices.Resolve(VoiceId);
                p.Rate = Int("rate", 60) / 100f;
                p.Pitch = Int("pitch", 50) / 100f;
                p.Volume = Int("volume", 100) / 100f;
                p.Flags = ProfileFlags.TrimSilence;
                return p;
            }
        }

        /// <summary>The voice id the profile resolves to right now (after the library's fallback), 0 if none.</summary>
        public ulong ResolvedVoice
        {
            get
            {
                var ctx = SpeechManager.Context;
                if (ctx == null) return 0;
                ctx.Resolve(Profile, SpeechFeature.Speak, out var voice, out _, out _);
                return voice;
            }
        }

        /// <summary>The resolved voice's name, for announcements ("Voice changed to NVDA").</summary>
        public string ResolvedVoiceName => SpeechManager.Context?.GetVoice(ResolvedVoice)?.Name ?? "";

        /// <summary>Does the voice this config resolves to right now support <paramref name="feature"/>?</summary>
        public bool VoiceHas(SpeechFeature feature)
        {
            var v = SpeechManager.Context?.GetVoice(ResolvedVoice);
            return v != null && v.Has(feature);
        }

        /// <summary>Whether a voice setting applies to the resolved voice, so the settings UI shows only
        /// what takes effect (Automatic resolving to a synthesizer on a screen-reader-less machine
        /// reveals the knobs; a screen reader shows none).</summary>
        public bool ParamApplies(string key)
        {
            switch (key)
            {
                case "rate": return VoiceHas(SpeechFeature.SetRate);
                case "pitch": return VoiceHas(SpeechFeature.SetPitch);
                case "volume": return VoiceHas(SpeechFeature.SetVolume);
                default: return true;
            }
        }

        public bool Speak(string text, bool interrupt = false)
        {
            if (SpeechManager.Muted) return true;
            var ctx = SpeechManager.Context;
            return ctx != null && ctx.Speak(SpeechManager.UiQueue, Profile, text, interrupt ? SpeakFlags.Interrupt : SpeakFlags.None, out _) == Status.Ok;
        }

        public bool Output(string text, bool interrupt = false)
        {
            if (SpeechManager.Muted) return true;
            var ctx = SpeechManager.Context;
            return ctx != null && ctx.Output(SpeechManager.UiQueue, Profile, text, interrupt ? SpeakFlags.Interrupt : SpeakFlags.None, out _) == Status.Ok;
        }

        /// <summary>Cut the UI queue: what is speaking and what is pending.</summary>
        public bool Silence()
        {
            var ctx = SpeechManager.Context;
            if (ctx == null) return false;
            ctx.Stop(SpeechManager.UiQueue);
            ctx.Flush(SpeechManager.UiQueue);
            return true;
        }
    }
}
