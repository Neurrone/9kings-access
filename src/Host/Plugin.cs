using System;
using System.IO;
using BepInEx;
using NineKingsAccess.Modularity;
using UnityEngine;

namespace NineKingsAccess
{
    /// <summary>
    /// What the module sees of the host. These statics outlive every module reload.
    /// </summary>
    public static class Main
    {
        public const string Guid = "com.accessibility.ninekings";
        public const string Name = "NineKingsAccess";
        public const string Version = "0.1.0";

        public static ModLogger Log;

        /// <summary>Master switch. The module's Tick observes it and drops focus mode when it goes false.</summary>
        public static bool Enabled = true;

        /// <summary>The plugin folder, <c>BepInEx/plugins/NineKingsAccess</c>. Assets, natives and the
        /// module live under it.</summary>
        public static string ModDir { get; private set; }

#if DEBUG
        /// <summary>Dev only. While true the speech layer sends nothing to a screen reader or voice; the
        /// dev server's /speech tap still records every line. Set from the first frame by the marker file
        /// <c>dev-mute</c> in the plugin folder, and by POST /mute. A test rig never talks over the
        /// owner's screen reader.</summary>
        public static bool SpeechMuted;

        /// <summary>Dev only. While true the host holds Unity's master volume at zero.</summary>
        public static bool AudioMuted;
#endif

        internal static void Init(string modDir, ModLogger log)
        {
            ModDir = modDir;
            Log = log;
        }
    }

    /// <summary>
    /// The permanent host: the BepInEx entry. It owns only what can never hot-reload: this entry, the
    /// per-frame <see cref="Ticker"/>, the dev server socket and the <see cref="ModuleLoader"/>. Every
    /// feature lives in the byte-loaded module (<c>module/NineKingsAccess.Module.dll</c> under the plugin
    /// folder), which swaps with POST /reload. Changing host code needs a game restart: keep it minimal.
    /// </summary>
    [BepInPlugin(Main.Guid, Main.Name, Main.Version)]
#if IL2CPP
    // BepInEx 6 on IL2CPP: the plugin is a plain object, not a component, and starts in Load.
    public sealed class Plugin : BepInEx.Unity.IL2CPP.BasePlugin
    {
        public override void Load()
        {
            var log = new ModLogger(Log);
            string modDir = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
#else
    public sealed class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            var log = new ModLogger(Logger);
            string modDir = Path.GetDirectoryName(Info.Location);
#endif
            Main.Init(modDir, log);

            try
            {
#if DEBUG && IL2CPP
                // Roslyn, behind the dev server's /eval, sits in the plugin's dev folder. Hooked before
                // the dev server's first use loads the evaluator.
                AppDomain.CurrentDomain.AssemblyResolve += ResolveDevLibrary;
#endif
#if DEBUG
                // Read before anything can speak or play: a test rig must be silent from the first frame.
                if (File.Exists(Path.Combine(modDir, Dev.DevServer.MuteMarker)))
                {
                    Main.SpeechMuted = true;
                    Main.AudioMuted = true;
                    AudioListener.volume = 0f;
                    log.Log("dev-mute marker found: speech and game audio muted");
                }
#endif

                // BepInEx's own manager object can be destroyed by a game; drive the frame loop from an
                // object of our own that survives scene loads.
#if IL2CPP
                // A managed component exists to IL2CPP only once its class is injected.
                Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<Ticker>();
#endif
                var ticker = new GameObject("NineKingsAccess.Ticker");
                ticker.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(ticker);
                ticker.AddComponent<Ticker>();
#if IL2CPP
                FrameHook.Install(Ticker.RunFrame, typeof(Ticker));
#endif

#if DEBUG
                Dev.DevServer.Instance.Start();
#endif

                ModuleLoader.LoadInitial(Path.Combine(modDir, "module", "NineKingsAccess.Module.dll"));
                log.Log(Main.Name + " " + Main.Version + " host initialized.");
            }
            catch (Exception e)
            {
                log.Error("Host initialization failed: " + e);
            }
        }

#if DEBUG && IL2CPP
        private static System.Reflection.Assembly ResolveDevLibrary(object sender, ResolveEventArgs args)
        {
            string file = Path.Combine(Main.ModDir, "dev", new System.Reflection.AssemblyName(args.Name).Name + ".dll");
            return File.Exists(file) ? System.Reflection.Assembly.LoadFrom(file) : null;
        }
#endif

        /// <summary>The per-frame driver. The negative execution order runs it before the game's scripts
        /// each frame, so a key the mod consumes is consumed before the game looks. IL2CPP ignores the
        /// attribute on an injected class, so there <see cref="FrameHook"/> runs the frame from Unity's
        /// player loop instead, and this component's Update runs it only when the hook did not.</summary>
#if IL2CPP
        private sealed class Ticker : MonoBehaviour
        {
            public Ticker(IntPtr pointer) : base(pointer) { }
#else
        [DefaultExecutionOrder(-10000)]
        private sealed class Ticker : MonoBehaviour
        {
#endif
#if DEBUG
            private static float _volumeBeforeMute = -1f;
#endif

#if IL2CPP
            private static int _ranFrame = -1;

            private void Update()
            {
                if (_ranFrame == Time.frameCount) return; // the player loop hook ran it
                RunFrame();
                FrameHook.Reinstall(RunFrame, typeof(Ticker));
            }

            /// <summary>One frame of the mod, at most once per Unity frame.</summary>
            internal static void RunFrame()
            {
                if (_ranFrame == Time.frameCount) return;
                _ranFrame = Time.frameCount;
#else
            private void Update()
            {
#endif
#if DEBUG
                if (Main.AudioMuted)
                {
                    if (_volumeBeforeMute < 0f) _volumeBeforeMute = AudioListener.volume > 0f ? AudioListener.volume : 1f;
                    AudioListener.volume = 0f;
                }
                else if (_volumeBeforeMute >= 0f)
                {
                    AudioListener.volume = _volumeBeforeMute;
                    _volumeBeforeMute = -1f;
                }
                // Apart from the module's tick, so the driver stays usable when no module is loaded.
                try { Dev.DevServer.Instance.Pump(); } catch (Exception e) { Main.Log?.Error("[pump] " + e); }
#endif
                ModuleLoader.Tick();
            }
        }
    }
}
