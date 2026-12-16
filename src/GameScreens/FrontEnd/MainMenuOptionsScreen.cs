using MainMenuUI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;
using UserInterface;

namespace NineKingsAccess.GameScreens.FrontEnd
{
    /// <summary>The main menu's Options (MainMenuUI_Options), through <see cref="OptionsGraph"/>.
    /// Escape presses Accept, as the game's Back does.</summary>
    public sealed class MainMenuOptionsScreen : PanelScreen<MainMenuUI_Options>
    {
        public override string Key => "game.main_menu.options";
        public override string ScreenName => GameUi.Text(Panel()?.OptionsUI.OptionsTitle);

        protected override MainMenuUI_Options Find() => GameUi.MainMenuSub<MainMenuUI_Options>();
        protected override Button BackButton(MainMenuUI_Options panel) => panel.OptionsUI.ApplyButton;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel != null && panel.OptionsUI != null) OptionsGraph.Build(b, panel.OptionsUI);
        }
    }
}
