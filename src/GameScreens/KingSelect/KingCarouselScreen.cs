using KingSelectionUI;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.KingSelect
{
    /// <summary>
    /// Choose a King (KingSelection_Main): the carousel of king cards. The first stop is the kings as a
    /// list in the carousel's order; focusing one turns the carousel to it the way clicking a side
    /// card does (TryFocusCard), and Enter presses its card, which opens the king's page or, for a
    /// locked king, plays the game's refusal sound. A locked king reads its unlock goal and progress,
    /// as the card shows them. The second stop is Random King and Back. Escape goes back to the main
    /// menu as the game's own Escape does. After the random roulette stops, focus moves to the king it
    /// picked.
    /// </summary>
    public sealed class KingCarouselScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "kings";
        private bool _spinning;

        public override string Key => "game.king_selection";

        public override bool IsActive() => Main() != null;

        /// <summary>The carousel panel while it is on screen and the zoom-in from the menu is done.</summary>
        internal static KingSelection_Main Main()
        {
            var ks = KingSelectScreens.Controller();
            if (ks == null || ks.introductionPending) return null;
            var main = ks.Main;
            return main != null && main.isActiveAndEnabled && main.m_Cards != null ? main : null;
        }

        public override string ScreenName
        {
            get
            {
                var main = Main();
                return main != null ? GameUi.Text(main.m_SelectYourKingText) : null;
            }
        }

        // The scene behind the carousel is the turned-to king's.
        public override string Scene
        {
            get
            {
                var main = Main();
                return main != null ? NineKingsAccess.Looks.Looks.King(main.SelectedCard.King, "backdrop") : null;
            }
        }

        public override void OnPush() => _spinning = false;

        public override void OnUpdate()
        {
            var main = Main();
            if (main == null) return;
            if (_spinning && !main.m_RandomKingSpinning)
                Navigation.FocusNode(GameUi.Id(main.SelectedCard, P));
            _spinning = main.m_RandomKingSpinning;
        }

        public override void Build(GraphBuilder b)
        {
            var main = Main();
            if (main == null) return;
            var cards = main.m_Cards;

            b.BeginStop("kings");
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (card == null) continue;
                int index = i;
                var node = GameUi.ItemNode(() => card.King.name,
                    highlight: () => main.TryFocusCard(card, index),
                    activate: () => GameUi.Press(card.Button),
                    state: () => card.Enabled ? null : Loc.T("achievement.locked"),
                    tooltip: () => card.Enabled ? null : UnlockText(card),
                    position: GraphNodes.Position(i + 1, cards.Length))
                    .WithLook(() => NineKingsAccess.Looks.Looks.King(card.King, "card"));
                b.AddItem(GameUi.Id(card, P), node);
            }
            b.SetStart(GameUi.Id(main.SelectedCard, P));

            b.BeginStop("buttons");
            var random = main.m_RandomKingButton;
            if (GameUi.Shown(random) != null)
                b.AddItem(GameUi.Id(random, P), GameUi.ButtonNode(random, () => Loc.T("kings.random")));
            b.AddItem(GameUi.Id(main.m_BackToMenuButton, P), GameUi.ButtonNode(main.m_BackToMenuButton));
        }

        // What a locked card shows: its unlock goal (or "available in the full game"), then the progress
        // count the card draws as "3 | 9".
        private static string UnlockText(KingSelectionCard card)
        {
            var goal = GameUi.Text(card.m_NameText);
            var unlock = card.King.UnlockMechanism;
            if (unlock == null || string.IsNullOrEmpty(card.m_UnlockText.text)) return goal;
            return goal + ", " + Loc.T("kings.progress",
                new { current = unlock.GetCurrentValue(), max = unlock.GetMaxValue() });
        }

        public override bool OnBack()
        {
            var main = Main();
            if (main == null) return false;
            main.LoadMainMenu(stopMusic: false);
            return true;
        }
    }
}
