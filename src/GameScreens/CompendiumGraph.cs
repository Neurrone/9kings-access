using System;
using System.Collections.Generic;
using Cards;
using Compendium;
using Core.Entities;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens
{
    /// <summary>
    /// The graph over a compendium panel. The main menu's (MainMenuUI_Compendium) and the in-game one
    /// (GameplayUI_Compendium) are separate classes with the same parts, so each screen hands over a
    /// <see cref="View"/> of its panel. First stop: the kings, as a choice; focusing a king selects its
    /// face, which shows its cards as in the game, and the kings the game greys out are disabled.
    /// Second stop: the picked king's cards. Enter or Space on a card previews it the way selecting it
    /// does, then opens its page with the stats the preview shows. Cards the game keeps hidden read as
    /// hidden. The Back button is the third stop.
    /// </summary>
    public static class CompendiumGraph
    {
        /// <summary>The parts of a compendium panel the graph reads and drives.</summary>
        public sealed class View
        {
            public List<CompendiumFace> Faces;
            public Func<KingSo> SelectedKing;
            public TMP_Text KingTitle;
            public List<CompendiumMiniCard> Cards;
            public Action<CompendiumMiniCard> Preview;
            public CardPopup Popup;
            public Button Back;
        }

        public static void Build(GraphBuilder b, View view)
        {
            if (view.Faces == null) return;

            b.BeginStop("kings");
            for (int i = 0; i < view.Faces.Count; i++)
            {
                var face = view.Faces[i];
                if (face == null) continue;
                var node = GraphNodes.ChoiceOption(() => face.king.King.name,
                    () => view.SelectedKing() == face.king.King,
                    () => GameUi.Press(face._button),
                    position: GraphNodes.Position(i + 1, view.Faces.Count))
                    .With(GraphNodes.DisabledPart(() => face._button.IsInteractable()))
                    .WithLook(() => NineKingsAccess.Looks.Looks.King(face.king.King, "face"));
                // Selecting a face in the game shows that king's cards.
                node.OnFocus = () => GameUi.Highlight(face.gameObject);
                b.AddItem(GameUi.Id(face, "compendium"), node);
            }

            b.BeginStop("cards").PushContext(GameUi.Text(view.KingTitle), Loc.T("role.list"));
            var cards = view.Cards;
            for (int i = 0; i < cards.Count; i++)
            {
                var mini = cards[i];
                if (mini == null) continue;
                // Selecting a card in the game previews it large, with its stats.
                b.AddItem(GameUi.Id(mini, "compendium"), GameUi.ItemNode(
                    () => mini.m_IsHidden ? Loc.T("card.hidden") : mini.card.ItemName,
                    highlight: () => GameUi.Highlight(mini.Selectable.gameObject),
                    details: () => OpenCard(view, mini),
                    position: GraphNodes.Position(i + 1, cards.Count),
                    look: () => mini.m_IsHidden ? null : NineKingsAccess.Looks.Looks.Card(mini.card)));
            }
            b.PopContext();

            if (view.Back != null)
                b.BeginStop("back").AddItem(GameUi.Id(view.Back, "compendium"), GameUi.ButtonNode(view.Back));
        }

        private static void OpenCard(View view, CompendiumMiniCard mini)
        {
            if (!mini.CanShowPreview())
            {
                Tts.Speak(Loc.T("nav.no_details"), interrupt: true);
                return;
            }
            view.Preview(mini);
            CardReader.OpenCard(mini.card, view.Popup);
        }
    }
}
