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
    ///   gets its count after it ("RECRUIT! (3x)");
    /// - a plot whose health, damage, hits per second and move speed all rose by the same percent gets
    ///   the game's own word for that ("+2% Stats Boost"), as its popups say it for a boost to all four;
    /// - changes by the same number, as many times, share both: "+2% Hits/Second, Damage (3x)". They
    ///   come after the changes without a number, so it is clear what the count is for;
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

        // One change to a plot, and how many times it came.
        private struct Change
        {
            public string Text;
            public int Count;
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
                if (PlacementReport.CoversLevels) continue; // the placement report says a placement's level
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
                var merged = Merge(plot);
                AllStats(merged);
                var parts = ShareNumbers(merged);
                if (plot.Level != null) parts.Insert(0, plot.Level);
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

        // Each text once, with its count: flat numbers with the same words are added up instead.
        private static List<Change> Merge(Plot plot)
        {
            var changes = new List<Change>();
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
                        flat[words] = (changes.Count, value * count);
                        changes.Add(default); // filled below, keeping the order the texts came in
                    }
                    continue;
                }
                changes.Add(new Change { Text = text, Count = count });
            }
            foreach (var pair in flat)
                changes[pair.Value.at] = new Change { Text = (pair.Value.sum >= 0 ? "+" : "") + pair.Value.sum + " " + pair.Key, Count = 1 };
            return changes;
        }

        // The four stat boosts by one percent, as many times each, said as the game's "Stats Boost" in
        // the first one's place, or counted with the ones the game itself worded that way.
        private static void AllStats(List<Change> changes)
        {
            string amount = null;
            int count = 0;
            var at = new List<int>();
            foreach (var term in StatTerms)
            {
                var pattern = Template(term);
                if (pattern == null) return;
                int found = -1;
                for (int i = 0; i < changes.Count && found < 0; i++)
                {
                    var m = pattern.Match(changes[i].Text);
                    if (!m.Success) continue;
                    if (amount == null)
                    {
                        amount = m.Groups[1].Value;
                        count = changes[i].Count;
                    }
                    if (m.Groups[1].Value == amount && changes[i].Count == count) found = i;
                }
                if (found < 0) return;
                at.Add(found);
            }
            var all = Fill(AllStatsTerm, amount);
            if (all == null) return;
            at.Sort();
            int same = changes.FindIndex(c => c.Text == all);
            if (same >= 0) changes[same] = new Change { Text = all, Count = changes[same].Count + count };
            else changes[at[0]] = new Change { Text = all, Count = count };
            for (int i = at.Count - 1; i >= (same >= 0 ? 0 : 1); i--) changes.RemoveAt(at[i]);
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

        // The changes as they are said. Those that start with the same number and came as many times share
        // both, said at the first of them, after the changes that start with no number.
        private static List<string> ShareNumbers(List<Change> changes)
        {
            var plain = new List<string>();
            var shared = new List<Change>();
            var byNumber = new Dictionary<(string, int), int>();
            foreach (var change in changes)
            {
                var m = Leading.Match(change.Text);
                if (!m.Success)
                {
                    plain.Add(Counted(change));
                    continue;
                }
                var key = (m.Groups[1].Value, change.Count);
                if (byNumber.TryGetValue(key, out int at))
                    shared[at] = new Change { Text = shared[at].Text + ", " + m.Groups[2].Value, Count = change.Count };
                else
                {
                    byNumber[key] = shared.Count;
                    shared.Add(change);
                }
            }
            foreach (var change in shared) plain.Add(Counted(change));
            return plain;
        }

        private static string Counted(Change change)
            => change.Count > 1 ? Loc.T("plot.times", new { change = change.Text, count = change.Count }) : change.Text;
    }
}
