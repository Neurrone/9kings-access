using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Core.Kingdoms;
using I2.Loc;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// What the cards did to the kingdom on their own: the effects that run as a battle begins (a Farm
    /// adding units, a Temple's boost) and as a year ends, and anything else that changes a plot while no
    /// card is being placed. The game shows these as texts floating over the plots, one after another,
    /// and as "Level up" over a plot that levels. They are gathered and, once they stop for a moment,
    /// said as one line, plot by plot in the order they came, kept short:
    /// - the same text on a plot more than once is said once: a flat number is added up, any other text
    ///   gets its count after it, as a plot's spells do;
    /// - a plot whose health, damage, hits per second and move speed all rose by the same percent gets
    ///   the game's own word for that ("+2% Stats Boost"), as its popups say it for a boost to all four;
    /// - changes by the same number share it: "+2% Hits/Second, Move Speed, Damage";
    /// - plots with the very same changes are said together: "Archer, Soldier: +2% Damage".
    /// </summary>
    internal static class YearEffects
    {
        private const float Quiet = 1f; // unscaled seconds without a change before the line is said

        private sealed class Plot
        {
            public string Name;
            public readonly List<string> Order = new List<string>();
            public readonly Dictionary<string, int> Counts = new Dictionary<string, int>();
            public string Level;
        }

        private static readonly List<KingdomArea> _order = new List<KingdomArea>();
        private static readonly Dictionary<KingdomArea, Plot> _plots = new Dictionary<KingdomArea, Plot>();
        private static readonly Dictionary<KingdomArea, (UnityEngine.Object card, int level)> _levels = new Dictionary<KingdomArea, (UnityEngine.Object, int)>();
        private static float _lastAt = -1f;

        // "+3 Units", "-2 Health": a whole signed number then words, which add up.
        private static readonly Regex Flat = new Regex(@"^([+-]\d+)\s+(\D.*)$");
        // "+2% Damage": a signed number, maybe a percent, then words; changes by the same number share it.
        private static readonly Regex Leading = new Regex(@"^([+-]\d+(?:[.,]\d+)?\s?%?)\s+(\D.*)$");
        // The four boosts that together are the game's "Stats Boost" (KingdomArea.ShowBoostPopups).
        private static readonly string[] StatTerms = { "BoostEffect_HPPercent", "BoostEffect_DamagePercent", "BoostEffect_AtkSpeed", "BoostEffect_Movement" };
        private const string AllStatsTerm = "BoostEffect_Overinvest";

        public static void Reset()
        {
            _order.Clear();
            _plots.Clear();
            _levels.Clear();
            _lastAt = -1f;
        }

        public static void Add(KingdomArea area, string text)
        {
            var plot = Get(area);
            if (!plot.Counts.ContainsKey(text)) plot.Order.Add(text);
            plot.Counts[text] = plot.Counts.TryGetValue(text, out int n) ? n + 1 : 1;
            _lastAt = Time.unscaledTime;
        }

        public static void Tick()
        {
            WatchLevels();
            if (_lastAt >= 0f && Time.unscaledTime - _lastAt >= Quiet) Flush();
        }

        // A plot whose card levels up with no card being placed: the game says so with its "Level up"
        // picture, not a text.
        private static void WatchLevels()
        {
            var areas = KingdomAreaManager.areas;
            if (areas == null) return;
            foreach (var area in areas)
            {
                if (area == null) continue;
                var card = area.Placed;
                int level = card != null ? card.TooltipLevel : 0;
                bool known = _levels.TryGetValue(area, out var was);
                _levels[area] = (card, level);
                if (!known || card == null || was.card != (UnityEngine.Object)card || level <= was.level) continue;
                if (PlacementReport.Active) continue; // the placement report says a placement's level
                Get(area).Level = LocalizationManager.GetTermTranslation("KingSelection_KingLevel").Replace("{VAR1}", level.ToString());
                _lastAt = Time.unscaledTime;
            }
        }

        private static Plot Get(KingdomArea area)
        {
            if (!_plots.TryGetValue(area, out var plot))
            {
                plot = new Plot { Name = PlotTexts.Name(area) };
                _plots[area] = plot;
                _order.Add(area);
            }
            return plot;
        }

        private static void Flush()
        {
            // Each plot's changes, then plots with the same changes together, in the order they came.
            var names = new List<List<string>>();
            var changes = new List<string>();
            foreach (var area in _order)
            {
                var plot = _plots[area];
                var parts = new List<string>();
                if (plot.Level != null) parts.Add(plot.Level);
                Merge(plot, parts);
                AllStats(parts);
                parts = ShareNumbers(parts);
                if (parts.Count == 0) continue;
                var change = string.Join(", ", parts);
                int at = changes.IndexOf(change);
                if (at >= 0) names[at].Add(plot.Name);
                else
                {
                    changes.Add(change);
                    names.Add(new List<string> { plot.Name });
                }
            }
            _order.Clear();
            _plots.Clear();
            _lastAt = -1f;
            var lines = new List<string>();
            for (int i = 0; i < changes.Count; i++)
                lines.Add(Loc.T("plot.change", new { plot = string.Join(", ", names[i]), change = changes[i] }));
            if (lines.Count > 0) Tts.Speak(string.Join(". ", lines));
        }

        // Each text once: flat numbers with the same words added up, others with their count.
        private static void Merge(Plot plot, List<string> parts)
        {
            var flat = new Dictionary<string, (int at, long sum)>();
            foreach (var text in plot.Order)
            {
                int count = plot.Counts[text];
                var m = Flat.Match(text);
                if (m.Success && long.TryParse(m.Groups[1].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value))
                {
                    var words = m.Groups[2].Value;
                    if (flat.TryGetValue(words, out var entry)) flat[words] = (entry.at, entry.sum + value * count);
                    else
                    {
                        flat[words] = (parts.Count, value * count);
                        parts.Add(null); // filled below, keeping the order the texts came in
                    }
                    continue;
                }
                parts.Add(count > 1 ? text + ", " + count : text);
            }
            foreach (var pair in flat)
                parts[pair.Value.at] = (pair.Value.sum >= 0 ? "+" : "") + pair.Value.sum + " " + pair.Key;
        }

        // The four stat boosts by one percent, said as the game's "Stats Boost" in the first one's place.
        private static void AllStats(List<string> parts)
        {
            string amount = null;
            var at = new int[StatTerms.Length];
            for (int t = 0; t < StatTerms.Length; t++)
            {
                at[t] = -1;
                var pattern = Template(StatTerms[t]);
                if (pattern == null) return;
                for (int i = 0; i < parts.Count; i++)
                {
                    var m = pattern.Match(parts[i]);
                    if (!m.Success) continue;
                    if (amount == null) amount = m.Groups[1].Value;
                    if (m.Groups[1].Value == amount) { at[t] = i; break; }
                }
                if (at[t] < 0) return;
            }
            var all = Fill(AllStatsTerm, amount);
            if (all == null) return;
            int first = parts.Count;
            foreach (var i in at) first = Mathf.Min(first, i);
            parts[first] = all;
            var drop = new List<int>(at);
            drop.Remove(first);
            drop.Sort();
            for (int i = drop.Count - 1; i >= 0; i--) parts.RemoveAt(drop[i]);
        }

        // A boost term as its popup words it, with the amount ("+2%") to be found where {VAR1} is.
        private static Regex Template(string term)
        {
            var text = LocalizationManager.GetTermTranslation(term);
            if (string.IsNullOrEmpty(text) || !text.Contains("{VAR1}")) return null;
            text = text.Replace("%", string.Empty).Replace("+{VAR1}", "{VAR1}");
            var parts = text.Split(new[] { "{VAR1}" }, System.StringSplitOptions.None);
            return new Regex("^" + Regex.Escape(parts[0]) + "(\\S+)" + Regex.Escape(parts[1]) + "$");
        }

        private static string Fill(string term, string amount)
        {
            var text = LocalizationManager.GetTermTranslation(term);
            if (string.IsNullOrEmpty(text) || !text.Contains("{VAR1}")) return null;
            return text.Replace("%", string.Empty).Replace("+{VAR1}", "{VAR1}").Replace("{VAR1}", amount);
        }

        // Changes that start with the same number share it, said once at the first of them.
        private static List<string> ShareNumbers(List<string> parts)
        {
            var result = new List<string>();
            var byNumber = new Dictionary<string, int>();
            foreach (var part in parts)
            {
                var m = Leading.Match(part);
                if (!m.Success) { result.Add(part); continue; }
                var number = m.Groups[1].Value;
                if (byNumber.TryGetValue(number, out int at)) result[at] += ", " + m.Groups[2].Value;
                else
                {
                    byNumber[number] = result.Count;
                    result.Add(part);
                }
            }
            return result;
        }
    }
}
