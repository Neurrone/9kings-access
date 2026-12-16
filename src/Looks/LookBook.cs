using System;
using System.Collections.Generic;
using System.IO;
using NineKingsAccess.Localization;
using Newtonsoft.Json.Linq;

namespace NineKingsAccess.Looks
{
    /// <summary>
    /// The descriptions of how the game's pictures look, from <c>assets/looks/&lt;language&gt;</c>: one
    /// file per kind of picture, each <c>{ "Name": ["Sentence.", "Sentence."] }</c>. A key is the kind
    /// and the name, "kings/Nature card". A language without a description of its own has the English
    /// one. A key whose picture is another key's (an enemy copy of a card) is listed in
    /// <c>assets/looks/aliases.json</c>. Read from disk when one is first asked for, and again after a change of language. Written
    /// from the pictures art-descriptions/extract.py pulls out, by the rules in art-descriptions/GUIDE.md.
    /// </summary>
    public static class LookBook
    {
        private const string English = "en";

        private static string _language;
        private static Dictionary<string, string> _looks;
        private static Dictionary<string, string> _aliases;

        /// <summary>The description under a key, or null when there is none. Keys joined by '|' (a
        /// picture put together from parts) give their descriptions one after another.</summary>
        public static string Get(string key)
        {
            if (key == null) return null;
            if (key.IndexOf('|') >= 0)
            {
                var parts = new List<string>();
                foreach (var part in key.Split('|'))
                    if (Get(part) is string text) parts.Add(text);
                return parts.Count > 0 ? string.Join(" ", parts) : null;
            }
            Load();
            if (_looks.TryGetValue(key, out var look)) return look;
            return _aliases.TryGetValue(key, out var other) && _looks.TryGetValue(other, out look) ? look : null;
        }

        /// <summary>Drop what was read, so the next ask reads the files again (after an edit).</summary>
        public static void Reload() => _looks = null;

        private static void Load()
        {
            if (_looks != null && _language == LocalizationManager.Language) return;
            _language = LocalizationManager.Language;
            _looks = new Dictionary<string, string>();
            _aliases = new Dictionary<string, string>();
            string root = Path.Combine(Main.ModDir, "assets", "looks");
            try
            {
                string path = Path.Combine(root, "aliases.json");
                if (File.Exists(path)) _aliases = JObject.Parse(File.ReadAllText(path)).ToObject<Dictionary<string, string>>();
            }
            catch (Exception e)
            {
                Main.Log?.Error("[looks] aliases: " + e.Message);
            }
            Read(Path.Combine(root, English));
            if (_language != English) Read(Path.Combine(root, _language));
        }

        private static void Read(string folder)
        {
            if (!Directory.Exists(folder)) return;
            foreach (string file in Directory.GetFiles(folder, "*.json"))
            {
                try
                {
                    string kind = Path.GetFileNameWithoutExtension(file);
                    foreach (var entry in JObject.Parse(File.ReadAllText(file)).Properties())
                        _looks[kind + "/" + entry.Name] = string.Join(" ", entry.Value.ToObject<List<string>>());
                }
                catch (Exception e)
                {
                    Main.Log?.Error("[looks] " + file + ": " + e.Message);
                }
            }
        }
    }
}
