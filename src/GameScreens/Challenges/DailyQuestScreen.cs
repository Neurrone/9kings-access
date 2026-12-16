using System.Collections.Generic;
using Challenges;
using I2.Loc;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Challenges
{
    /// <summary>
    /// The daily quest's page (ChallengeUI_DailyShowcase), named by its title ("Daily Mayhem"). Stops,
    /// focus starting on Play as in the game: Play (off while the day's quest can't be made) and Close;
    /// the page: the king (the Joker), the day's story and the time until the next one; the deck's
    /// cards, where focus shows the card's description as selecting it does and Space opens its page;
    /// the starting decrees, read with their descriptions; and the enemy kings, whose faces the page
    /// shows, by name. Escape closes the page, as the game's does.
    /// </summary>
    public sealed class DailyQuestScreen : PanelScreen<ChallengeUI_DailyShowcase>
    {
        private const string P = "daily";
        private static readonly GameUi.ChildrenLookup<UnityEngine.UI.Image> _faces = new GameUi.ChildrenLookup<UnityEngine.UI.Image>();

        public override string Key => "game.quests.daily";

        protected override ChallengeUI_DailyShowcase Find()
            => ChallengeScreens.Ui() != null ? ChallengeUI.DailyShowcase : null;

        protected override Button BackButton(ChallengeUI_DailyShowcase panel) => panel.m_CloseButton;

        public override string ScreenName
        {
            get
            {
                var panel = Panel();
                return panel != null ? GameUi.Text(panel.m_ChallengeNameText) : null;
            }
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;

            b.BeginStop("buttons");
            var play = panel.m_PlayButton;
            b.AddItem(GameUi.Id(play, P), GameUi.ButtonNode(play, enabled: () => play.IsInteractable()));
            b.AddItem(GameUi.Id(panel.m_CloseButton, P), GameUi.ButtonNode(panel.m_CloseButton,
                () => GameUi.Label(panel.m_CloseButton) ?? Loc.T("action.close")));
            b.SetStart(GameUi.Id(play, P));

            b.BeginStop("quest");
            b.AddItem(ControlId.Structural(P + ":king"), GraphNodes.Text(() => GameUi.Text(panel.m_KingNameText)));
            b.AddItem(ControlId.Structural(P + ":story"), GraphNodes.Text(() => GameUi.Text(panel.m_DescriptionText)));
            b.AddItem(ControlId.Structural(P + ":timer"), GraphNodes.Text(
                () => Loc.T("quest.daily_timer", new { time = GameUi.Text(panel.m_DailyResetTimerText) })));

            var cards = new List<Cards.CardPreview>();
            foreach (var card in panel.m_DeckCards)
                if (card != null && card.gameObject.activeInHierarchy && card.Card != null) cards.Add(card);
            if (cards.Count > 0)
            {
                b.BeginStop("cards").PushContext(Loc.T("kings.cards"));
                for (int i = 0; i < cards.Count; i++)
                {
                    var card = cards[i];
                    b.AddItem(GameUi.Id(card, P), GameUi.ItemNode(() => card.Card.ItemName,
                        highlight: () => GameUi.Highlight(card.gameObject),
                        details: () => CardReader.OpenCard(card.Card),
                        state: () => LocalizationManager.GetTermTranslation(card.Card.GetTypeLocalizationKey()),
                        tooltip: () => TextUtil.StripRichText(card.Card.GetDescription()),
                        position: GraphNodes.Position(i + 1, cards.Count),
                        look: () => NineKingsAccess.Looks.Looks.Card(card.Card)));
                }
                b.PopContext();
            }

            var decrees = new List<ChallengeUI_ItemDescriptionHover>();
            foreach (var image in panel.m_InitialDecrees)
            {
                if (image == null || !image.gameObject.activeInHierarchy) continue;
                var hover = image.GetComponent<ChallengeUI_ItemDescriptionHover>();
                if (hover != null && hover.m_Policy != null) decrees.Add(hover);
            }
            if (decrees.Count > 0)
            {
                b.BeginStop("decrees").PushContext(LocalizationManager.GetTermTranslation("UI_Decrees"));
                for (int i = 0; i < decrees.Count; i++)
                {
                    var hover = decrees[i];
                    b.AddItem(GameUi.Id(hover, P), GameUi.ItemNode(() => hover.m_Policy != null ? hover.m_Policy.ItemName : null,
                        highlight: () => GameUi.Highlight(hover.gameObject),
                        details: () =>
                        {
                            var policy = hover.m_Policy;
                            if (policy == null) return;
                            var result = policy.GetDescriptionResult();
                            DetailsScreen.Open(policy.ItemName, TextUtil.StripRichText(result.Description), CardReader.Mentions(result));
                        },
                        tooltip: () => hover.m_Policy != null ? TextUtil.StripRichText(hover.m_Policy.GetDescription()) : null,
                        position: GraphNodes.Position(i + 1, decrees.Count),
                        look: () => NineKingsAccess.Looks.Looks.Decree(hover.m_Policy)));
                }
                b.PopContext();
            }

            var enemies = ChallengeScreens.KingsShown(panel.m_EnemyFacesHolder, _faces);
            if (enemies.Count > 0)
            {
                b.BeginStop("enemies").PushContext(LocalizationManager.GetTermTranslation("Text_Enemies"));
                for (int i = 0; i < enemies.Count; i++)
                {
                    var king = enemies[i];
                    b.AddItem(ControlId.Structural(P + ":enemy:" + i), GraphNodes.Text(() => king.name)
                        .WithLook(() => NineKingsAccess.Looks.Looks.King(king, "face")));
                }
                b.PopContext();
            }
        }
    }
}
