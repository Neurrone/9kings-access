using IntroductionVideo;
using NineKingsAccess.UI.Graph;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NineKingsAccess.GameScreens.FrontEnd
{
    /// <summary>
    /// The intro video played at launch, described as it plays: each line of the description is spoken
    /// when the video's own clock (VideoPlayer.time, from its first frame) reaches it, queued behind the
    /// line before. The game skips the video on any key (SkipIntroductionVideo reads
    /// Core.Input.AnyKeyDown, which focus mode lets through on this screen); its skip prompt is not
    /// read. The screen has no name and nothing to move to.
    /// </summary>
    public sealed class IntroVideoScreen : NineKingsAccess.Screens.Screen
    {
        private const string SceneName = "IntroductionVideo";

        // When each line of the description is due, in seconds of the video; the lines are
        // intro.describe.1 onward.
        private static readonly double[] Cues = { 0, 1.2, 5.5, 7.6, 9.7, 11.8, 13.8, 16.8, 20.4, 23.0, 24.8, 28.0 };

        // The intro scene's skip component, looked up once per scene change instead of every frame.
        private int _sceneHandle = -1;
        private SkipIntroductionVideo _skip;
        private int _next;

        public override string Key => "game.intro_video";
        public override bool GameReadsAnyKey => true;

        public override bool IsActive()
        {
            var skip = Skip();
            return skip != null && !skip._skipVideo;
        }

        private SkipIntroductionVideo Skip()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.handle != _sceneHandle)
            {
                _sceneHandle = scene.handle;
                _next = 0;
                _skip = scene.name == SceneName
                    ? Object.FindFirstObjectByType<SkipIntroductionVideo>(FindObjectsInactive.Exclude) : null;
            }
            return _skip != null && _skip.isActiveAndEnabled ? _skip : null;
        }

        public override void OnUpdate()
        {
            var skip = Skip();
            var player = skip != null && skip._manager != null ? skip._manager._videoPlayer : null;
            if (player == null || !player.isPlaying) return;
            while (_next < Cues.Length && player.time >= Cues[_next])
            {
                _next++;
                Tts.Speak(Loc.T("intro.describe." + _next));
            }
        }
    }
}
