using System.Collections.Generic;
using Core;
using Core.Entities;
using GameplayInterface;
using I2.Loc;
using MultiplayerSystems;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The gauntlet's verdict after a year of a multiplayer run's final gauntlet
    /// (GameplayUI_GauntletWonScreen): "X was defeated!" when you beat the king you fought, and the
    /// next king you face. The game types its lines out letter by letter, so the screen words them in
    /// full from the same run data and terms the game uses (GameplayUI.CallEndWaveUIs and the screen's
    /// Setup), for the lines the game shows. Continue goes on.
    /// </summary>
    public sealed class GauntletWonScreen : PanelScreen<GameplayUI_GauntletWonScreen>
    {
        private const string P = "gauntlet";

        public override string Key => "game.gauntlet_won";

        protected override GameplayUI_GauntletWonScreen Find()
            => GameplayUI.Instance != null ? GameplayUI.GauntletWonScreen : null;

        public override string ScreenName
        {
            get
            {
                var screen = Panel();
                if (screen == null) return null;
                var lines = new List<string>();
                if (screen.m_EnemyDefeatedText != null && screen.m_EnemyDefeatedText.gameObject.activeSelf)
                    lines.Add(Defeated());
                if (screen.m_NextEnemyText != null && screen.m_NextEnemyText.gameObject.activeSelf)
                    lines.Add(Next());
                lines.RemoveAll(string.IsNullOrEmpty);
                return string.Join(" ", lines);
            }
        }

        private static string Line(MultiplayerRunData run, string term)
        {
            KingSo king;
            if (run == null || run.player == null || !MultiplayerManager.TryResolveKing(run.kingId, out king)) return null;
            var text = LocalizationManager.GetTermTranslation(term).Replace("{KING}", run.player.username);
            return TextUtil.StripRichText(king.ProcessStringProperties(text));
        }

        private static string Defeated()
            => Wave.WaveKing == null ? null
                : Line(MultiplayerManager.Session?.GetDataByPlayerKing(Wave.WaveKing.Owner), "FinalWavePostUI_SuddenDeathDefeat");

        private static string Next()
        {
            var enemies = MultiplayerManager.Session?.GauntletEnemies;
            return enemies != null && enemies.Count > 0 ? Line(enemies[0], "FinalWavePostUI_SuddenDeathNext") : null;
        }

        public override void Build(GraphBuilder b)
        {
            var screen = Panel();
            if (screen == null) return;
            b.BeginStop("text");
            if (screen.m_EnemyDefeatedText != null && screen.m_EnemyDefeatedText.gameObject.activeSelf)
                b.AddItem(ControlId.Structural(P + ":defeated"), GraphNodes.Text(Defeated));
            if (screen.m_NextEnemyText != null && screen.m_NextEnemyText.gameObject.activeSelf)
                b.AddItem(ControlId.Structural(P + ":next"), GraphNodes.Text(Next));
            if (GameUi.Shown(screen.m_ContinueButton) != null)
            {
                b.BeginStop("continue").AddItem(GameUi.Id(screen.m_ContinueButton, P), GameUi.ButtonNode(screen.m_ContinueButton));
                b.SetStart(GameUi.Id(screen.m_ContinueButton, P));
            }
        }
    }
}
