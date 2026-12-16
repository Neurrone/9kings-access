using System;
using System.IO;
using System.Runtime.InteropServices;

namespace NineKingsAccess
{
    /// <summary>
    /// macOS only: loads the mod's native libraries by absolute path before the first P/Invoke.
    /// On Windows loadstar.dll sits in the plugin folder on the DLL search path; on the Mac the dylibs
    /// live in the mod's <c>Native/</c> folder, which nothing searches, and this byte-loaded module
    /// has no directory of its own. Mono asks dyld for <c>DllImport("loadstar")</c> by leaf name
    /// (<c>libloadstar.dylib</c>), and dyld answers a leaf name with an image already loaded under
    /// that install name, so the staged dylib's id is the bare <c>libloadstar.dylib</c>
    /// (<c>scripts/macos/build-loadstar.sh</c>). Loadstar then finds <c>libprism.dylib</c> beside
    /// itself. dlopen is reference-counted, so a hot reload calling this again is harmless.
    /// </summary>
    internal static class MacNative
    {
        private const string LibSystem = "/usr/lib/libSystem.B.dylib";
        private const int RtldNow = 0x2, RtldGlobal = 0x8;

        [DllImport(LibSystem)] private static extern IntPtr dlopen(string path, int mode);
        [DllImport(LibSystem)] private static extern IntPtr dlerror();

        public static bool IsMac =>
            UnityEngine.Application.platform == UnityEngine.RuntimePlatform.OSXPlayer
            || UnityEngine.Application.platform == UnityEngine.RuntimePlatform.OSXEditor;

        public static void Preload()
        {
            if (!IsMac) return;
            var path = Path.Combine(Path.Combine(Main.ModDir, "Native"), "libloadstar.dylib");
            try
            {
                if (!File.Exists(path)) { Main.Log?.Error("[native] " + path + " is missing; no speech or Loadstar audio."); return; }
                if (dlopen(path, RtldNow | RtldGlobal) == IntPtr.Zero)
                    Main.Log?.Error("[native] dlopen " + path + " failed: " + Marshal.PtrToStringAnsi(dlerror()));
                else
                    Main.Log?.Log("[native] loaded " + path);
            }
            catch (Exception e) { Main.Log?.Error("[native] preload failed: " + e); }
        }
    }
}
