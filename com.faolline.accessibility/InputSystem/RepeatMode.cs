namespace Faolline.Accessibility
{
    /// <summary>How a command the game has pressed many times is operated, the player's choice.</summary>
    public enum RepeatMode
    {
        /// <summary>As authored: each press counts once.</summary>
        Authored,
        /// <summary>Kept down, presses are counted at the rate the game declared.</summary>
        Hold,
        /// <summary>One press does the whole action.</summary>
        Press
    }
}
