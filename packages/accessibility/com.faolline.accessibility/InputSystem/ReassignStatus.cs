namespace Faolline.Accessibility
{
    /// <summary>What became of a reassignment.</summary>
    public enum ReassignStatus
    {
        /// <summary>The key was applied.</summary>
        Assigned,
        /// <summary>Another command uses the key: nothing changed.</summary>
        Conflict,
        /// <summary>An essential command would have been left without a key: nothing changed.</summary>
        EssentialWouldBeLost,
        /// <summary>The player cancelled: nothing changed.</summary>
        Cancelled
    }
}
