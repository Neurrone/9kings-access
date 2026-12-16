using System.Collections.Generic;
using Core;
using Core.Kingdoms;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// What a card dropped on a plot changed. A card on a plot that already holds one (an upgrade, an
    /// enchantment, a boost) changes only part of it, so the plot's usual reading, which would follow
    /// as its level or units change, is held back and the change is said instead:
    /// - the game's own texts that float up over the plots as it applies the card ("+20% Damage"),
    ///   each over another plot said with that plot's name;
    /// - then, on the plot itself, each spell that is new to it or cast on it once more, as its popup
    ///   lists them;
    /// - and, when the game floated nothing over it, the lines of its popup that changed ("Level 2",
    ///   "Health: 150").
    /// A card dropped on an empty plot is new as a whole, so the plot's usual reading says it; only the
    /// floating texts are added. The report ends once the texts have stopped for a moment.
    /// </summary>
    internal static class PlacementReport
    {
        private const float Settle = 0.5f;  // seconds before the report may end
        private const float Quiet = 0.8f;   // seconds without a new text before it ends
        private const float Longest = 4f;

        private static KingdomArea _area;
        private static bool _wasEmpty, _textOnArea;
        private static string _frozenState;
        private static float _startGame, _startReal, _lastReal;
        private static List<string> _linesBefore;
        private static Dictionary<string, int> _spellsBefore;

        /// <summary>Start a report for a card the game is about to drop on <paramref name="area"/>.
        /// <paramref name="state"/> is the plot's reading now, kept while the report runs.</summary>
        public static void Begin(KingdomArea area, string state)
        {
            _area = area;
            _wasEmpty = area.Placed == null;
            _textOnArea = false;
            _frozenState = state;
            _startGame = Time.time;
            _startReal = _lastReal = Time.unscaledTime;
            _linesBefore = PlotStats.DataLines(area) ?? new List<string>();
            _spellsBefore = Spells(area);
        }

        /// <summary>The plot's reading is held at what it was before the drop while its report runs.</summary>
        public static bool Active => _area != null;

        /// <summary>When the report began, in game time: texts older than that aren't its.</summary>
        public static float Started => _startGame;

        public static bool Holds(KingdomArea area) => _area != null && area == _area && !_wasEmpty;

        public static string FrozenState => _frozenState;

        public static void Reset()
        {
            _area = null;
            _frozenState = null;
        }

        public static void Tick()
        {
            if (_area == null) return;
            float now = Time.unscaledTime;
            bool settled = now - _startReal >= Settle && now - _lastReal >= Quiet && !KingdomAreaManager.LevelingUpTerrains;
            if (settled || now - _startReal >= Longest) Finish();
        }

        /// <summary>A text the game floated over a plot while this report runs (<see cref="PlotTexts"/>).</summary>
        public static void OnText(KingdomArea plot, string words)
        {
            _lastReal = Time.unscaledTime;
            if (plot == _area)
            {
                _textOnArea = true;
                Tts.Speak(words);
            }
            else Tts.Speak(Loc.T("plot.change", new { plot = PlotTexts.Name(plot), change = words }));
        }

        private static void Finish()
        {
            var area = _area;
            bool held = !_wasEmpty;
            _area = null;
            _frozenState = null;
            if (area != null && held)
            {
                var changes = new List<string>();
                var spells = Spells(area);
                foreach (var pair in spells)
                {
                    int before;
                    _spellsBefore.TryGetValue(pair.Key, out before);
                    if (pair.Value > before) changes.Add(pair.Value != 1 ? pair.Key + ", " + pair.Value : pair.Key);
                }
                if (!_textOnArea)
                {
                    var lines = PlotStats.DataLines(area);
                    if (lines != null)
                        foreach (var line in lines)
                            if (!_linesBefore.Contains(line)) changes.Add(line);
                }
                if (changes.Count > 0) Tts.Speak(string.Join(", ", changes));
                // The plot's reading was held; take its new value as said, so it isn't read out now.
                NineKingsAccess.UI.Navigation.RebaselineLive();
            }
        }

        // The spells on a plot by name, with how many times each was cast, as its popup lists them.
        private static Dictionary<string, int> Spells(KingdomArea area)
        {
            var spells = new Dictionary<string, int>();
            var effects = area.CardEffects;
            if (effects == null) return spells;
            foreach (var pair in effects.GetValues())
            {
                var card = pair.Key;
                if (card == null || !card.ShowTerrainPopup) continue;
                spells[card.ItemName] = pair.Value;
            }
            return spells;
        }
    }
}
