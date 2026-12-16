using System.Collections.Generic;
using Challenges;
using Core.Entities;
using I2.Loc;
using KingManagement;
using NineKingsAccess.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Challenges
{
    /// <summary>The screens of quest mode (the Challenges scene, ChallengeUI): the quest map, a quest's
    /// page, the daily quest's page, the difficulty, and the screens shown after all quests are beaten.</summary>
    public static class ChallengeScreens
    {
        public static void Register()
        {
            ScreenManager.Register(new QuestMapScreen());
            ScreenManager.Register(new QuestShowcaseScreen());
            ScreenManager.Register(new DailyQuestScreen());
            ScreenManager.Register(new QuestDifficultyScreen());
            ScreenManager.Register(new QuestCompletionScreen());
            ScreenManager.Register(new TextPanelScreen<ChallengeUI_QuestCompletionSummaryScreen>("game.quests.summary",
                () => Ui() != null ? ChallengeUI.QuestCompletionSummaryScreen : null, panel => null));
        }

        /// <summary>The quest mode controller while its scene is loaded and on, else null.</summary>
        internal static ChallengeUI Ui()
        {
            var ui = ChallengeUI.Instance;
            return ui != null && ui.isActiveAndEnabled ? ui : null;
        }

        /// <summary>A quest difficulty in the game's words, as its button names it.</summary>
        internal static string DifficultyName(ChallengeDifficulty difficulty)
        {
            switch (difficulty)
            {
                case ChallengeDifficulty.Easy: return LocalizationManager.GetTermTranslation("Difficulty_Knight");
                case ChallengeDifficulty.Hardcore: return LocalizationManager.GetTermTranslation("WaveType_EndlessVictory");
                default: return LocalizationManager.GetTermTranslation("Difficulty_King");
            }
        }

        /// <summary>The king a face image shows (the enemy faces on a quest's page carry only the king's
        /// face sprite), or null.</summary>
        internal static KingSo KingByFace(Sprite face)
        {
            if (face == null || KingManager.kings == null) return null;
            foreach (var entry in KingManager.kings.GroupArray)
                if (entry != null && entry.King != null && entry.King.Face == face) return entry.King;
            return null;
        }

        /// <summary>The kings whose faces show under a holder, in on-screen order, found through the
        /// calling screen's own lookup.</summary>
        internal static List<KingSo> KingsShown(Transform holder, GameUi.ChildrenLookup<Image> faces)
        {
            var names = new List<KingSo>();
            if (holder == null) return names;
            foreach (var image in faces.Shown(holder))
            {
                if (image.transform == holder) continue;
                var king = KingByFace(image.sprite);
                if (king != null) names.Add(king);
            }
            return names;
        }

        /// <summary>A text's lines, rich text removed, with the "- " the game puts before each condition
        /// dropped.</summary>
        internal static List<string> Lines(string text)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(text)) return lines;
            foreach (var part in text.Split('\n'))
            {
                var line = TextUtil.StripRichText(part).Trim();
                if (line.StartsWith("- ")) line = line.Substring(2);
                if (!string.IsNullOrWhiteSpace(line)) lines.Add(line);
            }
            return lines;
        }
    }
}
