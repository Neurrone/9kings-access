using BanisherInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.RunStart
{
    /// <summary>
    /// The banish screen (BanisherUI_Main), shown before the year showcase when the king carries the
    /// Banisher perk: pick the enemy kings to keep out of the run. Named by its title and, when the perk
    /// allows more than one, the count left (the game's "2 | 3"). The first stop is the kings: Enter
    /// presses a card, which banishes that king, and a banished king reads as selected; the run starts
    /// once all are picked. The second stop is Reset, shown after a pick when there is more than one to
    /// make.
    /// </summary>
    public sealed class BanisherScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "banisher";
        private readonly GameUi.SceneLookup<BanisherUI_Main> _main = new GameUi.SceneLookup<BanisherUI_Main>();

        public override string Key => "game.banisher";

        private BanisherUI_Main Main()
        {
            var main = _main.Get();
            return main != null && main.isActiveAndEnabled && !main._loadingGameplay ? main : null;
        }

        public override bool IsActive() => Main() != null;

        public override string ScreenName
        {
            get
            {
                var main = Main();
                if (main == null) return null;
                var title = GameUi.Text(main._title._title);
                return GameUi.Shown(main._title._counter) != null ? title + ", " + Counter(main) : title;
            }
        }

        private static string Counter(BanisherUI_Main main)
            => Loc.T("kings.progress", new { current = main._banisherStacks - main._kingsSelected, max = main._banisherStacks });

        public override void Build(GraphBuilder b)
        {
            var main = Main();
            if (main == null) return;
            var cards = main._kingsHolder._cards;
            b.BeginStop("kings");
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null) continue;
                var node = GraphNodes.ChoiceOption(() => card.king.name, () => main._selectedKings.Contains(card),
                    () =>
                    {
                        GameUi.Press(card);
                        if (GameUi.Shown(main._title._counter) != null && main._kingsSelected < main._banisherStacks)
                            Tts.Speak(Counter(main));
                    },
                    GraphNodes.Position(i + 1, cards.Count));
                node.OnFocus = () => GameUi.Highlight(card.gameObject);
                node.WithLook(() => NineKingsAccess.Looks.Looks.King(card.king, "card"));
                b.AddItem(GameUi.Id(card, P), node);
            }
            if (GameUi.Shown(main._resetBtn) != null)
                b.BeginStop("reset").AddItem(GameUi.Id(main._resetBtn, P),
                    GameUi.ButtonNode(main._resetBtn, () => LocalizationManager.GetTermTranslation("Text_Reset")));
        }
    }
}
