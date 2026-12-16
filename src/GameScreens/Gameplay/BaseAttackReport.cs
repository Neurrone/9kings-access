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

        /// <summary>A shot is out and its hits are being gathered.</summary>
        internal static bool Gathering => _open;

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

#if IL2CPP
    /// <summary>
    /// IL2CPP: Troop.Damage is hooked with a native detour rather than a Harmony patch. Its last
    /// parameter is a HitEffectColor? (8 bytes, which the native code passes by value), and
    /// Il2CppInterop's trampoline for a Harmony patch reads it as a pointer, throws on every hit and
    /// returns without running the game's method: no troop ever took damage and battles never ended.
    /// The detour declares the native signature itself and passes every argument through untouched.
    /// </summary>
    internal static class TroopDamageDetour
    {
        [System.Runtime.InteropServices.UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
        private delegate double DamageFn(System.IntPtr self, double damage, byte critical, float projectRange,
            long combustionStacks, System.IntPtr author, byte castleDamage, long midasStacks,
            long hitEffectCustomColor, System.IntPtr method);

        private const string MethodField =
            "NativeMethodInfoPtr_Damage_Public_Virtual_Double_Double_Boolean_Single_Int64_Entity_Boolean_Int64_Nullable_1_HitEffectColor_0";

        // Kept alive here: the native side holds only pointers to them.
        private static DamageFn _hook;
        private static DamageFn _original;
        private static Il2CppInterop.Runtime.Injection.IDetour _detour;
        private static bool _failed;

        public static unsafe void Install()
        {
            if (_detour != null) return;
            var field = typeof(Troop).GetField(MethodField,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var info = field != null ? (System.IntPtr)field.GetValue(null) : System.IntPtr.Zero;
            if (info == System.IntPtr.Zero)
            {
                Main.Log?.Error("TroopDamageDetour: Troop.Damage not found; base attacks will not be reported");
                return;
            }
            _hook = Hook;
            // An IL2CPP MethodInfo starts with the method's native code pointer. The provider is the
            // one Il2CppInterop's own hooks use (BepInEx's).
            var detour = Il2CppInterop.Runtime.Startup.Il2CppInteropRuntime.Instance.DetourProvider.Create(*(System.IntPtr*)info, _hook);
            detour.Apply();
            _original = detour.GenerateTrampoline<DamageFn>();
            _detour = detour;
        }

        public static void Uninstall()
        {
            var detour = _detour;
            _detour = null;
            detour?.Dispose();
        }

        private static double Hook(System.IntPtr self, double damage, byte critical, float projectRange,
            long combustionStacks, System.IntPtr author, byte castleDamage, long midasStacks,
            long hitEffectCustomColor, System.IntPtr method)
        {
            try
            {
                if (BaseAttackReport.Gathering && self != System.IntPtr.Zero && (castleDamage != 0 || BaseAttackReport.InBaseUpdate))
                    BaseAttackReport.Record(Il2CppInterop.Runtime.Runtime.Il2CppObjectPool.Get<Troop>(self));
            }
            catch (System.Exception e)
            {
                if (!_failed) Main.Log?.Error("TroopDamageDetour: " + e);
                _failed = true;
            }
            return _original(self, damage, critical, projectRange, combustionStacks, author, castleDamage,
                midasStacks, hitEffectCustomColor, method);
        }
    }
#else
    [HarmonyPatch(typeof(Troop), nameof(Troop.Damage))]
    internal static class TroopDamagePatch
    {
        private static void Prefix(Troop __instance, bool castleDamage)
        {
            if (castleDamage || BaseAttackReport.InBaseUpdate) BaseAttackReport.Record(__instance);
        }
    }
#endif

    [HarmonyPatch(typeof(PlayerBase), "Update")]
    internal static class PlayerBaseUpdatePatch
    {
        private static void Prefix(PlayerBase __instance) => BaseAttackReport.InBaseUpdate = __instance == Wave.PlayerBase;
        private static void Postfix() => BaseAttackReport.InBaseUpdate = false;
    }
}
