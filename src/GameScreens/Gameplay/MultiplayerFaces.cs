using System.Collections.Generic;
using Core;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// The multiplayer panel beside the kingdom (GameplayUI_MultiplayerScreen): a face for each of the
    /// other players' kings, top to bottom as the game lists them, each with the player's name, their
    /// king, the year they reached, their lives, and whether the player has been defeated or is at war
    /// with you. Choosing a face shows that player's kingdom, as clicking it does (the game's own
    /// gamepad press, GameplayUI_UserFace.ControllerInteract); while one is shown the panel names it
    /// ("X's Kingdom") and offers Back, which returns to your own. During the final wave the panel shows
    /// the units killed. A player's defeat is spoken when their face goes dark.
    ///
    /// The faces' emoji are reactions the game plays by itself; nobody acts on them, so they aren't read.
    /// </summary>
    internal static class MultiplayerFaces
    {
        private const string P = "mpfaces";
        private static readonly Dictionary<GameplayUI_UserFace, bool> Alive = new Dictionary<GameplayUI_UserFace, bool>();

        /// <summary>The panel while the game shows it in a multiplayer run, else null.</summary>
        public static GameplayUI_MultiplayerScreen Panel()
        {
            if (GameplayUI.Instance == null || Wave.Data == null || !Wave.Data.IsMultiplayer) return null;
            var panel = GameplayUI.MultiplayerScreen;
            return panel != null && panel.IsActive() ? panel : null;
        }

        /// <summary>Another player's kingdom is shown in place of yours.</summary>
        public static bool Previewing(GameplayUI_MultiplayerScreen panel)
            => panel != null && panel.m_EnemyKingdomUI != null && panel.m_EnemyKingdomUI.alpha > 0f;

        public static void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            var faces = new List<GameplayUI_UserFace>();
            foreach (var face in panel.m_Faces)
                if (face != null && face.gameObject.activeInHierarchy) faces.Add(face);
            bool kills = panel.m_FinalWaveKillsHolder != null && panel.m_FinalWaveKillsHolder.alpha > 0f;
            bool previewing = Previewing(panel);
            if (faces.Count == 0 && !kills && !previewing) return;

            b.BeginStop("multiplayer").PushContext(LocalizationManager.GetTermTranslation("UI_Kings"));
            if (previewing)
            {
                b.AddItem(ControlId.Structural(P + ":kingdom"), GraphNodes.Text(() => GameUi.Text(panel.m_EnemyKingdomNameText)));
                if (GameUi.Shown(panel.m_BackBtn) != null)
                    b.AddItem(GameUi.Id(panel.m_BackBtn, P), GameUi.ButtonNode(panel.m_BackBtn));
            }
            for (int i = 0; i < faces.Count; i++)
            {
                var face = faces[i];
                b.AddItem(GameUi.Id(face, P), GameUi.ItemNode(() => GameUi.Text(face.m_NicknameText),
                    highlight: () => GameUi.Highlight(face.gameObject),
                    activate: () => Click(face),
                    state: () => FaceState(face),
                    position: GraphNodes.Position(i + 1, faces.Count),
                    look: () => NineKingsAccess.Looks.Looks.Face(face.m_HeadSprite?.sprite, face.m_EyesSprite?.sprite,
                        face.m_MouthSprite?.sprite, face.m_BackgroundSprite?.sprite))
                    .With(GraphNodes.SelectedPart(() => face.m_IsPreviewSelected)));
            }
            if (kills)
                b.AddItem(ControlId.Structural(P + ":kills"), GraphNodes.Text(
                    () => LocalizationManager.GetTermTranslation("Stats_Killed"))
                    .With(new NodeAnnouncement(() => GameUi.Text(panel.m_TotalFinalWaveKillsText), kind: AnnouncementKinds.Value)));
            b.PopContext();
        }

        // Choosing a face the way a gamepad does: select it, then its own interact.
        private static void Click(GameplayUI_UserFace face)
        {
            GameUi.Highlight(face.gameObject);
            face.ControllerInteract();
        }

        // "King of Greed, YEAR 7, 3 lives, War" or "..., defeated".
        private static string FaceState(GameplayUI_UserFace face)
        {
            var parts = new List<string>();
            if (face.m_King != null) parts.Add(face.m_King.name);
            var run = face.m_RunData;
            if (run != null)
            {
                parts.Add(LocalizationManager.GetTermTranslation("GameplayUI_YearShowcase").Replace("{VAR1}", run.yearPlayed.ToString()));
                if (face.m_IsAlive) parts.Add(Loc.T("mprun.lives", new { count = run.currentHP }));
            }
            if (!face.m_IsAlive) parts.Add(Loc.T("mprun.defeated"));
            else if (face.m_BattleIndicatorHolder != null && face.m_BattleIndicatorHolder.activeSelf)
                parts.Add(LocalizationManager.GetTermTranslation("UI_War"));
            return string.Join(", ", parts);
        }

        /// <summary>Escape while another player's kingdom is shown: Back, as the panel's own button does.
        /// False when there is nothing to go back from.</summary>
        public static bool OnBack()
        {
            var panel = Panel();
            if (!Previewing(panel) || GameUi.Shown(panel.m_BackBtn) == null) return false;
            GameUi.Press(panel.m_BackBtn);
            return true;
        }

        /// <summary>Speaks a player's defeat, in the game's words, when their face goes dark.</summary>
        public static void Tick()
        {
            var panel = Panel();
            if (panel == null)
            {
                Alive.Clear();
                return;
            }
            foreach (var face in panel.m_Faces)
            {
                if (face == null) continue;
                bool alive = face.m_IsAlive;
                bool was;
                if (Alive.TryGetValue(face, out was) && was && !alive) Tts.Speak(DefeatText(face));
                Alive[face] = alive;
            }
        }

        private static string DefeatText(GameplayUI_UserFace face)
        {
            var text = LocalizationManager.GetTermTranslation("FinalWavePostUI_SuddenDeathDefeat")
                .Replace("{KING}", GameUi.Text(face.m_NicknameText));
            if (face.m_King != null) text = face.m_King.ProcessStringProperties(text);
            return TextUtil.StripRichText(text);
        }

        public static void Reset() => Alive.Clear();
    }
}
