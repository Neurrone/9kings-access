using System;
using System.Collections.Generic;
using System.Globalization;
using Loadstar.Speech;

namespace NineKingsAccess.Speech
{
    /// <summary>
    /// The voice pick vocabulary: ONE setting, a string id over Loadstar's voice tree — <c>auto</c>
    /// (the root auto: your running screen reader, else the default synthesizer voice),
    /// <c>auto:&lt;category&gt;</c> (that category's best), <c>v:&lt;hex&gt;</c> (one voice — a screen
    /// reader or an installed synthesizer voice), or empty (automatic). Categories and voices come from the
    /// library; the mod localizes the built-in category keys and passes voice names through.
    /// </summary>
    internal static class SpeechVoices
    {
        public const string Auto = "auto";
        private const string CategoryPrefix = "auto:";
        private const string LeafPrefix = "v:";

        public static string CategoryAuto(string categoryKey) => CategoryPrefix + categoryKey;
        public static string Leaf(ulong voiceId) => LeafPrefix + voiceId.ToString("x");
        public static bool IsUnset(string id) => string.IsNullOrEmpty(id);

        /// <summary>The Loadstar voice id a pick resolves to right now (0 = root auto). An unknown or
        /// absent voice keeps its id — the library's own fallback walk decides what speaks.</summary>
        public static ulong Resolve(string id)
        {
            if (IsUnset(id) || id == Auto) return 0;
            if (id.StartsWith(CategoryPrefix, StringComparison.Ordinal))
            {
                var cat = Category(id.Substring(CategoryPrefix.Length));
                return cat?.Auto ?? 0;
            }
            if (id.StartsWith(LeafPrefix, StringComparison.Ordinal)
                && ulong.TryParse(id.Substring(LeafPrefix.Length), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v))
                return v;
            return 0;
        }

        /// <summary>What a pick reads as in the UI (localized built-ins; voice names pass through).</summary>
        public static string Label(string id)
        {
            if (IsUnset(id) || id == Auto) return Loc.S("speech.voice.auto", "Automatic");
            if (id.StartsWith(CategoryPrefix, StringComparison.Ordinal))
            {
                var key = id.Substring(CategoryPrefix.Length);
                var cat = Category(key);
                return CategoryLabel(key, cat?.Name ?? key) + ": " + Loc.S("speech.voice.category_default", "Default");
            }
            var voice = SpeechManager.Context?.GetVoice(Resolve(id));
            if (voice == null) return Loc.S("speech.voice.unknown", "Unknown voice");
            return VoiceLabel(voice);
        }

        /// <summary>A leaf's display label: its name, plus "(not running)" for an absent screen reader.</summary>
        public static string VoiceLabel(SpeechVoice voice)
            => voice.Available ? voice.Name : voice.Name + " (" + Loc.S("speech.voice.not_running", "not running") + ")";

        public static string CategoryLabel(string key, string libraryName)
            => Loc.S("speech.category." + key, libraryName);

        // ---- tree lookups ----

        public static SpeechCategory Category(string key)
        {
            foreach (var c in SpeechManager.Tree())
                if (c.Key == key) return c;
            return null;
        }
    }
}
