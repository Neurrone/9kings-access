using GameplayInterface;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The daily missions, opened from the pause menu of a multiplayer run (GameplayUI_MissionScreen),
    /// named by its title ("Daily Mission"). Each mission reads as its task and its reward; Back returns
    /// to the pause menu, as Escape does in the game. The pause menu counts as open while this is up, so
    /// it sits a layer above it. The run's mission screen only shows the missions: rerolling them is done
    /// from the multiplayer hub.
    /// </summary>
    public sealed class MultiplayerMissionScreen : PanelScreen<GameplayUI_MissionScreen>
    {
        private const string P = "mpmission";

        public override string Key => "game.mp_missions";
        public override int Layer => Layers.SubPanel;
        public override bool IsPlayerWindow => true;

        protected override GameplayUI_MissionScreen Find()
            => GameplayUI.Instance != null ? GameplayUI.MissionScreen : null;

        protected override Button BackButton(GameplayUI_MissionScreen panel) => panel.m_BackButton;

        public override string ScreenName => GameUi.Text(Panel()?.m_ScreenTitle);

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            b.BeginStop("missions");
            var missions = panel.m_Missions;
            int count = 0;
            foreach (var m in missions) if (m != null && m.gameObject.activeSelf) count++;
            int index = 0;
            foreach (var m in missions)
            {
                if (m == null || !m.gameObject.activeSelf) continue;
                var mission = m;
                index++;
                b.AddItem(GameUi.Id(mission, P), GameUi.ItemNode(() => GameUi.Text(mission.m_MissionText),
                    highlight: () => GameUi.Highlight(mission.MissionSelectable != null ? mission.MissionSelectable.gameObject : mission.gameObject),
                    state: () => Loc.T("mprun.mission_reward", new { value = GameUi.Text(mission.m_RewardText) }),
                    position: GraphNodes.Position(index, count)));
            }
            b.BeginStop("back").AddItem(GameUi.Id(panel.m_BackButton, P), GameUi.ButtonNode(panel.m_BackButton));
        }
    }
}
