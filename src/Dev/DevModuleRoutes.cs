#if DEBUG
using System;
using System.Text;
using System.Threading;
using NineKingsAccess.Input;
using NineKingsAccess.UI;

namespace NineKingsAccess.Dev
{
    /// <summary>
    /// The MODULE's routes on the host's dev server — everything that calls module types (/gui,
    /// /input, /assets) plus the /speech tap wiring. Registered from the module's Load, removed
    /// in its Dispose, so a hot-reload swaps the handlers along with the code they call.
    /// </summary>
    internal static class DevModuleRoutes
    {
        public static void Register()
        {
            var s = DevServer.Instance;
            NineKingsAccess.Speech.SpeechManager.Observer = s.TapSpeech;
            s.RegisterRoute("/gui", (method, body, query) => s.OnMain(() => GuiInspector.Dump()));
            s.RegisterRoute("/input", (method, body, query) =>
            {
                string verb = (body ?? "").Trim();
                return s.OnMain(() => Inject(verb));
            });
            // Asset-only refresh (the locale tables) without a module reload. Main thread: the tables
            // are read by the frame loop.
            s.RegisterRoute("/assets", (method, body, query) => s.OnMain(RefreshAssets));
        }

        private static string RefreshAssets()
        {
            NineKingsAccess.Localization.LocalizationManager.Initialize();
            return "assets refreshed: locale\n";
        }

        public static void Unregister()
        {
            var s = DevServer.Instance;
            NineKingsAccess.Speech.SpeechManager.Observer = null;
            s.UnregisterRoute("/gui");
            s.UnregisterRoute("/input");
            s.UnregisterRoute("/assets");
        }

        // Fire one of our InputActions by key, exactly as InputManager.Tick routes a real press: a UI action
        // goes to the navigator; anything else fires its handler. Lets the dev driver drive nav (ui.down,
        // ui.activate, ui.next…) and global hotkeys. Unknown key → list what's available. Main-thread only.
        private static string Inject(string key)
        {
            foreach (var a in InputManager.Actions)
            {
                if (a.Key != key) continue;
                bool consumed = a.Category == InputCategory.UI && Navigation.DispatchJustPressed(a);
                if (!consumed) a.InvokePerformed();
                return "fired " + key + (consumed ? " (navigator)" : " (handler)") + "\n";
            }
            var sb = new StringBuilder("[unknown action] " + key + "\navailable:\n");
            foreach (var a in InputManager.Actions) sb.Append("  ").Append(a.Key).Append('\n');
            return sb.ToString();
        }
    }
}
#endif
