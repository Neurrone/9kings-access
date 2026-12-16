using MainMenuUI;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.FrontEnd
{
    /// <summary>
    /// The main menu's update notice (MainMenuUI_UpdateAvailable): named by its title, then its
    /// subtitle, Yes (opens the game's page) and No. Focus starts on No, the safe answer, and Escape
    /// presses it.
    /// </summary>
    public sealed class UpdateAvailableScreen : PanelScreen<MainMenuUI_UpdateAvailable>
    {
        private const string P = "update";

        public override string Key => "game.main_menu.update";
        public override int Layer => Layers.Modal;

        protected override MainMenuUI_UpdateAvailable Find() => GameUi.MainMenuSub<MainMenuUI_UpdateAvailable>();

        protected override Button BackButton(MainMenuUI_UpdateAvailable panel) => panel.Q<Button>("ReallyWantToExit_NoBtn");

        public override string ScreenName
        {
            get
            {
                var panel = Panel();
                return panel != null ? GameUi.Text(panel.Q<TMPro.TMP_Text>("Title")) : null;
            }
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            var yes = panel.Q<Button>("ReallyWantToExit_YesBtn");
            var no = panel.Q<Button>("ReallyWantToExit_NoBtn");
            b.BeginStop("confirm");
            b.AddItem(ControlId.Structural(P + ":subtitle"), GraphNodes.Text(() => GameUi.Text(panel.Q<TMPro.TMP_Text>("Subtitle"))));
            if (yes != null) b.AddItem(GameUi.Id(yes, P), GameUi.ButtonNode(yes));
            if (no != null)
            {
                b.AddItem(GameUi.Id(no, P), GameUi.ButtonNode(no));
                b.SetStart(GameUi.Id(no, P));
            }
        }
    }
}
