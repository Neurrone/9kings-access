using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using GameLoc = I2.Loc.LocalizationManager;

namespace NineKingsAccess.Localization
{
    /// <summary>
    /// Loads the mod's own speech strings from JSON locale files and resolves them for <see cref="Message"/>
    /// (sets <see cref="Message.LocalizationResolver"/>). One file per table under
    /// <c>assets/locale/&lt;lang&gt;/&lt;table&gt;.json</c> — a flat <c>{ "KEY": "template with {vars}" }</c>
    /// (the SayTheSpire2 layout). The language follows the GAME's current language (I2 Localization's
    /// language code, e.g. "en", "de", "pt-BR"); English (en) is always loaded as a fallback, so a
    /// missing or untranslated key reads in English, not as a raw key.
    ///
    /// The game's locale is a live getter off its language setting, so we <b>poll it every frame</b>
    /// (<see cref="Tick"/>) and reload when it changes — a mid-session language swap MUST be picked up
    /// (deferring this detection caused a hard-to-trace bug in SayTheSpire2). Game CONTENT (card, king
    /// and UI names) is already localized by the game; this covers only the mod's own glue, role and
    /// structural text.
    /// </summary>
    public static class LocalizationManager
    {
        private const string Fallback = "en"; // I2 Localization's English language code

        // table -> (key -> string). _tables = current language; _fallbackTables = English (always loaded).
        private static readonly Dictionary<string, Dictionary<string, string>> _tables =
            new Dictionary<string, Dictionary<string, string>>();
        private static readonly Dictionary<string, Dictionary<string, string>> _fallbackTables =
            new Dictionary<string, Dictionary<string, string>>();

        private static string _language = Fallback;

        public static string Language => _language;

        // Assets live in the plugin folder (Main.ModDir). Falls back to the DLL's folder for a loose copy.
        private static string Root =>
            Path.Combine(Main.ModDir ?? Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "assets", "locale");

        public static void Initialize()
        {
            LoadLanguage(Fallback, _fallbackTables); // always available as the fallback
            _language = CurrentGameLanguage();
            if (_language != Fallback) LoadLanguage(_language, _tables);
            Message.LocalizationResolver = Get; // wire Message → us
            Main.Log?.Log("[loc] initialized, language " + _language);
        }

        /// <summary>Poll the game's live locale; reload when it changes (a mid-session language swap must
        /// apply immediately). Cheap: a static read and a string compare. Ticked from the module's Tick.</summary>
        public static void Tick()
        {
            var lang = CurrentGameLanguage();
            if (lang == _language) return;
            _language = lang;
            _tables.Clear();
            if (lang != Fallback) LoadLanguage(lang, _tables);
            Main.Log?.Log("[loc] language changed to " + lang);
        }

        /// <summary>Current language ?? English fallback. Null only if the key is missing from BOTH (a
        /// dev error — logged; <see cref="Message"/> then falls back to the raw key).</summary>
        public static string Get(string table, string key)
        {
            if (_language != Fallback
                && _tables.TryGetValue(table, out var t) && t.TryGetValue(key, out var v))
                return v;
            if (_fallbackTables.TryGetValue(table, out var ft) && ft.TryGetValue(key, out var fv))
                return fv;
            Main.Log?.Warning("[loc] missing string: " + table + "." + key);
            return null;
        }

        /// <summary>The current language's entry only (no English fallback, no warning): for tables keyed
        /// by game text in that language, such as plurals of unit names, where a miss is normal.</summary>
        public static string CurrentOnly(string table, string key)
        {
            var tables = _language != Fallback ? _tables : _fallbackTables;
            return tables.TryGetValue(table, out var t) && t.TryGetValue(key, out var v) ? v : null;
        }

        /// <summary>Like <see cref="Get"/> but quiet (no missing-string warning) and returns the supplied
        /// fallback instead of null — for callers that intentionally carry a default (e.g. setting labels).</summary>
        public static string GetOrDefault(string table, string key, string fallback)
        {
            if (_language != Fallback
                && _tables.TryGetValue(table, out var t) && t.TryGetValue(key, out var v))
                return v;
            if (_fallbackTables.TryGetValue(table, out var ft) && ft.TryGetValue(key, out var fv))
                return fv;
            // A key missing from the English table is a typo or a forgotten entry: say so, once.
            if (_reportedMissing.Add(table + "/" + key))
                Main.Log?.Warning("[loc] missing " + table + " key '" + key + "'; speaking the built-in English.");
            return fallback;
        }

        private static readonly HashSet<string> _reportedMissing = new HashSet<string>();

        private static string CurrentGameLanguage()
        {
            // The game's localization may not be ready at mod load — fall back to English; the per-frame
            // poll corrects it once the game initializes (and on any later language swap).
            try
            {
                var code = GameLoc.CurrentLanguageCode;
                return string.IsNullOrEmpty(code) ? Fallback : code;
            }
            catch (Exception) { return Fallback; }
        }

        private static void LoadLanguage(string lang, Dictionary<string, Dictionary<string, string>> target)
        {
            target.Clear();
            var dir = Path.Combine(Root, lang);
            if (!Directory.Exists(dir)) { Main.Log?.Log("[loc] no locale dir: " + dir); return; }
            foreach (var file in Directory.GetFiles(dir, "*.json"))
            {
                try
                {
                    var table = Path.GetFileNameWithoutExtension(file);
                    var entries = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(file));
                    if (entries != null) target[table] = entries;
                }
                catch (Exception e) { Main.Log?.Error("[loc] failed to load " + file + ": " + e.Message); }
            }
        }
    }
}
