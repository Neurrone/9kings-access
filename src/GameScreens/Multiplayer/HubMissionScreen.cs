using MultiplayerHubInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Multiplayer
{
    /// <summary>
    /// Daily missions (MultiplayerHubUI_MissionScreen), named by its title ("Daily Mission"). The first
    /// stop is the three missions, one row each: the mission with the medals it rewards, then its
    /// reroll button with its price ("Reroll mission, 3 Medals"); the second is the medals and Back. Escape
    /// goes back to the hub, as the game's back does.
    /// </summary>
    public sealed class HubMissionScreen : PanelScreen<MultiplayerHubUI_MissionScreen>
    {
        private const string P = "mp.missions";

        public override string Key => "mp.missions";
        public override int Layer => NineKingsAccess.Screens.Layers.Base;
        protected override MultiplayerHubUI_MissionScreen Find() => MultiplayerScreens.Sub<MultiplayerHubUI_MissionScreen>();
        protected override Button BackButton(MultiplayerHubUI_MissionScreen panel) => panel.m_BackButton;

        public override string ScreenName => Panel() is var p && p != null ? GameUi.Text(p.m_ScreenTitle) : null;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            b.BeginStop("missions");
            foreach (var mission in new[] { panel.m_MultiplayerMission1, panel.m_MultiplayerMission2, panel.m_MultiplayerMission3 })
            {
                if (mission == null || !mission.gameObject.activeInHierarchy) continue;
                var m = mission;
                b.StartRow("missions");
                b.AddItem(GameUi.Id(m, P), GameUi.ItemNode(() => GameUi.Text(m.m_MissionText),
                    highlight: () => GameUi.Highlight(m.MissionSelectable.gameObject),
                    state: () => Loc.T("mp.reward", new { count = GameUi.Text(m.m_RewardText) })));
                if (GameUi.Shown(m.m_RerollButton) != null)
                    b.AddItem(GameUi.Id(m.m_RerollButton, P), GameUi.ButtonNode(m.m_RerollButton,
                        () => Gameplay.DecisionViews.RerollLabel(Loc.T("mp.reroll_mission"), m.m_RerollButtonText, Loc.T("mp.medals"))));
                b.EndRow();
            }

            b.BeginStop("buttons");
            b.AddItem(ControlId.Structural(P + ":medals"), MultiplayerScreens.MedalsNode(panel.m_GoldAmountText));
            b.AddItem(GameUi.Id(panel.m_BackButton, P), GameUi.ButtonNode(panel.m_BackButton));
        }
    }
}
