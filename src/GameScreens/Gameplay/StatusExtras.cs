using Core;
using GameplayInterface;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The marks beside the gold and the lives: the extra lives badge ("+2", GameplayUI_ExtraLivesPopup),
    /// shown while the player has more lives than the most they can have; and the currency alert icon
    /// beside the gold, shown while a cataclysm threatens it (Inflation), whose words the calendar
    /// popup gives when it is hovered.
    /// </summary>
    internal static class StatusExtras
    {
        /// <summary>The extra lives badge's "+2", or null when there are none.</summary>
        public static string ExtraLives(PlayerLife life)
        {
            if (life == null || life.HealthPoints <= life.MaxHealthPoints || life.m_ExtraLivesPopup == null) return null;
            return GameUi.Text(life.m_ExtraLivesPopup.m_Text);
        }

        /// <summary>The currency alert's title and text, or null while it isn't shown.</summary>
        public static string CurrencyAlert()
        {
            var view = GameplayUI.Instance != null ? GameplayUI.PlacingView : null;
            if (view == null || view.m_CurrencyAlertIcon == null || !view.m_CurrencyAlertIcon.gameObject.activeInHierarchy) return null;
            string title, description;
            if (!view.TryGetEffectiveCataclysmText(true, out title, out description)) return null;
            return TextUtil.StripRichText(title + ": " + description);
        }
    }
}
