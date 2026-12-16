#if GRAPHLOCALIZATION_UNITY_LOCALIZATION
using Faolline.GraphLogging;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityLocalizationSettings = UnityEngine.Localization.Settings.LocalizationSettings;

namespace Faolline.GraphLocalization.Unity
{
    /// <summary>Reads Asset Table Collections through Unity Localization's asset database.</summary>
    internal sealed class UnityAssetTableReader : IAssetTableReader
    {
        public bool TryRead<T>(string collection, string key, string locale, out T asset) where T : UnityEngine.Object
        {
            asset = null;
            if (string.IsNullOrEmpty(collection)) return false;
            try
            {
                var db = UnityLocalizationSettings.AssetDatabase;
                return db != null && TryRead(db, IsConverted(db), collection, key, out asset, Find(locale));
            }
            catch
            {
                asset = null;
                return false;
            }
        }

        /// <param name="converted">
        /// True when Unity 6.7 converted the project to its built-in localization: the asset is still served, but its
        /// table never is, so whether the key is defined can only be told from the asset itself.
        /// </param>
        internal static bool TryRead<T>(LocalizedAssetDatabase db, bool converted, string collection, string key,
            out T asset, Locale locale = null) where T : UnityEngine.Object
        {
            asset = null;
            if (!converted)
            {
                var table = db.GetTableAsync(collection, locale).WaitForCompletion() as AssetTable;
                var shared = table != null ? table.SharedData : null;
                if (shared == null || shared.GetEntry(key) == null) return false; // key not defined in this collection
            }

            asset = db.GetLocalizedAssetAsync<T>(collection, key, locale).WaitForCompletion();
            return !converted || asset != null;
        }

        private static Locale Find(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            var locale = UnityLocalizationSettings.AvailableLocales?.GetLocale(code);
            if (locale == null)
                Logging.WarningOnce("GraphLocalization.Playback", "voice-locale|" + code, $"The project has no locale " +
                    $"'{code}' (Project Settings ▸ Localization): its assets are read in the active language.");
            return locale;
        }

        private static bool IsConverted(LocalizedAssetDatabase db)
        {
#if GRAPHLOCALIZATION_UNITY_LOCALIZATION_2 && GRAPHLOCALIZATION_BUILTIN_LOCALIZATION
            return db is UnityEngine.Localization.Upgrade.UpgradedAssetDatabase;
#else
            return false;
#endif
        }
    }
}
#endif
