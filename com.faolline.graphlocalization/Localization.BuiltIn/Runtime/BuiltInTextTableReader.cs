using System;
using Faolline.GraphLogging;
using Unity.Localization;
using UnityLocalizationSettings = Unity.Localization.LocalizationSettings;

namespace Faolline.GraphLocalization.BuiltIn
{
    /// <summary>Reads text collections through Unity's built-in localization.</summary>
    internal sealed class BuiltInTextTableReader : IStringTableReader
    {
        public bool TryRead(string collection, string key, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(collection)) return false;
            try { return TryRead(UnityLocalizationSettings.Instance, collection, key, out value); }
            catch (Exception e)
            {
                BuiltInReadFailure.Report(e);
                value = null;
                return false;
            }
        }

        private static bool TryRead(UnityLocalizationSettings settings, string collection, string key, out string value)
        {
            value = null;
            if (settings == null) return false;
            var db = settings.Database;

            // Every locale's table knows every key of the collection, so one table settles a miss and probing a
            // collection never loads the other languages.
            var table = db.GetTable(collection);
            bool defined = Defines(table, key);
            if (table != null && !defined) return false;

            if (defined)
            {
                value = db.GetLocalizedString(collection, key); // the selected locale, then its own fallbacks
                if (!string.IsNullOrEmpty(value)) return true;
            }

            // Graceful fallback: any locale with a non-empty value (typically the source text).
            foreach (var locale in settings.AvailableLocales)
            {
                if (locale == null || !Defines(db.GetTable(collection, locale), key)) continue;
                defined = true;
                value = db.GetLocalizedString(collection, key, locale, null, false);
                if (!string.IsNullOrEmpty(value)) return true;
            }

            value = defined ? string.Empty : null; // empty: the key exists but is untranslated everywhere
            return defined;
        }

        internal static bool Defines(ResourceTable table, string key)
            => table != null && table.SharedData != null && table.SharedData.GetEntry(key) != null;
    }
}
