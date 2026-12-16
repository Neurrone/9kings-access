using System.Collections.Generic;
using Core;
using Core.Entities;
using Core.Kingdoms;
using HarmonyLib;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// What a base attack the player fired did: "Base attack killed 2 Mercenaries, hit 1 Ogre", or
    /// "Base attack hit nothing". The shot is not instant (the King of Nothing's stone flies for most of
    /// a second), so the hits are gathered as they land and spoken once they have stopped for 0.2
    /// seconds.
    ///
    /// A hit is damage to an enemy that the game marks as the base's (castleDamage), or that the base
    /// deals during its own update (the bases that strike at once). Bases that summon rather than
    /// strike (Stronghold's towers, Pagoda's skeletons) are not reported; what they add shows in the
    /// battle's counts.
    /// </summary>
    internal static class BaseAttackReport
    {
        private const float Quiet = 0.2f;   // unscaled: the speech batch
        private const float Wait = 2.5f;    // game time: a shot that hits nothing by then missed

        private static bool _open;
        private static float _openedAt;
        private static float _quietAt = -1f;
        private static readonly List<Troop> _hit = new List<Troop>();

        /// <summary>Set while the player's base runs its update, where the instant attacks land.</summary>
        internal static bool InBaseUpdate;

        /// <summary>Start gathering for a shot that just went.</summary>
        public static void Open()
        {
            var castle = CastleBase.Instance;
            if (castle.Is<Stronghold>() || castle.Is<Pagoda>()) return;
            _open = true;
            _hit.Clear();
            _openedAt = Time.time;
            _quietAt = -1f;
        }

        internal static void Record(Troop troop)
        {
            if (!_open || troop == null || !troop.IsEnemy) return;
            if ((troop._data.flags & TroopJobFlags.IsAlive) == 0) return;
            if (!_hit.Contains(troop)) _hit.Add(troop);
            _quietAt = Time.unscaledTime + Quiet;
        }

        public static void Tick()
        {
            if (!_open) return;
            bool done = _quietAt >= 0f ? Time.unscaledTime >= _quietAt : Time.time >= _openedAt + Wait;
            if (!done) return;
            _open = false;
            Tts.Speak(Report());
            _hit.Clear();
        }

        private static string Report()
        {
            if (_hit.Count == 0) return Loc.T("battle.attack_hit_nothing");
            var killed = new List<Troop>();
            var hurt = new List<Troop>();
            foreach (var t in _hit) (Battle.IsAlive(t) ? hurt : killed).Add(t);
            var parts = new List<string>();
            if (killed.Count > 0) parts.Add(Loc.T("battle.attack_killed", new { units = Battle.Describe(killed) }));
            if (hurt.Count > 0) parts.Add(Loc.T("battle.attack_hurt", new { units = Battle.Describe(hurt) }));
            return Loc.T("battle.attack_report", new { parts = string.Join(", ", parts) });
        }

        public static void Reset()
        {
            _open = false;
            _hit.Clear();
            InBaseUpdate = false;
        }
    }

    [HarmonyPatch(typeof(Troop), nameof(Troop.Damage))]
    internal static class TroopDamagePatch
    {
        private static void Prefix(Troop __instance, bool castleDamage)
        {
            if (castleDamage || BaseAttackReport.InBaseUpdate) BaseAttackReport.Record(__instance);
        }
    }

    [HarmonyPatch(typeof(PlayerBase), "Update")]
    internal static class PlayerBaseUpdatePatch
    {
        private static void Prefix(PlayerBase __instance) => BaseAttackReport.InBaseUpdate = __instance == Wave.PlayerBase;
        private static void Postfix() => BaseAttackReport.InBaseUpdate = false;
    }
}
