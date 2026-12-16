using NineKingsAccess.Screens;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>The screens of a run (the Gameplay scene): the kingdom and everything opened over it.</summary>
    public static class GameplayScreens
    {
        public static void Register()
        {
            ScreenManager.Register(new KingdomScreen());
            // Between years.
            ScreenManager.Register(new ShopScreen());
            ScreenManager.Register(new MerchantScreen());
            ScreenManager.Register(new DecreeScreen());
            ScreenManager.Register(new ProphetScreen());
            ScreenManager.Register(new DiplomatScreen());
            ScreenManager.Register(new EnemyShowcaseScreen());
            ScreenManager.Register(new Year99Screen());
            // Windows the player opens.
            PauseMenuScreens.Register();
            ScreenManager.Register(new InGameCompendiumScreen());
            ScreenManager.Register(new PerkShowcaseScreen());
            // The end of a run.
            RunEndScreens.Register();
            // Multiplayer.
            ScreenManager.Register(new MultiplayerMissionScreen());
            ScreenManager.Register(new MultiplayerLeaderboardScreen());
            ScreenManager.Register(new MultiplayerLoadingScreen());
            ScreenManager.Register(new MultiplayerEnemyDeathScreen());
            ScreenManager.Register(new GauntletWonScreen());
            ScreenManager.Register(new SeasonCardsScreen());
        }
    }
}
