namespace NineKingsAccess.Input
{
    /// <summary>
    /// The input layer an action belongs to. Screens declare which categories they use
    /// (<see cref="NineKingsAccess.Screens.Screen.InputCategories"/>, in priority order). Each frame the
    /// live categories are every active screen's declarations, walked focus-first, plus
    /// <see cref="Global"/>, which is always on. An identical chord bound in two live categories resolves
    /// to the higher-priority one (shadowing), so the same keys can mean different things on different
    /// screens. Conflict prevention only applies WITHIN a category (the rebind capture steals). Game
    /// categories are added here as the screens that need them are written.
    /// </summary>
    public enum InputCategory
    {
        /// <summary>Always live, even when focus mode is off (focus toggle, mod menu).</summary>
        Global,
        /// <summary>Screen/menu navigation — live when the focused screen declares it.</summary>
        UI,
        /// <summary>A battle on the kingdom screen: choosing targets for the base attack and firing it.
        /// Listed before UI, so its keys win over UI's where they share one (Backslash).</summary>
        Battle,
        /// <summary>The kingdom screen's own keys: the speed controls (Backquote, 1 to 4) and the jumps
        /// to its stops (H hand, P Pit, S status, T timeline).</summary>
        Kingdom,
        /// <summary>The perks screens: H jumps to the perks in hand.</summary>
        Perks,
    }
}
