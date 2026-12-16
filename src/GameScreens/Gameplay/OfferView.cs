using System.Collections.Generic;
using Core;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// Pieces shared by the screens that offer cards between years (the pick after a battle, the
    /// merchant), and the way back from the kingdom to any view hidden by its eye button (those two, the
    /// decree choice, the diplomat). The eye hides the view to show the kingdom (their ChangeView);
    /// while it is hidden the kingdom screen is on top,
    /// and <see cref="Build"/> gives it a stop with the offer's title, which presses the same eye to
    /// bring the offer back.
    /// </summary>
    internal static class OfferView
    {
        private const string P = "offer";

        /// <summary>A title the game splits over lines ("Battle Won" / "Pick Your Loot"), read as one
        /// line with a pause between.</summary>
        public static string Title(TMP_Text text)
        {
            if (text == null || string.IsNullOrEmpty(text.text)) return null;
            var parts = new List<string>();
            foreach (var line in text.text.Split('\n'))
            {
                var part = TextUtil.StripRichText(line);
                if (!string.IsNullOrEmpty(part)) parts.Add(part);
            }
            return string.Join(", ", parts);
        }

        /// <summary>A button's own text, or a game term when it shows only an icon.</summary>
        public static string LabelOr(Button button, string term)
        {
            var label = GameUi.Label(button);
            return string.IsNullOrWhiteSpace(label) ? LocalizationManager.GetTermTranslation(term) : label;
        }

        /// <summary>The offer or choice hidden behind the kingdom right now (the pick after a battle, the
        /// merchant, the decree choice, the diplomat): its eye button and its title.</summary>
        private static bool Hidden(out Button eye, out string title)
        {
            eye = null;
            title = null;
            if (GameplayUI.Instance == null) return false;
            var shop = GameUi.Shown(GameplayUI.ShopView);
            if (shop != null && !shop.m_ShopOn && !shop.m_ShowingSeasonCardsScreen && shop.m_IsTerrainViewActive)
            {
                eye = shop.m_ChangeViewButton;
                title = Title(shop.m_Title);
                return true;
            }
            var merchant = GameUi.Shown(GameplayUI.MerchantView);
            if (merchant != null && !merchant.m_ShopOn && merchant.m_IsTerrainViewActive)
            {
                eye = merchant._changeViewBtn;
                title = Title(merchant.m_Title);
                return true;
            }
            var policy = GameplayUI.PolicyView;
            if (policy != null && policy.IsActive() && policy.m_IsTerrainViewActive && !policy.m_ShowingSeasonDecreesScreen
                && GameUi.Shown(policy.m_ChangeViewButton) != null)
            {
                eye = policy.m_ChangeViewButton;
                title = DecreeScreen.Title();
                return true;
            }
            var diplomat = GameplayUI.DiplomatView;
            if (diplomat != null && diplomat.IsActive() && diplomat.m_IsTerrainViewActive && diplomat.screen02 != null
                && GameUi.Shown(diplomat.screen02.ChangeViewBtn) != null)
            {
                eye = diplomat.screen02.ChangeViewBtn;
                title = GameUi.Text(diplomat.screen02.Title);
                return true;
            }
            return false;
        }

        /// <summary>An offer is hidden to show the kingdom: the hand is shown but can't be played.</summary>
        public static bool Viewing => Hidden(out _, out _);

        /// <summary>On the kingdom screen while an offer is hidden: a stop with the offer's title that
        /// brings it back.</summary>
        public static void Build(GraphBuilder b)
        {
            if (!Hidden(out var eye, out var title)) return;
            b.BeginStop("offer");
            b.AddItem(GameUi.Id(eye, P), GameUi.ButtonNode(eye, label: () => Hidden(out _, out var t) ? t : null));
        }

        /// <summary>Escape on the kingdom while an offer is hidden brings the offer back. False when no
        /// offer is hidden.</summary>
        public static bool Back()
        {
            if (!Hidden(out var eye, out _)) return false;
            GameUi.Press(eye);
            return true;
        }
    }
}
