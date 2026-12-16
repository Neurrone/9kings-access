using System.Collections.Generic;
using GameplayInterface.Tutorial;
using UnityEngine;

namespace NineKingsAccess.GameScreens
{
    /// <summary>
    /// Reads the game's tutorial boxes (GameplayUI_TutorialDialogPopup: the first run's steps, the life
    /// lost and chaos tips, the difficulty tip on the king's page) when one appears or its words change,
    /// whatever screen is up, once for each new wording. Queued, so it never cuts off what the player
    /// asked for. The game's boxes have no key to close them: each goes when the player does what it asks, or after a while. F1
    /// (<see cref="Reread"/>) reads the box showing again, or the last one read.
    ///
    /// A box that teaches the mouse (drag a card, click at the enemies, hover a plot) is read as the
    /// mod's way of doing the same thing instead; the others are read as the game words them.
    /// </summary>
    public static class TutorialPopups
    {
        private static readonly Dictionary<GameplayUI_TutorialDialogPopup, string> _spoken =
            new Dictionary<GameplayUI_TutorialDialogPopup, string>();
        private static GameplayUI_TutorialDialogPopup[] _popups = new GameplayUI_TutorialDialogPopup[0];
        private static int _sceneKey = int.MinValue;
        private static string _last;

        // The game's tutorial terms whose words teach the mouse, and the mod's words for them.
        private static readonly Dictionary<string, string> _modWords = new Dictionary<string, string>
        {
            { "Tutorial_Base", "tutorial.base" },
            { "Tutorial_Troop", "tutorial.troop" },
            { "Tutorial_BaseAim", "tutorial.base_aim" },
            { "Tutorial_BaseAimPad", "tutorial.base_aim" },
            { "Tutorial_Hover", "tutorial.hover" },
            { "Tutorial_Hover_Gamepad", "tutorial.hover" },
            { "Tutorial_Damage", "tutorial.damage" },
            { "Tutorial_Speed", "tutorial.speed" },
            { "Tutorial_Auto", "tutorial.auto" },
            { "Tutorial_KingReroll", "tutorial.king_reroll" },
            { "Tutorial_Pit", "tutorial.pit" },
        };

        // The box's words, or the mod's when they teach the mouse.
        private static string Words(GameplayUI_TutorialDialogPopup popup)
        {
            var text = GameUi.Text(popup.m_Text);
            if (string.IsNullOrWhiteSpace(text)) return text;
            foreach (var pair in _modWords)
                if (text == TextUtil.StripRichText(I2.Loc.LocalizationManager.GetTermTranslation(pair.Key)))
                    return Loc.T(pair.Value);
            return text;
        }

        public static void Tick()
        {
            Refresh();
            foreach (var popup in _popups)
            {
                if (popup == null) continue;
                string text = Visible(popup) ? Words(popup) : null;
                string before;
                _spoken.TryGetValue(popup, out before);
                if (text == before || string.IsNullOrWhiteSpace(text)) continue;
                // A box fading out and back in with the same words (as it does while the player
                // works through its step) is not read again; F1 reads it.
                _spoken[popup] = text;
                _last = text;
                Tts.Speak(text);
            }
        }

        /// <summary>Read the tutorial box showing again, or the last one read when none shows.</summary>
        public static void Reread()
        {
            Refresh();
            string text = null;
            foreach (var popup in _popups)
                if (Visible(popup)) { text = Words(popup); break; }
            if (string.IsNullOrWhiteSpace(text)) text = _last;
            Tts.Speak(string.IsNullOrWhiteSpace(text) ? Loc.T("tutorial.none") : text, interrupt: true);
        }

        // On screen: its object is on and its box is fading in or shown (the game fades the box out
        // with SetVisible(false) while the step waits for the player to finish an action).
        private static bool Visible(GameplayUI_TutorialDialogPopup popup)
            => popup != null && popup.gameObject.activeInHierarchy && popup.m_DialogPopupCanvasGroup.alpha > 0.5f;

        // The boxes are part of their scenes and are found again only when the loaded scenes change.
        private static void Refresh()
        {
            int key = GameUi.LoadedScenesKey();
            if (key == _sceneKey) return;
            _sceneKey = key;
            _popups = Object.FindObjectsByType<GameplayUI_TutorialDialogPopup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var dead = new List<GameplayUI_TutorialDialogPopup>();
            foreach (var popup in _spoken.Keys) if (popup == null) dead.Add(popup);
            foreach (var popup in dead) _spoken.Remove(popup);
        }
    }
}
