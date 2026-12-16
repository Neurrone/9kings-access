using Core;
using Core.Kingdoms;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// Expanding the kingdom. The Expansion Tower (ConstructionPit) rises beside the kingdom when plots
    /// can be bought; selecting it switches expansion mode (GameplayUI_ConstructionView) on and off. In
    /// expansion mode the hand is put away and the locked plots show, each with its price; selecting one
    /// buys it. Before the tower is first used the game shows a popup saying what it does.
    ///
    /// The tower is a stop of its own, a toggle for expansion mode, read with the popup's words. The
    /// locked plots join the kingdom grid while expansion mode is on (<see cref="ShowsLocked"/>), read
    /// as locked with their price, and Enter on one buys it the way a click does: the cursor goes onto
    /// the plot and its own collider takes the click (SectionCollider.OnMouseDown), so every rule and
    /// effect of a real purchase applies.
    /// </summary>
    internal static class Construction
    {
        private const string P = "build";

        /// <summary>Expansion mode is on: the locked plots show and can be bought.</summary>
        public static bool Expanding
        {
            get
            {
                var view = GameplayUI.Instance != null ? GameplayUI.ConstructionView : null;
                return view != null && view.ConstructionModeEnabled;
            }
        }

        /// <summary>A locked plot the game shows in expansion mode (not one locked for good).</summary>
        public static bool ShowsLocked(KingdomArea area)
            => area != null && !area.Unlocked && Expanding && area.CanShowTerrain();

        /// <summary>A locked plot's name: the game has no word for it.</summary>
        public static string LockedLabel() => Loc.T("build.locked");

        /// <summary>A locked plot's price as the game shows it on hover, and whether there is gold
        /// enough (the game marks the plots it can afford).</summary>
        public static string LockedState(KingdomArea area)
        {
            var price = Loc.T("build.price", new
            {
                cost = Wave.Data.NextTerrainCost,
                gold = LocalizationManager.GetTermTranslation("UI_Custom_Conditions_Gold"),
            });
            return area.CanBuyTerrain() ? price : price + ", " + Loc.T("build.cant_afford");
        }

        /// <summary>Buy a locked plot, as clicking it does.</summary>
        public static void Buy(KingdomArea area)
        {
            if (area == null || area.Unlocked) return;
            if (!area.CanBuyTerrain())
            {
                Tts.Speak(Loc.T("build.cant_afford"), interrupt: true);
                return;
            }
            CardDrag.PointAt(area);
            area.m_SectionCollider.OnMouseDown();
            if (area.Unlocked) Tts.Speak(Loc.T("build.bought"), interrupt: true);
        }

        // ---- the Expansion Tower ----

        private static ConstructionPit Tower()
        {
            var tower = ConstructionPit.Instance;
            return tower != null && tower.isActiveAndEnabled && ConstructionPit.IsConstructionPitShowing ? tower : null;
        }

        /// <summary>The tower's stop, while it stands beside the kingdom.</summary>
        public static void BuildTower(GraphBuilder b)
        {
            var tower = Tower();
            if (tower == null) return;
            b.BeginStop("tower");
            var node = GraphNodes.Toggle(
                () => LocalizationManager.GetTermTranslation("UI_ExpansionTower"),
                () => Expanding,
                // The gamepad's own way in (Input.EnableConstructionPit), which a click on the tower also runs.
                () => tower.EnableConstructionPit_Gamepad(),
                enabled: () => !ConstructionPit.AnimatingConstructionPit && tower.CanEnableConstructionMode(),
                announceOnActivate: false);
            node.OnFocus = () => CardDrag.PointAt(tower.m_Renderer.bounds.center);
            node.With(GraphNodes.TooltipPart(() => LocalizationManager.GetTermTranslation("Tower_Hover")));
            b.AddItem(GameUi.Id(tower, P), node);
        }

        // ---- announcements ----

        private static bool _wasExpanding;
        private static bool _popupShown;

        /// <summary>Expansion mode switching ("Expansion Mode", "Expansion Mode, off"), and the
        /// popup the game shows when the tower first rises.</summary>
        public static void Tick()
        {
            if (GameplayUI.Instance == null) return;
            var view = GameplayUI.ConstructionView;
            bool expanding = view != null && view.ConstructionModeEnabled;
            // The game also leaves it by itself, once the plots it allows are bought.
            if (expanding != _wasExpanding && view != null)
                Tts.Speak(expanding
                    ? GameUi.Text(view.m_ConstructionModeTitle)
                    : GameUi.Text(view.m_ConstructionModeTitle) + ", " + Loc.T("value.off"));
            _wasExpanding = expanding;

            // The popup on hover says only what the tower's tooltip says; the one shown when it rises
            // says that the kingdom can now be expanded.
            bool popup = view != null && view.m_ShowingPopup;
            if (popup && !_popupShown)
            {
                var text = GameUi.Text(view.m_PopupDescription);
                if (text != LocalizationManager.GetTermTranslation("Tower_Hover"))
                    Tts.Speak(GameUi.Text(view.m_PopupTitle) + ". " + text);
            }
            _popupShown = popup;
        }

        public static void Reset()
        {
            _wasExpanding = false;
            _popupShown = false;
        }
    }
}
