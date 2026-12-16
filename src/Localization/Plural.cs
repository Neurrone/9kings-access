namespace NineKingsAccess
{
    /// <summary>
    /// Counted words. The game has no plural forms of its unit names, so "3 Soldier" would be read
    /// as it stands; this gives "3 Soldiers". A plural comes from the current language's
    /// <c>plurals.json</c> (keyed by the game's own singular, for the irregular ones: "Thief" to
    /// "Thieves"), else, in English, from the usual spelling rules, else the singular stands.
    ///
    /// The mod's own counted strings use <see cref="T"/>, which picks <c>key.one</c> or
    /// <c>key.other</c> by the count.
    /// </summary>
    internal static class Plural
    {
        private static string Language => Localization.LocalizationManager.Language ?? "en";

        private static bool IsOne(long count)
        {
            var lang = Language;
            // French and Portuguese count 0 as singular; most others use only 1.
            if (lang.StartsWith("fr") || lang == "pt-BR") return count == 0 || count == 1;
            return count == 1;
        }

        /// <summary>A mod string with a count: <c>key.one</c> or <c>key.other</c>. The args carry the
        /// count itself where the string shows it.</summary>
        public static string T(string key, long count, object args)
            => Loc.T(key + (IsOne(count) ? ".one" : ".other"), args);

        /// <summary>"1 Soldier", "3 Soldiers": a count of a game noun.</summary>
        public static string Count(long count, string singular)
        {
            singular = singular?.Trim() ?? "";
            return Loc.T("count.noun", new { count, name = IsOne(count) ? singular : Of(singular) });
        }

        /// <summary>The plural of a game noun.</summary>
        public static string Of(string singular)
        {
            singular = singular?.Trim() ?? "";
            if (singular.Length == 0) return singular;
            var listed = Localization.LocalizationManager.CurrentOnly("plurals", singular);
            if (listed != null) return listed;
            return Language.StartsWith("en") ? English(singular) : singular;
        }

        // The regular English spellings; the irregular ones are in en/plurals.json.
        private static string English(string word)
        {
            // A name of several words takes the plural on its last ("Meat Troll" to "Meat Trolls").
            int space = word.LastIndexOf(' ');
            if (space >= 0)
            {
                var last = word.Substring(space + 1);
                var listed = Localization.LocalizationManager.CurrentOnly("plurals", last);
                return word.Substring(0, space + 1) + (listed ?? English(last));
            }
            var lower = word.ToLowerInvariant();
            if (lower.EndsWith("s") || lower.EndsWith("x") || lower.EndsWith("z") || lower.EndsWith("ch") || lower.EndsWith("sh"))
                return word + "es";
            if (lower.Length > 1 && lower.EndsWith("y") && "aeiou".IndexOf(lower[lower.Length - 2]) < 0)
                return word.Substring(0, word.Length - 1) + "ies";
            return word + "s";
        }
    }
}
