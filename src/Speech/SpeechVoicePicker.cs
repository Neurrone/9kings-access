using NineKingsAccess.Settings;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.Speech
{
    /// <summary>
    /// The voice picker as it sits in a settings list: a dropdown ("Voice, combo box, &lt;current&gt;")
    /// whose activation opens the voice tree in its own window (<see cref="Screens.VoiceTreeScreen"/>).
    /// Returning from the tree with a new pick announces the live value.
    /// </summary>
    internal static class SpeechVoicePicker
    {
        /// <summary>Emit the dropdown if <paramref name="s"/> is a config's <c>voice</c> setting.</summary>
        public static bool TryEmit(GraphBuilder b, Setting s, SpeechConfig config, string prefix)
        {
            if (!(s is StringSetting vs) || vs.Key != "voice" || config == null) return false;
            b.AddItem(ControlId.Structural(prefix + "voice"),
                GraphNodes.Dropdown(
                    () => Loc.S("speech.voice", "Voice"),
                    () => config.VoiceLabel,
                    () => Screens.VoiceTreeScreen.Open(config, vs)));
            return true;
        }
    }
}
