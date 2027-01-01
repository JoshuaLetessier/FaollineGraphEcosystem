#if GRAPHLOCALIZATION_UNITY_LOCALIZATION
using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityLocalizationSettings = UnityEngine.Localization.Settings.LocalizationSettings;

namespace Faolline.GraphLocalization.Unity
{
    /// <summary>Reads String Table Collections through Unity Localization's string database.</summary>
    internal sealed class UnityStringTableReader : IStringTableReader
    {
        public bool TryRead(string collection, string key, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(collection)) return false;
            try
            {
                var db = UnityLocalizationSettings.StringDatabase;
                return db != null && TryRead(db, UnityLocalizationSettings.AvailableLocales?.Locales, IsConverted(db),
                    collection, key, out value);
            }
            catch
            {
                value = null;
                return false;
            }
        }

        /// <param name="converted">
        /// True when Unity 6.7 converted the project to its built-in localization: a table then lists only the keys
        /// filled in its own locale, so a key absent from the selected locale's table may still exist in another one.
        /// Otherwise that absence settles it, and probing a collection never loads the other languages.
        /// </param>
        internal static bool TryRead(LocalizedStringDatabase db, IList<Locale> locales, bool converted,
            string collection, string key, out string value)
        {
            value = null;
            var table = db.GetTableAsync(collection).WaitForCompletion();
            var shared = table != null ? table.SharedData : null;
            bool defined = shared != null && shared.GetEntry(key) != null;
            if (!defined && !converted) return false;

            if (defined)
            {
                var selected = table.GetEntry(key)?.GetLocalizedString();
                if (!string.IsNullOrEmpty(selected)) { value = selected; return true; }
            }

            // Graceful fallback: any locale with a non-empty value (typically the source text).
            if (locales != null)
            {
                foreach (var locale in locales)
                {
                    if (locale == null) continue;
                    var localeTable = db.GetTableAsync(collection, locale).WaitForCompletion();
                    if (localeTable == null || localeTable.SharedData == null) continue;
                    if (localeTable.SharedData.GetEntry(key) == null) continue;
                    defined = true;
                    var localeValue = localeTable.GetEntry(key)?.GetLocalizedString();
                    if (!string.IsNullOrEmpty(localeValue)) { value = localeValue; return true; }
                }
            }

            if (defined) value = string.Empty; // key exists but untranslated everywhere
            return defined;
        }

        private static bool IsConverted(LocalizedStringDatabase db)
        {
#if GRAPHLOCALIZATION_UNITY_LOCALIZATION_2 && GRAPHLOCALIZATION_BUILTIN_LOCALIZATION
            return db is UnityEngine.Localization.Upgrade.UpgradedStringDatabase;
#else
            return false;
#endif
        }
    }
}
#endif
