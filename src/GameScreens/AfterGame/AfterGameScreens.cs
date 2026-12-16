using NineKingsAccess.Screens;

namespace NineKingsAccess.GameScreens.AfterGame
{
    /// <summary>The scene after a run's stats: unlocks, the level bar and what to play next.</summary>
    public static class AfterGameScreens
    {
        public static void Register()
        {
            ScreenManager.Register(new AfterGameScreen());
        }
    }
}
