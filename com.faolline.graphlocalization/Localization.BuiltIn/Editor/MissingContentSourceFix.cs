using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.Localization.Editor;
using Unity.Localization.Providers;
using UnityEditor;
using UnityEngine;
using UnityLocalizationSettings = Unity.Localization.LocalizationSettings;

namespace Faolline.GraphLocalization.BuiltIn.Editor
{
    /// <summary>
    /// Works around a Unity 6.7.0 bug: when the Editor starts, it loads the localization settings before the code of
    /// <c>com.unity.localization</c>. The Addressables content source is then dropped from the settings in memory: its
    /// tables read as missing, and the next save of the settings loses it for good. Loading them again restores it.
    /// </summary>
    internal static class MissingContentSourceFix
    {
        private static readonly Regex ManagedType = new Regex(@"type: \{class: (?<class>[^,]+), ns: (?<ns>[^,]*), asm: (?<asm>[^}]+)\}");

        [InitializeOnLoadMethod]
        private static void Run()
        {
            var settings = LocalizationEditorSettings.ActiveSettings;
            if (settings == null || EditorUtility.IsDirty(settings)) return;
            var path = AssetDatabase.GetAssetPath(settings);
            if (!File.Exists(path)) return;

            var loaded = settings.Database.AssetProvider.Providers.Where(p => p != null).Select(p => p.GetType());
            if (!SourcesIn(File.ReadAllText(path)).Except(loaded).Any()) return;

            UnityLocalizationSettings.Instance = null;
            Resources.UnloadAsset(settings);
            UnityLocalizationSettings.Instance = LocalizationEditorSettings.ActiveSettings;
        }

        /// <summary>The content source types a settings asset saved as text holds. Types no longer in the project are left out.</summary>
        internal static IEnumerable<Type> SourcesIn(string settingsText)
        {
            foreach (Match match in ManagedType.Matches(settingsText))
            {
                var space = match.Groups["ns"].Value;
                var name = match.Groups["class"].Value.Replace('/', '+');
                var type = Type.GetType($"{(space.Length > 0 ? space + "." : "")}{name}, {match.Groups["asm"].Value}");
                if (type != null && typeof(IAssetProvider).IsAssignableFrom(type)) yield return type;
            }
        }
    }
}
