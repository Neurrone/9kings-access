using System;
using System.IO;
using System.Runtime.InteropServices;

namespace NineKingsAccess
{
    /// <summary>
    /// Windows only: loads <c>loadstar.dll</c> from the mod's <c>Native/</c> folder by absolute path before
    /// the first P/Invoke. This byte-loaded module has no folder of its own for the runtime to probe, so
    /// <c>DllImport("loadstar")</c> would not find it; once a DLL of that name is loaded, Windows answers
    /// the bare name with it. Loadstar then finds <c>prism.dll</c> beside itself. LoadLibrary is
    /// reference-counted, so a hot reload calling this again is harmless. The Mac's counterpart is
    /// <see cref="MacNative"/>.
    /// </summary>
    internal static class WindowsNative
    {
        private const uint LoadWithAlteredSearchPath = 0x8;

        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryExW(string path, IntPtr file, uint flags);

        public static bool IsWindows =>
            UnityEngine.Application.platform == UnityEngine.RuntimePlatform.WindowsPlayer
            || UnityEngine.Application.platform == UnityEngine.RuntimePlatform.WindowsEditor;

        public static void Preload()
        {
            if (!IsWindows) return;
            var path = Path.Combine(Path.Combine(Main.ModDir, "Native"), "loadstar.dll");
            try
            {
                if (!File.Exists(path)) { Main.Log?.Error("[native] " + path + " is missing; no speech or Loadstar audio."); return; }
                if (LoadLibraryExW(path, IntPtr.Zero, LoadWithAlteredSearchPath) == IntPtr.Zero)
                    Main.Log?.Error("[native] LoadLibrary " + path + " failed: error " + Marshal.GetLastWin32Error());
                else
                    Main.Log?.Log("[native] loaded " + path);
            }
            catch (Exception e) { Main.Log?.Error("[native] preload failed: " + e); }
        }
    }
}
