using System;

namespace Faolline.GraphLocalization.Unity.Editor
{
    /// <summary>
    /// Unity 6.7 can convert a project's String/Asset Tables to its built-in localization (the "Upgrade to Built-in
    /// Localization" wizard). The game then reads the converted Resource Tables, and the old collections this package
    /// writes to are no longer read — so writing to them, or comparing graphs with them, has to stop.
    /// </summary>
    public static class UnityLocalizationConversion
    {
        private const string Notice =
            "Unity's localization tables were converted to the built-in Resource Tables (Unity 6.7), which this package " +
            "does not write to. Nothing was changed. The converted texts keep working in the game, but new or edited " +
            "graph texts must be added to the Resource Tables by hand. To use the automatic build again, restore the " +
            "project as it was before the conversion, from version control.";

        /// <summary>Whether this project was converted. Replaced by tests.</summary>
        internal static Func<bool> IsConverted = DetectConversion;

        /// <summary>
        /// Why the tables must not be written or compared, or null when the project was not converted. Called via
        /// reflection by the builder core.
        /// </summary>
        public static string GetNotice() => IsConverted() ? Notice : null;

        internal static bool DetectConversion()
        {
#if GRAPHLOCALIZATION_UNITY_LOCALIZATION_2 && GRAPHLOCALIZATION_BUILTIN_LOCALIZATION
            return UnityEditor.Localization.Upgrade.UpgradeState.HasUpgraded;
#else
            return false;
#endif
        }
    }
}
