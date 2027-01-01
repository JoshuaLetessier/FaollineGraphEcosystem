using System;
using Faolline.GraphLogging;
using Unity.Localization;
using UnityLocalizationSettings = Unity.Localization.LocalizationSettings;

namespace Faolline.GraphLocalization.BuiltIn
{
    /// <summary>Reads asset collections through Unity's built-in localization.</summary>
    internal sealed class BuiltInAssetTableReader : IAssetTableReader
    {
        public bool TryRead<T>(string collection, string key, string locale, out T asset) where T : UnityEngine.Object
        {
            asset = null;
            if (string.IsNullOrEmpty(collection)) return false;
            try
            {
                var settings = UnityLocalizationSettings.Instance;
                if (settings == null) return false;
                var target = Find(settings, locale);
                var table = settings.Database.GetTable(collection, target);
                if (table == null && target != null) table = settings.Database.GetTable(collection); // any language knows the keys
                if (!BuiltInTextTableReader.Defines(table, key)) return false;
                asset = settings.Database.GetLocalizedAsset<T>(collection, key, target);
                return true;
            }
            catch (Exception e)
            {
                BuiltInReadFailure.Report(e);
                asset = null;
                return false;
            }
        }

        private static Locale Find(UnityLocalizationSettings settings, string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            var locale = settings.GetLocale(new LocaleIdentifier(code));
            if (locale == null)
                Logging.WarningOnce("GraphLocalization.Playback", "voice-locale|" + code, $"The project has no locale " +
                    $"'{code}' (Project Settings ▸ Localization): its assets are read in the active language.");
            return locale;
        }
    }
}
