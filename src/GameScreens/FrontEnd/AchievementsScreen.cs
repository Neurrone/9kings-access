using System.Collections.Generic;
using Achievements;
using MainMenuUI;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.FrontEnd
{
    /// <summary>
    /// Extras, Achievements (MainMenuUI_Achievements): every achievement as a list item reading its name,
    /// whether it is unlocked, and its description. Space opens the description with the cards it
    /// mentions. The game's empty "????" slots are left out. The Back button is the second stop, and
    /// Escape presses it.
    /// </summary>
    public sealed class AchievementsScreen : PanelScreen<MainMenuUI_Achievements>
    {
        public override string Key => "game.main_menu.achievements";
        public override string ScreenName => GameUi.Text(Panel()?._title);

        protected override MainMenuUI_Achievements Find() => GameUi.MainMenuSub<MainMenuUI_Achievements>();
        protected override Button BackButton(MainMenuUI_Achievements panel) => panel._backBtn;

        private readonly List<MainMenuUI_Achievements_Achievement> _shown = new List<MainMenuUI_Achievements_Achievement>();

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null || panel._achievements == null) return;

            _shown.Clear();
            foreach (var tile in panel._achievements)
                if (tile != null && tile.HasAchievement) _shown.Add(tile);

            b.BeginStop("list");
            for (int i = 0; i < _shown.Count; i++)
            {
                var tile = _shown[i];
                var a = tile.achievement;
                b.AddItem(ControlId.Structural("achievement:" + (int)a.id), GameUi.ItemNode(
                    () => a.translatedName,
                    // The game's own move: focus the tile, show its title and description, scroll to it.
                    highlight: () => panel.SetCurrentIndex(tile.Index)?.scrollPositionSetter?.Set(),
                    details: () => OpenDetails(a),
                    state: () => Loc.T(a.isUnlocked ? "achievement.unlocked" : "achievement.locked"),
                    tooltip: () => TextUtil.StripRichText(a.translatedDescription),
                    position: GraphNodes.Position(i + 1, _shown.Count),
                    look: () => "achievements/" + a.name));
            }

            var back = GameUi.ButtonNode(panel._backBtn);
            back.OnFocus = panel.SelectBackBtn;
            b.BeginStop("back").AddItem(GameUi.Id(panel._backBtn, "achievements"), back);
        }

        private static void OpenDetails(AchievementSO a)
        {
            var result = AchievementDescriptionResult.Create(a, a.translatedDescription, UnityEngine.Color.white);
            NineKingsAccess.Screens.DetailsScreen.Open(a.translatedName, result.Description, CardReader.Mentions(result));
        }
    }
}
