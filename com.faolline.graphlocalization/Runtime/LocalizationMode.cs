namespace Faolline.GraphLocalization
{
    /// <summary>Selects the project-wide localization backend.</summary>
    public enum LocalizationMode
    {
        /// <summary>CSV table (default, no external dependency).</summary>
        Csv = 0,

        /// <summary>Unity's localization: the one built into Unity 6.7, or the com.unity.localization package.</summary>
        UnityLocalization = 1,
    }
}
