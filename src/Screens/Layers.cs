namespace NineKingsAccess.Screens
{
    /// <summary>Stack layers. When two screens are active at once, the higher layer is on top and has
    /// focus. Every screen uses one of these.</summary>
    public static class Layers
    {
        /// <summary>The screen a scene is built around: the intro video, the main menu, the in-game HUD.</summary>
        public const int Base = 0;

        /// <summary>A panel opened over the base: Options, the Compendium, Achievements, the pause menu.</summary>
        public const int Panel = 10;

        /// <summary>A panel opened from a panel: the pause menu's Options.</summary>
        public const int SubPanel = 20;

        /// <summary>A question that blocks everything under it: the yes/no confirmations.</summary>
        public const int Modal = 30;

        /// <summary>The mod menu launcher (Ctrl+M).</summary>
        public const int ModMenu = 35;

        /// <summary>The mod's settings browser, opened from the mod menu.</summary>
        public const int ModSettings = 39;
    }
}
