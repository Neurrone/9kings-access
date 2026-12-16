using System.Collections.Generic;
using Core;
using Core.Effects;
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
        // KingdomArea puts its floating texts this far above the plot's position.
        private const float TextHeight = 1.591f;

        private static KingdomArea _area;
        private static bool _wasEmpty, _textOnArea;
        private static string _frozenState;
        private static float _startGame, _startReal, _lastReal;
        private static List<string> _linesBefore;
        private static Dictionary<string, int> _spellsBefore;
        private static readonly Dictionary<int, float> _seen = new Dictionary<int, float>();
        private static readonly GameUi.SceneLookup<HitEffect> _texts = new GameUi.SceneLookup<HitEffect>();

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
            _seen.Clear();
        }

        /// <summary>The plot's reading is held at what it was before the drop while its report runs.</summary>
        public static bool Holds(KingdomArea area) => _area != null && area == _area && !_wasEmpty;

        public static string FrozenState => _frozenState;

        public static void Reset()
        {
            _area = null;
            _frozenState = null;
            _seen.Clear();
        }

        public static void Tick()
        {
            if (_area == null) return;
            SpeakNewTexts();
            float now = Time.unscaledTime;
            bool settled = now - _startReal >= Settle && now - _lastReal >= Quiet && !KingdomAreaManager.LevelingUpTerrains;
            if (settled || now - _startReal >= Longest) Finish();
        }

        private static void SpeakNewTexts()
        {
            var effect = _texts.Get();
            if (effect == null) return;
            foreach (var child in effect.transform.Children())
            {
                var text = child.gameObject.Get<HitIndicator>();
                if (text == null || !text.enabled || text.m_StartTime < _startGame || text.m_Text == null) continue;
                int id = child.GetInstanceID();
                float seen;
                if (_seen.TryGetValue(id, out seen) && seen == text.m_StartTime) continue;
                _seen[id] = text.m_StartTime;
                var plot = PlotAt(text.m_StartPosition);
                var words = TextUtil.StripRichText(text.m_Text.text);
                if (plot == null || string.IsNullOrWhiteSpace(words)) continue;
                _lastReal = Time.unscaledTime;
                if (plot == _area)
                {
                    _textOnArea = true;
                    Tts.Speak(words);
                }
                else Tts.Speak(Loc.T("plot.change", new { plot = Name(plot), change = words }));
            }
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

        private static KingdomArea PlotAt(Vector2 position)
        {
            var areas = KingdomAreaManager.areas;
            if (areas == null) return null;
            foreach (var area in areas)
            {
                if (area == null) continue;
                var p = area.transform.position;
                if (Mathf.Abs(p.x - position.x) < 0.05f && Mathf.Abs(p.y + TextHeight - position.y) < 0.05f) return area;
            }
            return null;
        }

        private static string Name(KingdomArea area)
            => area.Placed != null ? area.Placed.ItemName : Loc.T("game.plot_empty");
    }
}
