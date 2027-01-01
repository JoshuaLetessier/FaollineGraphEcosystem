namespace Faolline.Accessibility.Editor
{
    /// <summary>What the audit can say of a text's contrast.</summary>
    internal enum ContrastVerdict
    {
        /// <summary>Enough over anything.</summary>
        Passes,

        /// <summary>Not enough over anything.</summary>
        TooLow,

        /// <summary>It depends on what is behind the interface.</summary>
        ToCheck
    }
}
