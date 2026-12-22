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
    ///
    /// The year's last card begins the battle as it lands, and the kingdom's own effects then float up
    /// while the report still runs. Only the texts the card itself had waiting stay with the report; the
    /// rest go to the year's summary (<see cref="YearEffects"/>).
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
        private static bool _changesSaid;
        // The game time the battle was first seen to have begun, or -1, and how many of the card's own
        // texts each plot still had waiting then.
        private static float _battleAt = -1f;
        private static readonly Dictionary<KingdomArea, int> _waiting = new Dictionary<KingdomArea, int>();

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
            _changesSaid = false;
            _battleAt = -1f;
            _waiting.Clear();
        }

        /// <summary>The plot's reading is held at what it was before the drop while its report runs.</summary>
        public static bool Active => _area != null;

        /// <summary>A level gained now is the placement's: it runs, and the battle had not begun by the
        /// last frame.</summary>
        public static bool CoversLevels => Active && (_battleAt < 0f || Time.time <= _battleAt);

        /// <summary>See whether the card has begun the battle. Called each frame before the texts are
        /// read.</summary>
        public static void WatchBattle()
        {
            if (!Active || _battleAt >= 0f || Wave.Data == null || !Wave.Data.WaitingToBegin) return;
            _battleAt = Time.time;
            var areas = KingdomAreaManager.areas;
            if (areas == null) return;
            foreach (var area in areas)
            {
                if (area == null || area._areaPopupRequests == null) continue;
#if IL2CPP
                // The field: IL2CPP may have no build of Count for this queue's type.
                int count = area._areaPopupRequests._size;
#else
                int count = area._areaPopupRequests.Count;
#endif
                if (count > 0) _waiting[area] = count;
            }
        }

        /// <summary>Whether a text that went up over <paramref name="plot"/> at <paramref name="start"/>
        /// (game time) is this report's. Asked once for each text.</summary>
        public static bool Takes(KingdomArea plot, float start)
        {
            if (!Active || start < _startGame) return false;
            if (_battleAt < 0f || start < _battleAt) return true;
            if (_waiting.TryGetValue(plot, out int left))
            {
                if (left > 1) _waiting[plot] = left - 1;
                else _waiting.Remove(plot);
                return true;
            }
            // The kingdom's own effects: the plot's reading stays held while they come.
            _lastReal = Time.unscaledTime;
            return false;
        }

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
            // Said before the battle's effects change the plot too: the game holds those back until every
            // unit is on its plot.
            if (_battleAt >= 0f && _waiting.Count == 0 && Wave.Data.AreasSpawningAllies <= 0) SayChanges();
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
            SayChanges();
            bool held = _area != null && !_wasEmpty;
            Reset();
            // The plot's reading was held; take its new value as said, so it isn't read out now.
            if (held) NineKingsAccess.UI.Navigation.RebaselineLive();
        }

        // The spells new to the plot and, when no text went up over it, the lines of its popup that changed.
        private static void SayChanges()
        {
            if (_changesSaid) return;
            _changesSaid = true;
            if (_area == null || _wasEmpty) return;
            var changes = new List<string>();
            foreach (var pair in Spells(_area))
            {
                int before;
                _spellsBefore.TryGetValue(pair.Key, out before);
                if (pair.Value > before) changes.Add(pair.Value != 1 ? pair.Key + ", " + pair.Value : pair.Key);
            }
            if (!_textOnArea)
            {
                var lines = PlotStats.DataLines(_area);
                if (lines != null)
                    foreach (var line in lines)
                        if (!_linesBefore.Contains(line)) changes.Add(line);
            }
            if (changes.Count > 0) Tts.Speak(string.Join(", ", changes));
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
