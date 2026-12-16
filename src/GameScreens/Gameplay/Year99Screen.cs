using GameplayInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The warning on reaching year 99 (GameplayUI_Year99Warning), over the run's stats: the game's
    /// message, read as the screen's name and as the first line, then its two buttons, keep playing
    /// ("Silence! I shall reign forever!", which the game selects) and end the run. Escape does nothing,
    /// as in the game.
    /// </summary>
    public sealed class Year99Screen : PanelScreen<GameplayUI_Year99Warning>
    {
        private const string P = "year99";

        public override string Key => "game.year99";
        public override int Layer => NineKingsAccess.Screens.Layers.Modal;
        public override string ScreenName => GameUi.Text(Panel()?._description);

        protected override GameplayUI_Year99Warning Find()
            => GameplayUI.Instance != null ? GameplayUI.Year99Warning : null;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            b.BeginStop("year99");
            b.AddItem(ControlId.Structural(P + ":text"), GraphNodes.Text(() => GameUi.Text(Panel()?._description)));
            if (GameUi.Shown(panel._continueBtn) != null)
                b.AddItem(GameUi.Id(panel._continueBtn, P), GameUi.ButtonNode(panel._continueBtn));
            if (GameUi.Shown(panel._endRunBtn) != null)
                b.AddItem(GameUi.Id(panel._endRunBtn, P), GameUi.ButtonNode(panel._endRunBtn));
            if (GameUi.Shown(panel._continueBtn) != null) b.SetStart(GameUi.Id(panel._continueBtn, P));
        }
    }
}
