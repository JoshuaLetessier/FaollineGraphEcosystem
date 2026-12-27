namespace Faolline.Accessibility
{
    /// <summary>What the caption of a looping sound does.</summary>
    public enum CaptionLoop
    {
        /// <summary>Shown when the sound starts, then gone.</summary>
        Once,
        /// <summary>Shown again at an interval for as long as the sound plays.</summary>
        Repeat,
        /// <summary>Kept until the sound stops.</summary>
        Stay
    }
}
