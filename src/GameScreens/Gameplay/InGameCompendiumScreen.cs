using Compendium;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>The compendium opened during a run (GameplayUI_Compendium: from the pause menu, or an
    /// enemy king's face there, which opens it on that king), through <see cref="CompendiumGraph"/>.
    /// Escape presses its Back button, which returns to the pause menu as in the game.</summary>
    public sealed class InGameCompendiumScreen : PanelScreen<GameplayUI_Compendium>
    {
        public override string Key => "game.compendium";
        public override bool IsPlayerWindow => true;
        public override string ScreenName => LocalizationManager.GetTermTranslation("MainMenu_Compendium");

        protected override GameplayUI_Compendium Find() => GameUi.Sub<GameplayUI, GameplayUI_Compendium>(GameplayUI.Instance);
        protected override Button BackButton(GameplayUI_Compendium panel) => panel._backBtn;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null || panel._faces == null) return;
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
