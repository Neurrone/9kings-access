using System;
using System.Text;
using NineKingsAccess.Settings;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.UI.Announcements
{
    /// <summary>
    /// Builds the announcement settings. For every kind in <see cref="AnnouncementKinds.All"/>: a global
    /// category <c>announcements.{kind}</c> with an <c>enabled</c> toggle, hidden from the UI unless the
    /// kind is shown. For every control type: per-type overrides at
    /// <c>ui.{type}.announcements.{kind}.enabled</c>, a <see cref="NullableBoolSetting"/> that follows
    /// the global toggle until the user overrides it. <see cref="PartEnabled"/> resolves them.
    /// </summary>
    public static class AnnouncementRegistry
    {
        public static void RegisterDefaults()
        {
            // Globals first: per-type overrides reference them as fallbacks.
            foreach (var (kind, shown) in AnnouncementKinds.All)
            {
                var category = ModSettingsRegistry.EnsureCategory("announcements." + kind,
                    "Announcements/" + SnakeToTitle(kind), "/announcement." + kind);
                category.Hidden = !shown;
                if (category.GetByKey("enabled") == null)
                    category.Add(new BoolSetting("enabled", "Announce", true, "ann.enabled"));
            }

            foreach (var ct in ControlTypes.All)
            {
                try { RegisterControlTypeOverrides(ct); }
                catch (Exception e) { Main.Log?.Error("[ann] control-type register failed for " + ct.Key + ": " + e.Message); }
            }
        }

        private static void RegisterControlTypeOverrides(ControlType ct)
        {
            if (ct?.Key == null || ct.Order == null) return;
            var typeDisplay = SnakeToTitle(ct.Key);
            foreach (var kind in ct.Order)
            {
                var global = ModSettingsRegistry.EnsureCategory("announcements." + kind, "Announcements/" + SnakeToTitle(kind));
                var perType = ModSettingsRegistry.EnsureCategory(
                    "ui." + ct.Key + ".announcements." + kind,
                    "UI/" + typeDisplay + "/Announcements/" + SnakeToTitle(kind),
                    "/element." + ct.Key + "/announcements_group/announcement." + kind);
                foreach (var child in global.Children)
                {
                    if (perType.GetByKey(child.Key) != null) continue;
                    if (child is BoolSetting b) perType.Add(new NullableBoolSetting(b.Key, b.Label, b, b.LocalizationKey));
                }
            }
        }

        /// <summary>Is an announcement part enabled for a control type — the graph announcer's
        /// PartFilter resolver: per-type override → global per-kind toggle → true. Kindless (custom)
        /// parts always speak.</summary>
        public static bool PartEnabled(string typeKey, string kind)
        {
            if (kind == null) return true;
            if (typeKey != null)
            {
                var ov = ModSettings.GetSetting<NullableBoolSetting>(
                    "ui." + typeKey + ".announcements." + kind + ".enabled");
                if (ov != null && ov.IsOverridden) return ov.LocalValue.Value;
            }
            var global = ModSettings.GetSetting<BoolSetting>("announcements." + kind + ".enabled");
            return global == null || global.Get();
        }

        private static string SnakeToTitle(string snake)
        {
            var parts = snake.Split('_');
            var sb = new StringBuilder();
            foreach (var p in parts)
            {
                if (p.Length == 0) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(char.ToUpperInvariant(p[0]));
                if (p.Length > 1) sb.Append(p.Substring(1));
            }
            return sb.ToString();
        }
    }
}
