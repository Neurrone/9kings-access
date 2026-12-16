using GameplayInterface;
using TMPro;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The messages the game flashes over the kingdom by itself, none of which take input, spoken as
    /// they appear, in the game's words:
    /// - the cataclysm or blessing striking (GameplayUI_CataclysmUI), its name;
    /// - the warnings before a year (GameplayUI_FinalWave's panel): the enemy king's final assault,
    ///   chaos increasing;
    /// - a blessing coming next year (the timeline's calendar popup, pinned while the game shows the
    ///   plots it will touch);
    /// - a stalemate (GameplayUI_Stalemate), when neither army can win;
    /// - the hand being full (GameplayUI_MaxHandCardsWarning, "Max Cards"), when a card can't be added.
    /// </summary>
    internal static class Warnings
    {
        private static bool _cataclysmSpoken;
        private static string _finalWaveSpoken;
        private static bool _calendarFixed;
        private static bool _stalemate;
        private static float _maxCardsAlpha;
        private static TMP_Text _cataclysmTitle;

        public static void Tick()
        {
            if (GameplayUI.Instance == null) return;
            TickCataclysm();
            TickFinalWave();
            TickBlessing();
            TickStalemate();
            TickMaxCards();
        }

        public static void Reset()
        {
            _cataclysmSpoken = false;
            _finalWaveSpoken = null;
            _calendarFixed = false;
            _stalemate = false;
            _maxCardsAlpha = 0f;
            _cataclysmTitle = null;
        }

        // The title is written as the panel fades in, so it is spoken once it has words.
        private static void TickCataclysm()
        {
            var ui = GameplayUI.CataclysmUI;
            if (ui == null || !ui.gameObject.activeInHierarchy)
            {
                _cataclysmSpoken = false;
                return;
            }
            if (_cataclysmSpoken) return;
            if (_cataclysmTitle == null) _cataclysmTitle = ui.Q("Title").Get<TMP_Text>();
            var title = GameUi.Text(_cataclysmTitle);
            if (string.IsNullOrWhiteSpace(title)) return;
            Tts.Speak(title);
            _cataclysmSpoken = true;
        }

        // The panel shows a title and a subtitle; each warning is spoken once while it is up.
        private static void TickFinalWave()
        {
            var wave = GameplayUI.FinalWave;
            var panel = wave != null ? wave.m_PostUIPanel : null;
            if (panel == null || !wave.gameObject.activeInHierarchy || panel.canvasGroup == null || panel.canvasGroup.alpha <= 0f)
            {
                _finalWaveSpoken = null;
                return;
            }
            var title = panel.titleText != null && panel.titleText.gameObject.activeSelf ? GameUi.Text(panel.titleText) : null;
            var subtitle = panel.subtitleText != null && panel.subtitleText.gameObject.activeSelf ? GameUi.Text(panel.subtitleText) : null;
            var text = string.IsNullOrEmpty(subtitle) ? title : string.IsNullOrEmpty(title) ? subtitle : title + ". " + subtitle;
            if (string.IsNullOrEmpty(text) || text == _finalWaveSpoken) return;
            Tts.Speak(text);
            _finalWaveSpoken = text;
        }

        // The calendar popup is pinned (IsFixed) only for the blessing warning: the blessing's name and
        // "A blessing is coming next year".
        private static void TickBlessing()
        {
            var view = GameplayUI.PlacingView;
            var popup = view != null ? view.CalendarPopup : null;
            bool pinned = popup != null && popup.IsFixed;
            if (pinned && !_calendarFixed)
            {
                var title = GameUi.Text(popup.m_Title);
                var description = GameUi.Text(popup.m_Description);
                Tts.Speak(string.IsNullOrEmpty(title) ? description : title + ". " + description);
            }
            _calendarFixed = pinned;
        }

        private static void TickStalemate()
        {
            var stalemate = GameplayUI.Stalemate;
            bool up = stalemate != null && stalemate.gameObject.activeInHierarchy && stalemate._canvasGroup != null
                && stalemate._canvasGroup.alpha > 0f;
            if (up && !_stalemate) Tts.Speak(GameUi.Text(stalemate._text));
            _stalemate = up;
        }

        // The warning jumps fully visible each time it plays, then fades.
        private static void TickMaxCards()
        {
            var warning = GameplayUI.MaxHandCardsWarning;
            var group = warning != null ? warning.m_MaxHandCardsCanvasGroup : null;
            float alpha = group != null && warning.gameObject.activeInHierarchy ? group.alpha : 0f;
            if (alpha > _maxCardsAlpha + 0.05f) Tts.Speak(GameUi.Text(warning.m_MaxHandCardsText));
            _maxCardsAlpha = alpha;
        }
    }
}
