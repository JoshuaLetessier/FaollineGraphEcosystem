namespace Faolline.GraphLocalization
{
    /// <summary>Which of Unity's two localization systems holds the tables (Mode = UnityLocalization).</summary>
    public enum UnityLocalizationBackend
    {
        /// <summary>String/Asset Tables of the <c>com.unity.localization</c> package.</summary>
        Package = 0,

        /// <summary>Resource Tables of the localization built into the Editor since Unity 6.7.</summary>
        BuiltIn = 1,
    }
}
