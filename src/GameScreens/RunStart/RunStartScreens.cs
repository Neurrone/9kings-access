using NineKingsAccess.Screens;

namespace NineKingsAccess.GameScreens.RunStart
{
    /// <summary>The scenes between picking a king and the run: the banish screen and the year showcase.</summary>
    public static class RunStartScreens
    {
        public static void Register()
        {
            ScreenManager.Register(new BanisherScreen());
            ScreenManager.Register(new YearShowcaseScreen());
        }
    }
}
