using System;
using I2.Loc;
using MultiplayerHubInterface;
using MultiplayerSystems;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Multiplayer
{
    /// <summary>
    /// Customizing the king's face (MultiplayerHubUI_KingCustomizationScreen), named by its title
    /// ("Customize"). The first stop is the parts the game steps with arrows: Head, Eyes, Mouth,
    /// Background and Victory Track, each read as the part's name, Left and Right pressing the game's
    /// arrows (a victory track plays as it is chosen, as in the game). The second is the medals, "Unlock
    /// item" with its price (a random locked item, bought with medals), Reset and Back, which saves the
    /// face and returns to the hub, as Escape does in the game. After buying, the game shows the item
    /// won with a Continue button; that is spoken and becomes the only stop until Continue.
    /// </summary>
    public sealed class HubCustomizationScreen : PanelScreen<MultiplayerHubUI_KingCustomizationScreen>
    {
        private const string P = "mp.custom";
        private static readonly ControlId UnlockedId = ControlId.Structural(P + ":unlocked");
        private bool _unlocked;

        public override string Key => "mp.customize";
        public override int Layer => NineKingsAccess.Screens.Layers.Base;
        protected override MultiplayerHubUI_KingCustomizationScreen Find() => MultiplayerScreens.Sub<MultiplayerHubUI_KingCustomizationScreen>();
        protected override Button BackButton(MultiplayerHubUI_KingCustomizationScreen panel)
            => Unlocked(panel) ? null : panel.m_BackButton;

        public override string ScreenName => Panel() is var p && p != null ? GameUi.Text(p.m_ScreenTitle) : null;

        // The item won, shown over the page once the game's roulette stops on it.
        private static bool Unlocked(MultiplayerHubUI_KingCustomizationScreen panel)
        {
            var group = panel.m_UIHolder2CanvasGroup;
            return group != null && group.gameObject.activeInHierarchy && group.alpha > 0.5f
                && GameUi.Shown(panel.m_UnlockItemContinueButton) != null;
        }

        public override void OnPush() => _unlocked = false;

        public override void OnUpdate()
        {
            var panel = Panel();
            if (panel == null) return;
            bool unlocked = Unlocked(panel);
            if (unlocked && !_unlocked) NineKingsAccess.UI.Navigation.FocusNode(UnlockedId);
            _unlocked = unlocked;
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;

            if (Unlocked(panel))
            {
                b.BeginStop("unlocked");
                b.AddItem(UnlockedId, GraphNodes.Text(() => UnlockedName(panel)));
                b.AddItem(GameUi.Id(panel.m_UnlockItemContinueButton, P), GameUi.ButtonNode(panel.m_UnlockItemContinueButton));
                return;
            }

            b.BeginStop("parts");
            AddPart(b, panel, panel.m_HeadLabel, panel.m_HeadLeftButton, panel.m_HeadRightButton, (s, k) => s.Heads[k.head]);
            AddPart(b, panel, panel.m_EyesLabel, panel.m_EyesLeftButton, panel.m_EyesRightButton, (s, k) => s.Eyes[k.eyes]);
            AddPart(b, panel, panel.m_MouthLabel, panel.m_MouthLeftButton, panel.m_MouthRightButton, (s, k) => s.Mouths[k.mouth]);
            AddPart(b, panel, panel.m_WallLabel, panel.m_WallLeftButton, panel.m_WallRightButton, (s, k) => s.Backgrounds[k.background]);
            if (GameUi.Shown(panel.m_VictoryAudioRightButton) != null)
                b.AddItem(ControlId.Structural(P + ":victory"), MultiplayerScreens.Stepper(
                    () => GameUi.Text(panel.m_VictoryAudioLabel), () => GameUi.Text(panel.m_VictoryAudioText),
                    panel.m_VictoryAudioLeftButton, panel.m_VictoryAudioRightButton));

            b.BeginStop("buttons");
            b.AddItem(ControlId.Structural(P + ":medals"), MultiplayerScreens.MedalsNode(panel.m_GoldText));
            var shop = panel.m_ShopButton;
            if (GameUi.Shown(shop) != null)
                b.AddItem(GameUi.Id(shop, P), GameUi.ButtonNode(shop,
                    () => Loc.T("mp.unlock_item", new { item = GameUi.Text(panel.m_ShopText), cost = GameUi.Text(panel.m_ShopCost) }),
                    enabled: () => shop.IsInteractable()));
            if (GameUi.Shown(panel.m_ResetButton) != null)
                b.AddItem(GameUi.Id(panel.m_ResetButton, P), MultiplayerScreens.IconButton(panel.m_ResetButton, "Text_Reset"));
            b.AddItem(GameUi.Id(panel.m_BackButton, P), GameUi.ButtonNode(panel.m_BackButton,
                () => GameUi.Text(panel.m_BackButtonLabel)));
        }

        // An item's name. The game's Blank Eyes ask for "Skin_BlankEye", but its text has them under
        // "Skin_BlankEyes", so the game shows them without a name.
        private static string ItemName(KingSkinItemSO item)
        {
            if (item == null) return null;
            var name = LocalizationManager.GetTermTranslation(item.Name);
            return string.IsNullOrEmpty(name) ? LocalizationManager.GetTermTranslation(item.Name + "s") : name;
        }

        // The item won, as the game names it. When the game has no name to show, the item is the worn part
        // whose own name is missing: the game puts an item on as it is won.
        private static string UnlockedName(MultiplayerHubUI_KingCustomizationScreen panel)
        {
            var shown = GameUi.Text(panel.m_UnlockedItemName);
            KingSkinsSO skins;
            KingSkin skin;
            if (!string.IsNullOrWhiteSpace(shown) || !panel.TryGetSelectedKingCustomization(out skins, out skin)) return shown;
            foreach (var item in new[] { skins.Heads[skin.head], skins.Eyes[skin.eyes], skins.Mouths[skin.mouth], skins.Backgrounds[skin.background] })
                if (item != null && string.IsNullOrEmpty(LocalizationManager.GetTermTranslation(item.Name))) return ItemName(item);
            return shown;
        }

        // One part of the face: its label, and the name of the item the game shows on it.
        private static void AddPart(GraphBuilder b, MultiplayerHubUI_KingCustomizationScreen panel, TMPro.TMP_Text label,
            Button left, Button right, Func<KingSkinsSO, KingSkin, KingSkinItemSO> item)
        {
            if (GameUi.Shown(right) == null) return;
            b.AddItem(GameUi.Id(right, P), MultiplayerScreens.Stepper(() => GameUi.Text(label), () =>
            {
                KingSkinsSO skins;
                KingSkin skin;
                if (!panel.TryGetSelectedKingCustomization(out skins, out skin)) return null;
                var chosen = item(skins, skin);
                return ItemName(chosen);
            }, left, right).WithLook(() =>
            {
                KingSkinsSO skins;
                KingSkin skin;
                var chosen = panel.TryGetSelectedKingCustomization(out skins, out skin) ? item(skins, skin) : null;
                return chosen != null ? "skins/" + chosen.name : null;
            }));
        }
    }
}
