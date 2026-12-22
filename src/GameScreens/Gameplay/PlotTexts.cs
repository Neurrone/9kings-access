using System.Collections.Generic;
using Core;
using Core.Effects;
using Core.Kingdoms;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The texts the game floats up over the plots ("+20% Damage", "+3 Units"): boosts, a card's
    /// effects as the year begins and ends, a cataclysm's word. KingdomArea shows each through the
    /// game's pool of floating texts (Core.HitEffect, one Core.Effects.HitIndicator each) at a fixed
    /// height over the plot, which is how a text is matched to its plot; damage numbers and other
    /// floating texts start elsewhere and are left out. Each new text goes to the placement report
    /// while one runs, else, and once the last card of a year has begun its battle, to the year's
    /// summary (<see cref="YearEffects"/>).
    /// </summary>
    internal static class PlotTexts
    {
        // KingdomArea puts its floating texts this far above the plot's position.
        private const float TextHeight = 1.591f;

        private static readonly Dictionary<int, float> _seen = new Dictionary<int, float>();
        private static readonly GameUi.SceneLookup<HitEffect> _pool = new GameUi.SceneLookup<HitEffect>();
        // The pool holds hundreds of texts (the battle's damage numbers too), so its texts are fetched
        // once, again only when it grows, and each frame only their start times are read.
        private static readonly List<HitIndicator> _texts = new List<HitIndicator>();
        private static HitEffect _cachedPool;
        private static int _cachedCount = -1;
        private static float _since = -1f;

        public static void Reset()
        {
            _seen.Clear();
            _texts.Clear();
            _cachedPool = null;
            _cachedCount = -1;
            _since = -1f;
        }

        public static void Tick()
        {
            var pool = _pool.Get();
            if (pool == null) return;
            int count = pool.transform.childCount;
            if (pool != _cachedPool || count != _cachedCount)
            {
                _cachedPool = pool;
                _cachedCount = count;
                _texts.Clear();
                foreach (var child in pool.transform.Children())
                {
                    var t = child.gameObject.Get<HitIndicator>();
                    if (t != null) _texts.Add(t);
                }
            }
            // Texts already up when the screen came don't count. A text's start is the game time of the
            // frame it was shown in, so the texts of the last frame start at or after the last scan.
            float now = Time.time;
            float from = _since < 0f ? now : _since;
            _since = now;
            PlacementReport.WatchBattle();
            for (int i = 0; i < _texts.Count; i++)
            {
                var text = _texts[i];
                if (ReferenceEquals(text, null)) continue;
                float start = text.m_StartTime;
                if (start < from) continue;
                int id = text.GetInstanceID();
                float seen;
                if (_seen.TryGetValue(id, out seen) && seen == start) continue;
                _seen[id] = start;
                if (!text.enabled || text.m_Text == null) continue;
                var plot = PlotAt(text.m_StartPosition);
                if (plot == null) continue;
                var words = TextUtil.StripRichText(text.m_Text.text);
                if (string.IsNullOrWhiteSpace(words)) continue;
                if (PlacementReport.Takes(plot, start)) PlacementReport.OnText(plot, words.Trim());
                else YearEffects.Add(plot, words.Trim());
            }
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

        /// <summary>A plot as its card names it, or empty.</summary>
        public static string Name(KingdomArea area)
            => area.Placed != null ? area.Placed.ItemName : Loc.T("game.plot_empty");
    }
}
