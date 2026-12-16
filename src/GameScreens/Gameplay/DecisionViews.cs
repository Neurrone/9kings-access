using System;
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
    /// What the year's choice views share (the royal decree, the prophet, the diplomat): the reroll
    /// button with its cost, the eye button that hides the view to show the kingdom, the gold, the
    /// lines the game types out letter by letter, and the reroll price every reroll button reads. The way back to a view hidden by its eye button is
    /// <see cref="OfferView"/>.
    /// </summary>
    internal static class DecisionViews
    {
        /// <summary>A game term with its rich text removed.</summary>
        public static string Term(string term) => TextUtil.StripRichText(LocalizationManager.GetTermTranslation(term));

        /// <summary>The gold to spend on rerolls, as the kingdom's status reads it.</summary>
        public static NodeVtable Gold() => GraphNodes.Text(() => Term("UI_Custom_Conditions_Gold"))
            .With(new NodeAnnouncement(() => Wave.Data.Currency.ToString(), live: true, kind: AnnouncementKinds.Value));

        /// <summary>A reroll button, named for what it rerolls with its price ("Reroll kings, 10 Gold"),
        /// and the free rerolls left ("x3") when the game shows them. Enter presses it; when the offer changes, the new offer
        /// (<paramref name="offer"/>) is spoken. The game refuses with a sound when the gold is short,
        /// and then nothing is said.</summary>
        public static NodeVtable Reroll(Button button, TMP_Text text, TMP_Text free, Func<string> offer, string nameKey)
            => GameUi.ButtonNode(button,
                label: () => RerollLabel(Loc.T(nameKey), text),
                tooltip: () => GameUi.Shown(free) != null ? GameUi.Text(free) : null,
                activate: () =>
                {
                    var before = offer();
                    GameUi.Press(button);
                    var after = offer();
                    if (!string.IsNullOrEmpty(after) && after != before) Tts.Speak(after, interrupt: true);
                });

        /// <summary>The price out of the game's "REROLL: {VAR1}" (a cost, or "+20" when the Payroll decree
        /// pays for the first reroll), read like a card's price: "10 Gold", or in
        /// <paramref name="currency"/> ("3 Medals").</summary>
        public static string RerollPrice(TMP_Text text, string currency = null)
        {
            var shown = GameUi.Text(text);
            var term = LocalizationManager.GetTermTranslation("GameplayUI_MerchantView_RerollBtn");
            int at = term != null ? term.IndexOf("{VAR1}", StringComparison.Ordinal) : -1;
            if (at < 0) return shown;
            string before = term.Substring(0, at), after = term.Substring(at + "{VAR1}".Length);
            if (!shown.StartsWith(before) || !shown.EndsWith(after) || shown.Length < before.Length + after.Length) return shown;
            var price = shown.Substring(before.Length, shown.Length - before.Length - after.Length).Trim();
            return Loc.T("merchant.price", new
            {
                price,
                gold = currency ?? LocalizationManager.GetTermTranslation("UI_Custom_Conditions_Gold"),
            });
        }

        /// <summary>A reroll named for what it rerolls, with its price: "Reroll decrees, 10 Gold".</summary>
        public static string RerollLabel(string name, TMP_Text text, string currency = null)
            => name + ", " + RerollPrice(text, currency);

        /// <summary>The eye button that hides the view to show the kingdom, named with the game's "View
        /// Base" (the words it puts on the same action after a multiplayer battle).</summary>
        public static NodeVtable ViewBase(Button button) => GameUi.ButtonNode(button, () => Term("UI_ViewBase"));

        /// <summary>
        /// A line the game types out letter by letter, with its Continue button hidden until the line is
        /// whole. The line is built only once it is whole; when it becomes whole focus moves to it, so it
        /// is read (the navigator applies the move once the line is built).
        /// </summary>
        public sealed class Reveal
        {
            private bool _shown;

            public void Tick(bool shown, ControlId id)
            {
                if (shown && !_shown) NineKingsAccess.UI.Navigation.FocusNode(id);
                _shown = shown;
            }

            public void Reset() => _shown = false;
        }
    }
}
