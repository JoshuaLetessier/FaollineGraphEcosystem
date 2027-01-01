using Faolline.GraphLocalization.BuiltIn.Editor;
using Faolline.GraphLocalization.Editor;
using Unity.Localization;
using Unity.Localization.Editor;
using UnityEditor;
using UnityEngine;
using UnityLocalizationSettings = Unity.Localization.LocalizationSettings;
using NUnit.Framework;

namespace Faolline.Graph.Localization.BuiltIn.Tests
{
    public class BuiltInLineTableTests : Faolline.Graph.Localization.Tests.LineTableContract
    {
        private UnityLocalizationSettings _projectSettings;
        private UnityLocalizationSettings _settings;

        internal override ITableStore CreateStore()
        {
            _projectSettings = LocalizationEditorSettings.ActiveSettings;
            _settings = ScriptableObject.CreateInstance<UnityLocalizationSettings>();
            _settings.AddLocale(new Locale("en"));
            _settings.AddLocale(new Locale("fr"));
            _settings.ProjectLocale = _settings.GetLocale(new LocaleIdentifier("en"));
            AssetDatabase.CreateAsset(_settings, Root + "/Settings.asset");
            LocalizationEditorSettings.ActiveSettings = _settings;
            return new BuiltInTableStore();
        }

        protected override void DeleteCollection(string assetPath) => AssetDatabase.DeleteAsset(assetPath);

        [TearDown]
        public void RestoreSettings() => LocalizationEditorSettings.ActiveSettings = _projectSettings;
    }
}
