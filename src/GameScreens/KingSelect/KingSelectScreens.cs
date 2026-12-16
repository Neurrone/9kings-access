using KingSelectionUI;
using NineKingsAccess.Screens;

namespace NineKingsAccess.GameScreens.KingSelect
{
    /// <summary>The screens of the KingSelection scene: the king carousel, a king's page and the perks.</summary>
    public static class KingSelectScreens
    {
        private static readonly GameUi.SceneLookup<KingSelection> _controller = new GameUi.SceneLookup<KingSelection>();

        /// <summary>The king selection controller while its scene is loaded and its object is on, else
        /// null. The scene loads behind the main menu before the player asks for it.</summary>
        internal static KingSelection Controller()
        {
            var ks = _controller.Get();
            return ks != null && ks.isActiveAndEnabled ? ks : null;
        }

        public static void Register()
        {
            ScreenManager.Register(new KingCarouselScreen());
            ScreenManager.Register(new KingPreviewScreen());
            ScreenManager.Register(new PerksScreen());
            ScreenManager.Register(new JokerPreviewScreen());
            ScreenManager.Register(new JokerConditionsScreen());
        }
    }
}
