using Core;
using GameplayInterface;
using I2.Loc;
using KingManagement;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The face of an enemy player's king that flashes up when they are defeated in a multiplayer run
    /// (GameplayUI_MultiplayerEnemyDeathScreen), between the end of a year and its offers. It shows only
    /// the face and plays out by itself, so the screen just names it, in the game's words for a
    /// defeated king ("X was defeated!"), with the player's name as the game uses it.
    /// </summary>
    public sealed class MultiplayerEnemyDeathScreen : PanelScreen<GameplayUI_MultiplayerEnemyDeathScreen>
    {
        public override string Key => "game.mp_enemy_death";

        protected override GameplayUI_MultiplayerEnemyDeathScreen Find()
            => GameplayUI.Instance != null ? GameplayUI.MultiplayerEnemyDeathScreen : null;

        public override string ScreenName
        {
            get
            {
                var screen = Panel();
                if (screen == null || screen.m_CurrentDeathSFX == null) return null;
                var king = KingManager.kings?.GetEntry(screen.m_CurrentDeathSFXOwner)?.King;
                if (king == null) return null;
                var name = MultiplayerSystems.MultiplayerManager.Session?.GetDataByPlayerKing(king.Owner)?.player?.username;
                if (string.IsNullOrEmpty(name)) name = king.name;
                var text = LocalizationManager.GetTermTranslation("FinalWavePostUI_SuddenDeathDefeat").Replace("{KING}", name);
                return TextUtil.StripRichText(king.ProcessStringProperties(text));
            }
        }
    }
}
