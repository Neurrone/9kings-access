using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The enemy champions' health bars on the battle bar (GameplayUI_BattleBar's boss sliders): the
    /// champion's name ("Champion of Nature"), shown once over the bars, and one bar per champion alive.
    /// Each is an item of the battle stop, read as the name and "Health: 73%" in the plot popup's words.
    /// A champion joining the battle is announced by name.
    /// </summary>
    internal static class BossBars
    {
        private const string P = "boss";
        private static int _count;

        private static bool Shown(GameplayUI_BattleBar bar)
            => bar != null && bar.enableBossSliders && bar._bossSlidersHolder != null
                && bar._bossSlidersHolder.activeInHierarchy && bar._bossSliders != null;

        private static string Name(GameplayUI_BattleBar bar) => TextUtil.StripRichText(bar.bossSliderName);

        /// <summary>The bars, as items of the battle stop (call while it is open).</summary>
        public static void Build(GraphBuilder b, GameplayUI_BattleBar bar)
        {
            if (!Shown(bar)) return;
            for (int i = 0; i < bar._bossSliders.Count; i++)
            {
                var slider = bar._bossSliders[i];
                if (slider == null) continue;
                b.AddItem(GameUi.Id(slider, P), GraphNodes.Text(() => Name(bar)).With(new NodeAnnouncement(
                    () => LocalizationManager.GetTermTranslation("TerrainPopup_Health")
                        .Replace("{VAR1}", UnityEngine.Mathf.RoundToInt(slider.normalizedValue * 100f) + "%"),
                    kind: AnnouncementKinds.Value)));
            }
        }

        /// <summary>A champion joining the battle, by name.</summary>
        public static void Tick(GameplayUI_BattleBar bar)
        {
            int count = Shown(bar) ? bar._bossSliders.Count : 0;
            if (count > _count) Tts.Speak(Name(bar));
            _count = count;
        }
    }
}
