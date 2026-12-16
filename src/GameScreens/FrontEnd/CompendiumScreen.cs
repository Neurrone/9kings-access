using Core;
using I2.Loc;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.FrontEnd
{
    /// <summary>Extras, Compendium (MainMenuUI_Compendium), through <see cref="CompendiumGraph"/>.
    /// Escape presses its Back button.</summary>
    public sealed class CompendiumScreen : PanelScreen<MainMenuUI_Compendium>
    {
        public override string Key => "game.main_menu.compendium";
        public override string ScreenName => LocalizationManager.GetTermTranslation("MainMenu_Compendium");

        protected override MainMenuUI_Compendium Find() => GameUi.MainMenuSub<MainMenuUI_Compendium>();
        protected override Button BackButton(MainMenuUI_Compendium panel) => panel._backBtn;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            CompendiumGraph.Build(b, new CompendiumGraph.View
            {
                Faces = panel._faces.ToManaged(),
                SelectedKing = () => panel._selectedKing,
                KingTitle = panel._kingTitle,
                Cards = panel.m_MiniCards.ToManaged(),
                Preview = panel.PreviewMiniCard,
                Popup = panel._largeCard.m_CardPopup,
                Back = panel._backBtn,
            });
        }
    }
}
