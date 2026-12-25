namespace Faolline.Accessibility
{
    /// <summary>How a command the game holds down is operated, the player's choice.</summary>
    public enum HoldMode
    {
        /// <summary>As authored.</summary>
        Hold,
        /// <summary>One press switches it on, the next one off.</summary>
        Toggle,
        /// <summary>One press does it: for "hold to confirm".</summary>
        Press
    }
}
