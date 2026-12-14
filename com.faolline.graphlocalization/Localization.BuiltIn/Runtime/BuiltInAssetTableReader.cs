using System;
using Unity.Localization;
using UnityLocalizationSettings = Unity.Localization.LocalizationSettings;

namespace Faolline.GraphLocalization.BuiltIn
{
    /// <summary>Reads asset collections through Unity's built-in localization.</summary>
    internal sealed class BuiltInAssetTableReader : IAssetTableReader
    {
        public bool TryRead<T>(string collection, string key, out T asset) where T : UnityEngine.Object
        {
            asset = null;
            if (string.IsNullOrEmpty(collection)) return false;
            try
            {
                var settings = UnityLocalizationSettings.Instance;
                if (settings == null) return false;
                if (!BuiltInTextTableReader.Defines(settings.Database.GetTable(collection), key)) return false;
                asset = settings.Database.GetLocalizedAsset<T>(collection, key);
                return true;
            }
            catch (Exception e)
            {
                BuiltInReadFailure.Report(e);
                asset = null;
                return false;
            }
        }
    }
}
