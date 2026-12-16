using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cards;
using Core.Itens;
using Core.UI;
using I2.Loc;
using KingManagement;
using NineKingsAccess.Screens;

namespace NineKingsAccess.GameScreens
{
    /// <summary>
    /// Reading cards in the details reader: a card's own page, and the cards a game text mentions
    /// (the game marks them as TextMeshPro links it resolves through ICardMentionDescriptionResult).
    /// </summary>
    public static class CardReader
    {
        private static readonly Regex LinkTag = new Regex(@"<link=""([^""]*)"">(.*?)</link>", RegexOptions.Singleline);

        /// <summary>A card's page: its name, then what the card face shows in words: its type, the king
        /// whose frame it wears, and its description; then the stats of the card popup beside it, when
        /// the game shows one.</summary>
        public static void OpenCard(CardSo card, CardPopup popup = null)
        {
            if (card == null) return;
            var lines = new List<string>();
            var type = LocalizationManager.GetTermTranslation(card.GetTypeLocalizationKey());
            if (!string.IsNullOrWhiteSpace(type)) lines.Add(type);
            var king = KingManager.kings?.GetEntry(card.Owner)?.King;
            if (king != null && !string.IsNullOrWhiteSpace(king.name)) lines.Add(king.name);
            lines.Add(card.GetDescription());
            if (popup != null) lines.AddRange(PopupStats(popup));
            DetailsScreen.Open(card.ItemName, string.Join("\n", lines));
        }

        /// <summary>The stats a card popup shows, each as an icon and a number, worded with the game's
        /// own stat labels (the plot popup's "Health: {VAR1}" and the like). Unit count has no game
        /// label.</summary>
        public static List<string> PopupStats(CardPopup popup)
        {
            var lines = new List<string>();
            if (popup == null || !popup.m_StatsVerticalLayoutHolder.gameObject.activeSelf) return lines;
            if (popup.m_TroopCountStatHolder.gameObject.activeSelf)
                lines.Add(Loc.T("card.units", new { value = TextUtil.StripRichText(popup.m_TroopCountStatText.text) }));
            Stat(lines, popup.m_HealthStatHolder, popup.m_HealthStatText, "TerrainPopup_Health");
            Stat(lines, popup.m_StrengthStatHolder, popup.m_StrengthStatText, "TerrainPopup_Strength");
            Stat(lines, popup.m_AttackSpeedStatHolder, popup.m_AttackSpeedStatText, "TerrainPopup_AtkSpeed");
            Stat(lines, popup.m_SecondaryAttackSpeedStatHolder, popup.m_SecondaryAttackSpeedStatText, "TerrainPopup_Summon");
            Stat(lines, popup.m_CriticalChanceStatHolder, popup.m_CriticalChanceStatText, "TerrainPopup_CritChance");
            Stat(lines, popup.m_MoveSpeedStatHolder, popup.m_MoveSpeedStatText, "TerrainPopup_MoveSpeed");
            Stat(lines, popup.m_ProjectileCountStatHolder, popup.m_ProjectileCountStatText, "TerrainPopup_Projectiles");
            Stat(lines, popup.m_EffectStacksStatHolder, popup.m_EffectStacksStatText, "TerrainPopup_EffectStacks");
            Stat(lines, popup.m_StunStatHolder, popup.m_StunStatText, "TerrainPopup_Stun");
            return lines;
        }

        private static void Stat(List<string> lines, UnityEngine.RectTransform holder, TMPro.TMP_Text text, string term)
        {
            if (holder == null || !holder.gameObject.activeSelf || text == null) return;
            lines.Add(LocalizationManager.GetTermTranslation(term).Replace("{VAR1}", TextUtil.StripRichText(text.text)));
        }

#if IL2CPP
        // IL2CPP: the interface's Description getter was stripped from the build, and an interop class
        // does not implement its interfaces, so each result type the mod reads gets its own overload.
        public static List<DetailsScreen.Link> Mentions(Policies.PolicyDescriptionResult result)
            => result == null ? new List<DetailsScreen.Link>() : Mentions(result.Description, id => result.TryGetMentionedCard(id, out var c) ? c : null);

        public static List<DetailsScreen.Link> Mentions(Achievements.AchievementDescriptionResult result)
            => result == null ? new List<DetailsScreen.Link>() : Mentions(result.Description, id => result.TryGetMentionedCard(id, out var c) ? c : null);
#else
        /// <summary>The cards a described text mentions, in order, each once, as links to their pages.</summary>
        public static List<DetailsScreen.Link> Mentions(ICardMentionDescriptionResult result)
            => result == null ? new List<DetailsScreen.Link>() : Mentions(result.Description, id => result.TryGetMentionedCard(id, out var c) ? c : null);
#endif

        private static List<DetailsScreen.Link> Mentions(string description, System.Func<string, CardSo> mentioned)
        {
            var links = new List<DetailsScreen.Link>();
            if (string.IsNullOrEmpty(description)) return links;
            var seen = new HashSet<CardSo>();
            foreach (Match m in LinkTag.Matches(description))
            {
                var card = mentioned(m.Groups[1].Value);
                if (card == null || !seen.Add(card)) continue;
                var c = card;
                links.Add(new DetailsScreen.Link { Label = c.ItemName, Open = () => OpenCard(c) });
            }
            return links;
        }
    }
}
