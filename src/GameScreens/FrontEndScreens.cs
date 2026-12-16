using MainMenuUI;
using NineKingsAccess.GameScreens.FrontEnd;
using NineKingsAccess.Screens;

namespace NineKingsAccess.GameScreens
{
    /// <summary>The screens before a run: the intro video, the main menu and its panels.</summary>
    public static class FrontEndScreens
    {
        public static void Register()
        {
            ScreenManager.Register(new IntroVideoScreen());
            ScreenManager.Register(new MainMenuScreen());
            ScreenManager.Register(new MainMenuOptionsScreen());
            ScreenManager.Register(new AchievementsScreen());
            ScreenManager.Register(new CompendiumScreen());
            ScreenManager.Register(new TextPanelScreen<MainMenuUI_Credits>("game.main_menu.credits",
                GameUi.MainMenuSub<MainMenuUI_Credits>, p => p.backBtn));
            ScreenManager.Register(new TextPanelScreen<MainMenuUI_BugReport>("game.main_menu.bug_report",
                GameUi.MainMenuSub<MainMenuUI_BugReport>, p => p.m_BackBtn, p => p.Q("Txt_01").Get<TMPro.TMP_Text>()));
            ScreenManager.Register(new ConfirmScreen<MainMenuUI_ResetProgress_AreYouSure>("game.main_menu.reset_progress",
                GameUi.MainMenuSub<MainMenuUI_ResetProgress_AreYouSure>, p => p._title, p => p._noBtn));
            ScreenManager.Register(new ConfirmScreen<MainMenuUI_DoYouReallyWantToExit>("game.main_menu.quit",
                GameUi.MainMenuSub<MainMenuUI_DoYouReallyWantToExit>,
                p => p.Q("Title").Get<TMPro.TMP_Text>(), p => p.Q("ReallyWantToExit_NoBtn").Get<UnityEngine.UI.Button>()));
            ScreenManager.Register(new UpdateAvailableScreen());
        }
    }
}
