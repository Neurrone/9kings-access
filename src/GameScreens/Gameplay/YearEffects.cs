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
    /// said as one line, plot by plot in the order they came: "Soldier: +6 Units, +10% Damage, 2. Castle:
    /// Level 4." The same text on a plot more than once is said once: a flat number is added up, any other
    /// text gets its count after it, as a plot's spells do.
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
            var lines = new List<string>();
            foreach (var area in _order)
            {
                var plot = _plots[area];
                var parts = new List<string>();
                if (plot.Level != null) parts.Add(plot.Level);
                Merge(plot, parts);
                if (parts.Count > 0) lines.Add(Loc.T("plot.change", new { plot = plot.Name, change = string.Join(", ", parts) }));
            }
            _order.Clear();
            _plots.Clear();
            _lastAt = -1f;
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
    }
}
