using NineKingsAccess.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens
{
    /// <summary>
    /// A screen over one game panel: active while the panel is on screen, and Escape presses the
    /// panel's back button, as the game's own back does (UIFocusSimple, Core.Input.Back). Subclasses say
    /// how to find the panel and which button is its back.
    /// </summary>
    public abstract class PanelScreen<TPanel> : NineKingsAccess.Screens.Screen where TPanel : Component
    {
        /// <summary>The panel, shown or not; null before it exists.</summary>
        protected abstract TPanel Find();

        /// <summary>The panel while it is on screen, else null.</summary>
        protected TPanel Panel() => GameUi.Shown(Find());

        /// <summary>The button Escape presses. Null: Escape does nothing here, as in the game.</summary>
        protected virtual Button BackButton(TPanel panel) => null;

        public override int Layer => Layers.Panel;

        public override bool IsActive() => Panel() != null;

        public override bool OnBack()
        {
            var panel = Panel();
            var back = panel != null ? BackButton(panel) : null;
            if (back == null) return false;
            GameUi.Press(back);
            return true;
        }
    }
}
