using System.Collections.Generic;
using Cataclysms;
using Core;
using Core.Kingdoms;
using GameplayInterface;
using I2.Loc;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The plots a blessing will strike. The game picks them when the blessing is chosen
    /// (Cataclysm.UpdateAreas, again on each reroll) and shows them only as warning icons: for a
    /// moment after the prophet's Accept, and while the blessing's icon on the timeline is hovered.
    /// Here they are said with the blessing on the prophet's page and in the timeline, and each target
    /// plot names the blessings still to strike it. Two blessings can be waiting: the prophet's (in
    /// the year of the timeline's Disaster) and the Grace decree's (in its own year). A blessing that
    /// strikes no plot (the Pit, the hand, the gold) has none.
    /// </summary>
    internal static class BlessingPlots
    {
        /// <summary>"Target plots: 2, 3, Archer; 2, 4, Empty", or null when the blessing strikes no plot.</summary>
        public static string Describe(Cataclysm blessing)
        {
            if (blessing == null) return null;
            var areas = blessing.GetAreas();
            if (areas == null) return null;
            // In reading order, top row first, as the grid lists them.
            var sorted = new List<KingdomArea>();
            for (int i = 0; i < areas.Length; i++)
                if (areas[i] != null) sorted.Add(areas[i]);
            sorted.Sort((a, c) =>
            {
                var ga = a.GetGridPosition();
                var gc = c.GetGridPosition();
                return ga.y != gc.y ? gc.y.CompareTo(ga.y) : ga.x.CompareTo(gc.x);
            });
            var plots = new List<string>();
            foreach (var area in sorted)
            {
                var g = area.GetGridPosition();
                plots.Add(Loc.T("blessing.plot", new
                {
                    x = g.x + KingdomScreen.GridOffset,
                    y = g.y + KingdomScreen.GridOffset,
                    name = area.Placed != null ? area.Placed.ItemName
                        : area.Unlocked ? Loc.T("game.plot_empty") : Construction.LockedLabel(),
                }));
            }
            if (plots.Count == 0) return null;
            return Plural.T("blessing.targets", plots.Count, new { plots = string.Join("; ", plots) });
        }

        /// <summary>The blessings still to strike this plot, "Zenith in year 12"; null when none will.</summary>
        public static string OnPlot(KingdomArea area)
        {
            var names = new List<string>();
            foreach (var pending in Pending())
                if (Targets(pending.Blessing, area))
                    names.Add(Loc.T("plot.blessing", new
                    {
                        blessing = LocalizationManager.GetTermTranslation(pending.Blessing.Name),
                        year = pending.Year,
                    }));
            return names.Count > 0 ? string.Join(", ", names) : null;
        }

        /// <summary>What each blessing still to strike this plot will do, in the words the game's
        /// calendar popup gives a target plot ("Zenith: If you have any troop or tower on this plot by
        /// year 12, its damage will be doubled.").</summary>
        public static List<string> Details(KingdomArea area)
        {
            var lines = new List<string>();
            foreach (var pending in Pending())
                if (Targets(pending.Blessing, area)) lines.Add(PlotText(pending.Blessing, pending.Year));
            return lines;
        }

        /// <summary>The prophet's blessing, while it is still to come and the timeline shows this
        /// run's own (not a multiplayer opponent's).</summary>
        public static Cataclysm PendingProphecy()
        {
            foreach (var pending in Pending())
                if (!pending.Grace) return pending.Blessing;
            return null;
        }

        /// <summary>The Grace decree's blessing, while it is still to come.</summary>
        public static Cataclysm PendingGrace()
        {
            foreach (var pending in Pending())
                if (pending.Grace) return pending.Blessing;
            return null;
        }

        /// <summary>The Grace blessing's own words, as the second popup on its year gives them:
        /// "Zenith: Doubles the damage… in year 12.".</summary>
        public static string GraceText()
        {
            var data = Wave.Data;
            var grace = PendingGrace();
            if (grace == null) return null;
            return TextUtil.StripRichText(LocalizationManager.GetTermTranslation(grace.Name) + ": "
                + LocalizationManager.GetTermTranslation(grace.Description).Replace("{VAR1}", data.GraceBlessingYear.ToString()));
        }

        private struct PendingBlessing
        {
            public Cataclysm Blessing;
            public int Year;
            public bool Grace;
        }

        // Each blessing strikes as its year begins (WaveEffectProcessor.ProcessCataclismEffects, when
        // the current year is the one before the shown year number), so it waits while the year shown
        // is still ahead. While the timeline previews a multiplayer opponent's kingdom the game marks
        // no plots, and neither does this.
        private static List<PendingBlessing> Pending()
        {
            var list = new List<PendingBlessing>();
            var data = Wave.Data;
            if (data == null) return list;
            var view = GameplayUI.Instance != null ? GameplayUI.PlacingView : null;
            if (view != null && view.multiplayerPreviewOverrideActive) return list;
            if (data.Cataclysm != null)
            {
                int year = GameplayUI_PlacingView.ResolveLocalCataclysmYear();
                if (data.Wave + 1 < year) list.Add(new PendingBlessing { Blessing = data.Cataclysm, Year = year });
            }
            if (data.GraceBlessing != null && data.Wave + 1 < data.GraceBlessingYear)
                list.Add(new PendingBlessing { Blessing = data.GraceBlessing, Year = data.GraceBlessingYear, Grace = true });
            return list;
        }

        private static bool Targets(Cataclysm blessing, KingdomArea area)
        {
            var areas = blessing.GetAreas();
            if (areas == null || area == null) return false;
            int id = area.GetInstanceID();
            for (int i = 0; i < areas.Length; i++)
                if (areas[i] != null && areas[i].GetInstanceID() == id) return true;
            return false;
        }

        // The calendar popup's words for a target plot: the blessing's second description, with its year.
        private static string PlotText(Cataclysm blessing, int year)
        {
            var description = LocalizationManager.GetTermTranslation(blessing.Description + "2");
            if (string.IsNullOrWhiteSpace(description)) description = LocalizationManager.GetTermTranslation(blessing.Description);
            return TextUtil.StripRichText(LocalizationManager.GetTermTranslation(blessing.Name) + ": "
                + (description ?? "").Replace("{VAR1}", year.ToString()));
        }
    }
}
