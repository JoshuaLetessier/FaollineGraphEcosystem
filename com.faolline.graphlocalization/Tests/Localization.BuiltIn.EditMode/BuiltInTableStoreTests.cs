using System.Linq;
using System.Text.RegularExpressions;
using Faolline.GraphLocalization.BuiltIn.Editor;
using Faolline.GraphLocalization.Editor;
using Faolline.GraphLocalization.Tests;
using Faolline.GraphLogging;
using NUnit.Framework;
using Unity.Localization;
using Unity.Localization.Editor;
using Unity.Localization.Providers;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityLocalizationSettings = Unity.Localization.LocalizationSettings;

namespace Faolline.GraphLocalization.BuiltIn.Tests
{
    /// <summary>
    /// The contract against Unity 6.7's built-in localization, in throwaway settings with three locales, plus what only
    /// this system does. Results are read back through Unity's own API and through the game's providers.
    /// </summary>
    public class BuiltInTableStoreTests : TableStoreContract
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

        private static ResourceTableCollection Native(string name) => LocalizationEditorSettings.GetCollection(name);

        private BuiltInLocalizationProvider Game(params string[] collections) => new BuiltInLocalizationProvider(collections);

        [Test]
        public void ADirectlyReferencedSound_IsListedOnce()
        {
            const int audio = 1 << 1;
            var name = "Listed" + Lib;
            var built = Build(Graph(name, ("line", "Hi", audio), ("other", "Hm", audio)));
            var clip = AudioClip.Create("listed", 8, 1, 8000, false);
            AssetDatabase.CreateAsset(clip, Root + "/listed.asset");
            var table = Native(built.AssetCollections[0]).GetTable(new LocaleIdentifier("fr"));
            ((AssetEntry)table.GetEntry("line")).DirectAsset = clip;
            ((AssetEntry)table.GetEntry("other")).DirectAsset = clip;

            // The project may hold other sounds.
            Assert.AreEqual(1, new BuiltInTableStore().DirectlyReferencedSounds().Count(s => s == clip));
        }

        [Test]
        public void TheGame_ReadsTheBuiltTexts_InTheSelectedLocale()
        {
            Build(Globals(("a", "Hello {name}", "One"), ("untranslated", "Source", "One"), ("empty", "", "One")));
            Write(Text(Group("One")), "fr", "a", "Bonjour {name}");
            var game = Game(Group("Missing"), Group("One"));

            game.SetLocale("en");
            Assert.AreEqual("Hello {name}", game.Resolve("a", null), "braces are not formatted");
            game.SetLocale("fr");
            Assert.AreEqual("fr", game.CurrentLocale);
            Assert.AreEqual("Bonjour {name}", game.Resolve("a", null));
            Assert.AreEqual("Source", game.Resolve("untranslated", null), "falls back to the language that has a text");
            Assert.AreEqual("#empty", game.Resolve("empty", null));
            Assert.AreEqual("#unknown", game.Resolve("unknown", null));
            Assert.AreEqual("Bonjour {name}", game.ResolveInTable(LocalizationTableNames.ForGroup(Lib, "One"), "a", null));
        }

        [Test]
        public void TheGame_ReadsAVoice_AssignedInUnitysTable()
        {
            const int audio = 1 << 1;
            var name = "Voiced" + Lib;
            var built = Build(Graph(name, ("line", "Hi", audio), ("unassigned", "Hm", audio)));
            var clip = AudioClip.Create("voice", 8, 1, 8000, false);
            AssetDatabase.CreateAsset(clip, Root + "/voice.asset");

            var entry = Native(built.AssetCollections[0]).GetTable(new LocaleIdentifier("fr")).GetEntry("line");
            Assert.IsInstanceOf<AssetEntry>(entry, "Unity's window only shows an object field for a key with an asset entry");
            ((AssetEntry)entry).DirectAsset = clip;
            Build(Graph(name, ("line", "Hi", audio), ("unassigned", "Hm", audio)));

            var game = new BuiltInLocalizedAssetProvider(built.AssetCollections, built.TextCollections);
            Game(built.TextCollections.ToArray()).SetLocale("fr");
            Assert.AreSame(clip, game.ResolveAsset<AudioClip>("line"), "a rebuild keeps the assigned voice");
            Assert.AreSame(clip, game.ResolveAssetInTable<AudioClip>(name, "line"));
            Assert.IsNull(game.ResolveAsset<AudioClip>("unassigned"));
            Assert.AreSame(clip, Store.Find(TableKind.Asset, built.AssetCollections[0]).GetAsset("fr", "line"));
        }

        [Test]
        public void TheGame_PlaysVoices_InAnotherLanguageThanTheTexts()
        {
            const int audio = 1 << 1;
            var name = "Voiced" + Lib;
            var built = Build(Graph(name, ("line", "Hi", audio), ("onlyEnglish", "Hm", audio)));
            var voices = Store.Find(TableKind.Asset, built.AssetCollections[0]);
            AudioClip Clip(string clipName)
            {
                var clip = AudioClip.Create(clipName, 8, 1, 8000, false);
                AssetDatabase.CreateAsset(clip, $"{Root}/{clipName}.asset");
                return clip;
            }
            var english = Clip("english");
            var french = Clip("french");
            voices.SetAsset("en", "line", english);
            voices.SetAsset("fr", "line", french);
            voices.SetAsset("en", "onlyEnglish", english);

            var game = new BuiltInLocalizedAssetProvider(built.AssetCollections, built.TextCollections);
            Game(built.TextCollections.ToArray()).SetLocale("fr");

            Assert.AreSame(english, TableScopedLookup.ResolveAsset<AudioClip>(game, name, "line", "en"));
            Assert.AreSame(english, TableScopedLookup.ResolveAsset<AudioClip>(game, null, "line", "en"));
            Assert.AreSame(french, TableScopedLookup.ResolveAsset<AudioClip>(game, name, "line", null), "no voice language: the texts' one");
            Assert.IsNull(TableScopedLookup.ResolveAsset<AudioClip>(game, name, "onlyEnglish", "fr"), "no fallback set in Unity: silence");
        }

        [Test]
        public void ConversionCheck_ListsWhatTheBuiltInTablesLack()
        {
            var package = TableStores.Find(UnityLocalizationBackend.Package);
            if (package == null || package.LocaleCodes.Count == 0) Assert.Ignore("needs com.unity.localization with a locale");
            var locale = package.LocaleCodes[0];
            foreach (var code in package.LocaleCodes) _settings.AddLocale(new Locale(code));
            TableBuild.EnsureFolderPath(Root + "/Old");
            TableBuild.EnsureFolderPath(Root + "/New");
            var old = package.Create(TableKind.Text, Group("One"), Root + "/Old", null);
            foreach (var key in new[] { "same", "changed", "missing" }) Write(old, locale, key, "Text " + key);
            old.EnsureKey("empty");
            Assert.AreEqual(1, ConversionCheck.Compare(package, Store, Root + "/Old").Differences.Count, "no such table yet");

            var converted = Store.Create(TableKind.Text, Group("One"), Root + "/New", null);
            Write(converted, locale, "same", "Text same");
            Write(converted, locale, "changed", "Other");
            converted.EnsureKey("empty");
            Write(converted, locale, "extra", "New since");

            var result = ConversionCheck.Compare(package, Store, Root + "/Old");

            Assert.AreEqual(1, result.Tables);
            Assert.AreEqual(2, result.Differences.Count, string.Join("\n", result.Differences));
            StringAssert.Contains("changed", result.Differences[0]);
            StringAssert.Contains("missing", result.Differences[1]);
            AssetDatabase.DeleteAsset(old.AssetPath);
        }

        [Test]
        public void ConvertedTables_GoBackToTheFoldersTheyHad_EvenOnceTheOldOnesAreDeleted()
        {
            var package = TableStores.Find(UnityLocalizationBackend.Package);
            if (package == null || package.LocaleCodes.Count == 0) Assert.Ignore("needs com.unity.localization with a locale");
            string used = Group("One"), voices = LocalizationTableNames.AssetCollection("Voiced" + Lib, "Audio"), own = "Own" + Lib;
            foreach (var folder in new[] { "/Old/Lib/_Global", "/Old/Lib/Graph", "/Elsewhere", "/Flat" })
                TableBuild.EnsureFolderPath(Root + folder);
            var old = new[]
            {
                package.Create(TableKind.Text, used, Root + "/Old/Lib/_Global", null),
                package.Create(TableKind.Asset, voices, Root + "/Old/Lib/Graph", null),
                package.Create(TableKind.Text, own, Root + "/Elsewhere", null),
            };
            var places = ConversionFiling.Note(package, Root + "/Old");
            foreach (var table in old) AssetDatabase.DeleteAsset(table.AssetPath);
            Store.Create(TableKind.Text, used, Root + "/Flat", null);
            Store.Create(TableKind.Asset, voices, Root + "/Flat", null);
            Store.Create(TableKind.Text, own, Root + "/Flat", null);

            foreach (var (table, folder) in ConversionFiling.Unfiled(places, Store, Root + "/Flat", Root + "/New"))
                TableBuild.MoveIfNeeded(table, folder);

            Assert.AreEqual($"{Root}/New/Lib/_Global/{used}", TableBuild.FolderOf(Text(used).AssetPath));
            Assert.AreEqual($"{Root}/New/Lib/Graph/{voices}", TableBuild.FolderOf(Store.Find(TableKind.Asset, voices).AssetPath));
            Assert.AreEqual($"{Root}/Flat/{own}", TableBuild.FolderOf(Text(own).AssetPath), "a table the build did not file is not ours");
            Assert.IsEmpty(ConversionFiling.Unfiled(places, Store, Root + "/Flat", Root + "/New"));
        }

        [Test]
        public void ATableTheGameCannotRead_IsReported()
        {
            _settings.Database.AssetProvider.AddProvider(new SecondSource());
            Build(Globals(("a", "A", "One")));
            StringAssert.Contains("asynchronously", Text(Group("One")).ReadProblem);

            _settings.Database.AssetProvider.RemoveProvider(_settings.Database.AssetProvider.GetProvider<SecondSource>());
            StringAssert.Contains("not in Project Settings", Text(Group("One")).ReadProblem);

            Build(Globals(("a", "A", "One"), ("b", "B", "Two")));
            Assert.IsNull(Text(Group("Two")).ReadProblem);
        }

        [Test]
        public void ARefusedRead_WarnsOnceInEachPlaySession()
        {
            var reason = new System.Exception("refused " + Lib);
            LogAssert.Expect(LogType.Warning, new Regex(reason.Message));
            BuiltInReadFailure.Report(reason);
            BuiltInReadFailure.Report(reason);
            LogAssert.NoUnexpectedReceived();

            Logging.ResetWarningsOnce(); // entering Play mode does this
            LogAssert.Expect(LogType.Warning, new Regex(reason.Message));
            BuiltInReadFailure.Report(reason);
        }

        [Test]
        public void ContentSources_AreReadFromTheSettingsFile()
        {
            const string text =
                "      type: {class: ResourceDatabase, ns: Unity.Localization, asm: UnityEngine.LocalizationRuntimeModule}\r\n" +
                "      type: {class: ReferencedAssetProvider, ns: Unity.Localization.Providers, asm: UnityEngine.LocalizationRuntimeModule}\r\n" +
                "      type: {class: Removed, ns: Some.Package, asm: Some.Package}\r\n" +
                "      type: {class: , ns: , asm: }\r\n";
            CollectionAssert.AreEqual(new[] { typeof(ReferencedAssetProvider) }, MissingContentSourceFix.SourcesIn(text));
        }

        [Test]
        public void AnUnknownLocale_IsRefused_AndTheSelectionKept()
        {
            var game = Game();
            game.SetLocale("fr");
            game.SetLocale("xx");
            Assert.AreEqual("fr", game.CurrentLocale);
        }

        [Test]
        public void ALocaleAddedLater_GetsItsTable_OnTheNextBuild()
        {
            Build(Globals(("a", "A", "One")));
            _settings.AddLocale(new Locale("de"));

            Build(Globals(("a", "A", "One")));

            Assert.IsNotNull(Native(Group("One")).GetTable(new LocaleIdentifier("de")));
        }

        [Test]
        public void AFolderLeftBehind_DoesNotChangeTheCollectionsName()
        {
            var name = Group("One");
            var folder = $"{Collections}/{Lib}/_Global/{LocalizationTableNames.ForGroup(Lib, "One")}/{name}";
            TableBuild.EnsureFolderPath(folder + "/Notes");

            Build(Globals(("a", "Hello", "One")));

            Assert.IsNotNull(Native(name));
            var game = Game(name);
            game.SetLocale("en");
            Assert.AreEqual("Hello", game.Resolve("a", null), "served to the game under its name");
        }

        [Test]
        public void ANewCollection_UsesTheContentSourceOfTheLibsOthers()
        {
            Build(Globals(("a", "A", "One")));
            var first = _settings.Database.AssetProvider.Providers.Single();
            var second = new SecondSource();
            _settings.Database.AssetProvider.AddProvider(second);
            _settings.SelectedProvider = second;

            Build(Globals(("a", "A", "One"), ("b", "B", "Two")));

            Assert.AreEqual(first.Id, Native(Group("Two")).ProviderId);
            Assert.AreSame(second, _settings.SelectedProvider, "the project's choice is left as it was");
        }

        [System.Serializable]
        private sealed class SecondSource : IAssetProvider
        {
            public string Id => "graphlocalization-test";
            public void Release(Object asset) { }
        }

        [Test]
        public void ACollectionInAResourcesFolder_StaysThere_AndNewOnesJoinIt()
        {
            TableBuild.EnsureFolderPath(Root + "/Resources/Tables");
            var col = Store.Create(TableKind.Text, Group("One"), Root + "/Resources/Tables", null);
            Write(col, "fr", "a", "Traduit");
            AssetDatabase.SaveAssets();
            Assert.IsInstanceOf<ResourceFolderProvider>(_settings.Database.AssetProvider.Providers.Single(p => p.Id == Native(Group("One")).ProviderId));

            Build(Globals(("a", "A", "One"), ("b", "B", "Two")), previous: new[] { Group("One") });

            StringAssert.StartsWith(Root + "/Resources/Tables/", Text(Group("One")).AssetPath);
            StringAssert.StartsWith(Root + "/Resources/Tables/", Text(Group("Two")).AssetPath);
            var game = Game(Group("One"), Group("Two"));
            game.SetLocale("fr");
            Assert.AreEqual("Traduit", game.Resolve("a", null));
            Assert.AreEqual("B", game.Resolve("b", null));
        }
    }
}
