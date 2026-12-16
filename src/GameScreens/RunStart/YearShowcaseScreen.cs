using Core;
using Core.Animations;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.RunStart
{
    /// <summary>
    /// The year showcase before a run (the YearShowcase scene, Core.Animations.Introduction): "THE YEAR
    /// IS 612", then "THESE ARE YOUR ENEMIES" over the enemy kings' cards, one of them the player's own
    /// king's rebellion. Nothing on it can be chosen, so all of it is read on arrival, and Tab goes to the
    /// lines to read them again. The game moves on by itself, or on any key (the first skips to the enemies, the
    /// second starts the run), so the game sees keys here.
    /// </summary>
    public sealed class YearShowcaseScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "yearshowcase";
        private static readonly GameUi.SceneLookup<Introduction> _intro = new GameUi.SceneLookup<Introduction>();

        public override string Key => "game.year_showcase";
        public override bool GameReadsAnyKey => true;

        // Everything is read on arrival, so no line is focused (and read again) until Tab.
        public override bool StartUnfocused => true;

        /// <summary>The showcase is up (the run's own scene may already be loaded under it).</summary>
        internal static bool Showing() => Intro() != null;

        private static Introduction Intro()
        {
            var intro = _intro.Get();
            return intro != null && intro.isActiveAndEnabled && !intro._isSceneLoading ? intro : null;
        }

        public override bool IsActive() => Intro() != null;

        public override string ScreenName
        {
            get
            {
                var intro = Intro();
                return intro != null ? GameUi.Text(intro._yearTxt) : null;
            }
        }

        public override void OnFocus()
        {
            base.OnFocus();
            var intro = Intro();
            if (intro == null) return;
            Tts.Speak(GameUi.Text(intro._enemiesTitle));
            foreach (var king in Wave.GetEnemyKings()) Tts.Speak(EnemyName(king));
            if (intro._clickToSkipText.gameObject.activeInHierarchy) Tts.Speak(GameUi.Text(intro._clickToSkipText));
        }

        // The player's own king shows as its rebellion card.
        private static string EnemyName(KingAffection king)
            => king == Wave.PlayerKing ? king.Scriptable.rebellionName : king.Scriptable.name;

        public override void Build(GraphBuilder b)
        {
            var intro = Intro();
            if (intro == null) return;
            b.BeginStop("enemies").PushContext(GameUi.Text(intro._enemiesTitle), Loc.T("role.list"));
            var kings = Wave.GetEnemyKings();
            for (int i = 0; i < kings.Length; i++)
            {
                var name = EnemyName(kings[i]);
                var look = NineKingsAccess.Looks.Looks.King(kings[i].Scriptable, kings[i] == Wave.PlayerKing ? "rebellion" : "card");
                b.AddItem(ControlId.Structural(P + ":" + i), GraphNodes.Text(() => name)
                    .With(GraphNodes.Position(i + 1, kings.Length)).WithLook(() => look));
            }
            b.PopContext();
            if (intro._clickToSkipText.gameObject.activeInHierarchy)
                b.BeginStop("skip").AddItem(ControlId.Structural(P + ":skip"),
                    GraphNodes.Text(() => GameUi.Text(intro._clickToSkipText)));
        }
    }
}
