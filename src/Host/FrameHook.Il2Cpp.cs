#if IL2CPP
using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine.LowLevel;

namespace NineKingsAccess
{
    /// <summary>
    /// Windows: runs the mod's frame at the start of Unity's Update phase, before any game script's
    /// Update, as <c>[DefaultExecutionOrder(-10000)]</c> does on the Mac. IL2CPP ignores that attribute
    /// on an injected class. The hook is a system of the mod's own in Unity's player loop, put just
    /// before ScriptRunBehaviourUpdate. The Ticker component stays as the fallback: if the frame has
    /// not run by the Ticker's Update (the hook failed, or something reset the player loop), the Ticker
    /// runs it and puts the hook back.
    /// </summary>
    internal static class FrameHook
    {
        private const string UpdatePhase = "UnityEngine.PlayerLoop.Update";
        private const string ScriptUpdate = "UnityEngine.PlayerLoop.Update+ScriptRunBehaviourUpdate";

        // Held so neither the managed action nor its IL2CPP delegate is collected while Unity holds it.
        private static Action _action;
        private static PlayerLoopSystem.UpdateFunction _function;
        private static Il2CppSystem.Type _marker;
        private static float _retryAt;
        private static bool _broken; // the hook threw: stay on the Ticker rather than retrying

        /// <summary>Put the hook into the player loop, unless it is there already. False if it could not.</summary>
        public static bool Install(Action frame, Type markerClass)
        {
            if (_broken) return false;
            try
            {
                if (_function == null)
                {
                    _action = frame;
                    _function = _action; // the interop converts a System.Action into the loop's delegate
                    _marker = Il2CppType.From(markerClass);
                }
                var root = PlayerLoop.GetCurrentPlayerLoop();
                var phases = root.subSystemList;
                if (phases == null) return false;
                for (int i = 0; i < phases.Length; i++)
                {
                    var phase = phases[i];
                    if (phase.type == null || phase.type.FullName != UpdatePhase) continue;
                    var systems = phase.subSystemList;
                    if (systems == null) return false;
                    int at = -1;
                    for (int j = 0; j < systems.Length; j++)
                    {
                        var t = systems[j].type;
                        if (t == null) continue;
                        if (t.FullName == _marker.FullName) return true; // already in
                        if (t.FullName == ScriptUpdate) at = j;
                    }
                    if (at < 0) return false;
                    var ours = new PlayerLoopSystem { type = _marker, updateDelegate = _function };
                    var grown = new Il2CppReferenceArray<PlayerLoopSystem>(systems.Length + 1);
                    for (int j = 0, k = 0; j < grown.Length; j++)
                        grown[j] = j == at ? ours : systems[k++];
                    phase.subSystemList = grown;
                    phases[i] = phase;
                    root.subSystemList = phases;
                    PlayerLoop.SetPlayerLoop(root);
                    Main.Log?.Log("[frame] hooked into the player loop before the game's scripts");
                    return true;
                }
                return false;
            }
            catch (Exception e)
            {
                _broken = true;
                Main.Log?.Error("[frame] player loop hook failed; ticking among the game's Updates: " + e.Message);
                return false;
            }
        }

        /// <summary>The Ticker ran the frame itself, so the hook is missing: try again, at most once a second.</summary>
        public static void Reinstall(Action frame, Type markerClass)
        {
            float now = UnityEngine.Time.unscaledTime;
            if (now < _retryAt) return;
            _retryAt = now + 1f;
            Install(frame, markerClass);
        }
    }
}
#endif
