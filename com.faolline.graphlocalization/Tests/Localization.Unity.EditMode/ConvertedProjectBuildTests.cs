using System;
using System.Text.RegularExpressions;
using Faolline.GraphLocalization.Editor;
using Faolline.GraphLocalization.Unity.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.TestTools;

namespace Faolline.GraphLocalization.Unity.Tests
{
    /// <summary>
    /// Once Unity has converted the project to its built-in localization, the old collections are no longer read by
    /// the game: the build must say so and change nothing — neither the collections nor the manifest the game uses.
    /// </summary>
    public class ConvertedProjectBuildTests
    {
        private static readonly Regex NoticeText = new Regex("converted to the built-in Resource Tables");

        private string _tempRoot;
        private string _lib;
        private string _source;

        [SetUp]
        public void SetUp()
        {
            var locales = LocalizationEditorSettings.GetLocales();
            Assume.That(locales != null && locales.Count >= 1, "needs a project locale");
            _source = locales[0].Identifier.Code;

            var id = Guid.NewGuid().ToString("N").Substring(0, 8);
            AssetDatabase.CreateFolder("Assets", "__GLConvertedTest_" + id);
            _tempRoot = "Assets/__GLConvertedTest_" + id;
            _lib = "ConvLib" + id;
            UnityLocalizationConversion.IsConverted = () => false;
        }

        [TearDown]
        public void TearDown()
        {
            UnityLocalizationConversion.IsConverted = UnityLocalizationConversion.DetectConversion;
            SyncerTestCleanup.DeleteCollectionsUnder(_tempRoot);
        }

        private LocalizationDatabase Db()
        {
            var db = new LocalizationDatabase();
            db.AddGlobalKey("speaker_m", LocalizationKeyType.SpeakerName, "Maire", "Speakers");
            return db;
        }

        private string[] Sync(LocalizationDatabase db)
            => UnityLocalizationSyncer.SyncDatabase(_lib, db, LocaleValidationMode.Permissive,
                generateStringTables: true, generateAssetTables: false, _source, _tempRoot);

        private string Collection => LocalizationTableNames.TextCollection(LocalizationTableNames.ForGroup(_lib, "Speakers"));

        [Test]
        public void Notice_OnlyWhenConverted()
        {
            Assert.IsNull(UnityLocalizationConversion.GetNotice());

            UnityLocalizationConversion.IsConverted = () => true;
            StringAssert.IsMatch(NoticeText.ToString(), UnityLocalizationConversion.GetNotice());
        }

        [Test]
        public void Converted_SyncWritesNothing_AndSaysWhy()
        {
            UnityLocalizationConversion.IsConverted = () => true;
            LogAssert.Expect(LogType.Warning, NoticeText);

            Assert.IsNull(Sync(Db()));
            Assert.IsNull(LocalizationEditorSettings.GetStringTableCollection(Collection));
        }

        [Test]
        public void Converted_TableTextsAreNotRead()
        {
            var db = Db();
            Sync(db);
            Assume.That(UnityLocalizationSyncer.ReadSourceTexts(_lib, db, _source), Is.Not.Empty);

            UnityLocalizationConversion.IsConverted = () => true;

            Assert.IsEmpty(UnityLocalizationSyncer.ReadSourceTexts(_lib, db, _source),
                "outdated tables must not be proposed as the reference for graph texts");
        }

        [Test]
        public void Converted_BuildAll_LeavesTheManifestUntouched()
        {
            var settings = LocalizationSettingsLoader.Load();
            Assume.That(settings, Is.Not.Null, "needs the project's localization settings");
            var manifest = Resources.Load<GraphLocalizationManifest>(GraphLocalizationManifest.ResourceName);
            Assume.That(manifest, Is.Not.Null, "needs a built manifest");

            var settingsBefore = JsonUtility.ToJson(settings);
            var manifestBefore = JsonUtility.ToJson(manifest);
            UnityLocalizationConversion.IsConverted = () => true;
            try
            {
                JsonUtility.FromJsonOverwrite($"{{\"_mode\":{(int)LocalizationMode.UnityLocalization}}}", settings);
                Assert.AreEqual(LocalizationMode.UnityLocalization, settings.Mode);
                LogAssert.Expect(LogType.Warning, NoticeText);

                LocalizationBuilderCore.BuildAll();

                Assert.AreEqual(manifestBefore, JsonUtility.ToJson(manifest));
            }
            finally
            {
                JsonUtility.FromJsonOverwrite(settingsBefore, settings);
                if (JsonUtility.ToJson(manifest) != manifestBefore)
                {
                    JsonUtility.FromJsonOverwrite(manifestBefore, manifest);
                    EditorUtility.SetDirty(manifest);
                    AssetDatabase.SaveAssets();
                }
            }
        }
    }
}
