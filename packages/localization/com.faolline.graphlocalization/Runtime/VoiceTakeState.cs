namespace Faolline.GraphLocalization
{
    /// <summary>Where the recording of a line stands, in one language.</summary>
    public enum VoiceTakeState
    {
        /// <summary>No recording is being tracked.</summary>
        None = 0,
        /// <summary>Works in the game, but is not the final recording (placeholder, rough take).</summary>
        Provisional = 1,
        Final = 2,
        ToRedo = 3
    }
}
