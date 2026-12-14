using Unity.Localization;
using Unity.Localization.Editor;
using UnityEditor;
using UnityEngine;
using UnityLocalizationSettings = Unity.Localization.LocalizationSettings;

namespace Faolline.GraphLocalization.BuiltIn.Editor
{
    /// <summary>
    /// Works around a Unity 6.7.0 bug: when the Editor starts, it can load the localization settings before the code of
    /// <c>com.unity.localization</c>. The Addressables content source is then dropped from the settings in memory, its
    /// tables read as missing, and saving the settings would lose it for good. Loading them again restores it.
    /// </summary>
    internal static class MissingContentSourceFix
    {
        [InitializeOnLoadMethod]
        private static void Run()
        {
            var settings = LocalizationEditorSettings.ActiveSettings;
            if (settings == null || EditorUtility.IsDirty(settings)) return;
            if (!SerializationUtility.HasManagedReferencesWithMissingTypes(settings)) return;

            UnityLocalizationSettings.Instance = null;
            Resources.UnloadAsset(settings);
            UnityLocalizationSettings.Instance = LocalizationEditorSettings.ActiveSettings;
        }
    }
}
