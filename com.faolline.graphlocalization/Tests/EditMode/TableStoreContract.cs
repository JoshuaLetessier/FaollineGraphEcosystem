using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Faolline.GraphLocalization.Editor;
using Faolline.GraphLocalization.Unity.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Faolline.GraphLocalization.Tests
{
    /// <summary>
    /// What every localization tool promises, checked against each of Unity's localization systems: one derived class
    /// per system. Runs in a throwaway folder with unique names, so the project's own tables are never touched.
    /// </summary>
    public abstract class TableStoreContract
    {
        private string _csvPath;

        internal ITableStore Store { get; private set; }
        protected string Root { get; private set; }
        protected string Collections => Root + "/Collections";
        protected string Lib { get; private set; }
        protected string Source { get; private set; }
        protected string Other { get; private set; }

        internal abstract ITableStore CreateStore();
        protected abstract void DeleteCollection(string assetPath);

        [SetUp]
        public void SetUpStore()
        {
            var id = Guid.NewGuid().ToString("N").Substring(0, 8);
            Root = "Assets/__GLStoreTest_" + id;
            AssetDatabase.CreateFolder("Assets", "__GLStoreTest_" + id);
            Lib = "TestLib" + id;
            _csvPath = Path.Combine(Path.GetTempPath(), $"store_{id}.csv");

            Store = CreateStore();
            var locales = Store.LocaleCodes;
            Assume.That(locales.Count >= 2, "needs at least two project locales");
            Source = locales[0];
            Other = locales[1];
        }

        [TearDown]
        public void TearDownStore()
        {
            foreach (var kind in new[] { TableKind.Text, TableKind.Asset })
                foreach (var col in Store.Collections(kind))
                    if (col.AssetPath.StartsWith(Root + "/", StringComparison.Ordinal)) DeleteCollection(col.AssetPath);
            AssetDatabase.DeleteAsset(Root);
            if (File.Exists(_csvPath)) File.Delete(_csvPath);
        }

        internal TableBuild.Result Build(LocalizationDatabase db, IReadOnlyCollection<string> previous = null)
            => TableBuild.Sync(Store, Lib, db, LocaleValidationMode.Permissive, true, true, Source, Collections, previous);

        protected string Group(string group) => LocalizationTableNames.TextCollection(LocalizationTableNames.ForGroup(Lib, group));

        internal ITableCollection Text(string name) => Store.Find(TableKind.Text, name);

        internal static void Write(ITableCollection col, string locale, string key, string value)
        {
            col.EnsureKey(key);
            col.SetText(locale, key, value);
            col.MarkDirty();
        }

        protected static LocalizationDatabase Globals(params (string key, string hint, string group)[] keys)
        {
            var db = new LocalizationDatabase();
            foreach (var (key, hint, group) in keys) db.AddGlobalKey(key, LocalizationKeyType.SpeakerName, hint, group);
            return db;
        }

        protected static LocalizationDatabase Graph(string name, params (string key, string hint, int flags)[] keys)
        {
            var db = new LocalizationDatabase();
            var entry = db.GetOrCreateGraphEntry("guid-1", name);
            foreach (var (key, hint, flags) in keys) entry.AddKey(key, LocalizationKeyType.Text, defaultHint: hint, assetFlags: flags);
            return db;
        }

        [Test]
        public void EachGroup_GetsItsOwnCollection_WithOnlyItsKeys_AndTheSourceFilled()
        {
            Build(Globals(("a", "Aubergiste", "One"), ("b", "Forgeron", "Two")));

            CollectionAssert.AreEqual(new[] { "a" }, Text(Group("One")).Keys);
            CollectionAssert.AreEqual(new[] { "b" }, Text(Group("Two")).Keys);
            Assert.AreEqual("Aubergiste", Text(Group("One")).GetText(Source, "a"));
            Assert.That(Text(Group("One")).GetText(Other, "a"), Is.Null.Or.Empty);
            CollectionAssert.IsSupersetOf(Text(Group("One")).Locales, new[] { Source, Other });
            StringAssert.StartsWith($"{Collections}/{Lib}/_Global/", Text(Group("Two")).AssetPath);
        }

        [Test]
        public void Rebuild_KeepsEditedTexts_AndRemovesKeysNoLongerUsed()
        {
            Build(Globals(("a", "Hint", "One"), ("gone", "Gone", "One")));
            Write(Text(Group("One")), Source, "a", "Edited");
            Write(Text(Group("One")), Other, "a", "Traduit");

            Build(Globals(("a", "New hint", "One")));

            CollectionAssert.AreEqual(new[] { "a" }, Text(Group("One")).Keys);
            Assert.AreEqual("Edited", Text(Group("One")).GetText(Source, "a"));
            Assert.AreEqual("Traduit", Text(Group("One")).GetText(Other, "a"));
        }

        [Test]
        public void KeyChangingTable_CarriesItsTranslations_AndLeavesTheOldTable()
        {
            Build(Globals(("a", "A", "One"), ("keep", "K", "One")));
            Write(Text(Group("One")), Other, "a", "Traduit");

            Build(Globals(("a", "A", "Two"), ("keep", "K", "One")));

            Assert.AreEqual("Traduit", Text(Group("Two")).GetText(Other, "a"));
            Assert.IsFalse(Text(Group("One")).HasKey("a"));
        }

        [Test]
        public void RenamedGraph_CarriesItsTexts_AndTheOldCollectionIsKept()
        {
            var oldName = LocalizationTableNames.TextCollection("Old" + Lib);
            var newName = LocalizationTableNames.TextCollection("New" + Lib);
            Build(Graph("Old" + Lib, ("line", "Hello", 0)));
            Write(Text(oldName), Other, "line", "Bonjour");

            Build(Graph("New" + Lib, ("line", "Hello", 0)));

            Assert.AreEqual("Bonjour", Text(newName).GetText(Other, "line"));
            Assert.IsNotNull(Text(oldName), "orphans are reported, never deleted");
        }

        [Test]
        public void AValueAlreadyThere_IsNeverOverwrittenByACarriedOne()
        {
            Build(Globals(("a", "A", "Two"), ("keep", "K", "One")));
            Write(Text(Group("Two")), Other, "a", "Mine");
            Write(Text(Group("One")), Other, "a", "Stale");

            Build(Globals(("a", "A", "Two"), ("keep", "K", "One")));

            Assert.AreEqual("Mine", Text(Group("Two")).GetText(Other, "a"));
        }

        [Test]
        public void CollectionFromThePreviousBuild_IsOwnedWhereverItIs_AndMovedWithItsTexts()
        {
            TableBuild.EnsureFolderPath(Root + "/Elsewhere");
            var col = Store.Create(TableKind.Text, Group("One"), Root + "/Elsewhere", null);
            Write(col, Other, "a", "Traduit");
            AssetDatabase.SaveAssets();

            Build(Globals(("a", "A", "One")), previous: new[] { Group("One") });

            StringAssert.StartsWith($"{Collections}/{Lib}/", Text(Group("One")).AssetPath);
            Assert.AreEqual("Traduit", Text(Group("One")).GetText(Other, "a"));
            Assert.IsFalse(AssetDatabase.IsValidFolder($"{Root}/Elsewhere/{Group("One")}"), "the emptied folder goes away");
        }

        [Test]
        public void AnAssetCollectionElsewhere_JoinsTheTexts()
        {
            var name = "Voiced" + Lib;
            var voices = LocalizationTableNames.AssetCollection(name, "Audio");
            TableBuild.EnsureFolderPath(Root + "/Elsewhere");
            Store.Create(TableKind.Asset, voices, Root + "/Elsewhere", null);

            Build(Graph(name, ("spoken", "Hi", 1 << 1)));

            StringAssert.StartsWith($"{Collections}/{Lib}/{name}/", Store.Find(TableKind.Asset, voices).AssetPath);
        }

        [Test]
        public void FlaggedKeys_GetAnAssetCollection_NextToTheTexts()
        {
            const int audio = 1 << 1;
            var name = "Voiced" + Lib;

            var built = Build(Graph(name, ("spoken", "Hi", audio), ("silent", "...", 0)));

            CollectionAssert.AreEqual(new[] { LocalizationTableNames.TextCollection(name) }, built.TextCollections);
            CollectionAssert.AreEqual(new[] { LocalizationTableNames.AssetCollection(name, "Audio") }, built.AssetCollections);
            var voices = Store.Find(TableKind.Asset, LocalizationTableNames.AssetCollection(name, "Audio"));
            CollectionAssert.AreEqual(new[] { "spoken" }, voices.Keys);
            Assert.IsNull(voices.GetAsset(Source, "spoken"));
            CollectionAssert.DoesNotContain(Store.Collections(TableKind.Text).Select(c => c.Name), voices.Name);
            CollectionAssert.Contains(Store.Collections(TableKind.Asset).Select(c => c.Name), voices.Name);

            Build(Graph(name, ("spoken", "Hi", 0), ("silent", "...", audio)));
            voices = Store.Find(TableKind.Asset, voices.Name);
            CollectionAssert.AreEqual(new[] { "silent" }, voices.Keys);
        }

        [Test]
        public void AnAssetCollectionNoKeyUsesAnyMore_IsReported()
        {
            var name = "Voiced" + Lib;
            Build(Graph(name, ("spoken", "Hi", 1 << 1)));

            LogAssert.Expect(LogType.Warning, new Regex($"Orphan.*{LocalizationTableNames.AssetCollection(name, "Audio")}"));
            Build(Graph(name, ("spoken", "Hi", 0)));
        }

        private const int Audio = 1 << 1;

        private ITableCollection Voices(string graph)
            => Store.Find(TableKind.Asset, LocalizationTableNames.AssetCollection(graph, "Audio"));

        // By name: the package reimports the clip it marks Addressable, which gives it another instance.
        private string Voice(string graph, string locale, string key = "line")
        {
            var asset = Voices(graph).GetAsset(locale, key);
            return asset != null ? asset.name : null;
        }

        private AudioClip Clip(string name)
        {
            var clip = AudioClip.Create(name, 8, 1, 8000, false);
            AssetDatabase.CreateAsset(clip, $"{Root}/{name}.asset");
            return clip;
        }

        [Test]
        public void AVoice_IsAssignedPerLanguage_ReplacedAndRemoved()
        {
            var name = "Voiced" + Lib;
            Build(Graph(name, ("line", "Hi", Audio)));
            var first = Clip("first");
            var second = Clip("second");

            Voices(name).SetAsset(Other, "line", first);
            Assert.AreEqual("first", Voice(name, Other));
            Assert.IsNull(Voice(name, Source));

            Voices(name).SetAsset(Other, "line", second);
            Assert.AreEqual("second", Voice(name, Other));

            Voices(name).SetAsset(Other, "line", null);
            Assert.IsNull(Voice(name, Other));
            Assert.IsTrue(Voices(name).HasKey("line"));
        }

        [Test]
        public void AVoicedLineNoLongerFlagged_KeepsItsVoice_UntilTheLineIsDeleted()
        {
            var name = "Voiced" + Lib;
            Build(Graph(name, ("line", "Hi", Audio), ("other", "Hm", Audio)));
            var clip = Clip("voice");
            Voices(name).SetAsset(Other, "line", clip);

            LogAssert.Expect(LogType.Warning, new Regex("line"));
            var built = Build(Graph(name, ("line", "Hi", 0), ("other", "Hm", 0)));

            CollectionAssert.AreEqual(new[] { "line" }, Voices(name).Keys);
            Assert.AreEqual("voice", Voice(name, Other));
            CollectionAssert.AreEqual(new[] { Voices(name).Name }, built.AssetCollections, "the game still reads it");

            Build(Graph(name, ("other", "Hm", Audio)));
            CollectionAssert.AreEqual(new[] { "other" }, Voices(name).Keys);
        }

        [Test]
        public void RenamedGraph_CarriesItsVoices_WithoutReplacingNewerOnes()
        {
            string before = "Old" + Lib, after = "New" + Lib;
            Build(Graph(before, ("line", "Hi", Audio)));
            var old = Clip("old");
            Voices(before).SetAsset(Other, "line", old);

            Build(Graph(after, ("line", "Hi", Audio)));
            Assert.AreEqual("old", Voice(after, Other));
            Assert.IsNull(Voice(after, Source));
            Assert.AreEqual("old", Voice(before, Other), "the old table is left as it was");

            var newer = Clip("newer");
            Voices(after).SetAsset(Other, "line", newer);
            Build(Graph(after, ("line", "Hi", Audio)));
            Assert.AreEqual("newer", Voice(after, Other));
        }

        [Test]
        public void VoicedLines_WithoutAssetTablesInTheSettings_AreReported()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Unity Table Mode"));
            TableBuild.Sync(Store, Lib, Graph("Voiced" + Lib, ("line", "Hi", Audio)), LocaleValidationMode.Permissive,
                true, false, Source, Collections);
        }

        [Test]
        public void ReadSourceTexts_ReadsTheSourceColumn_NonEmptyOnly()
        {
            var db = Globals(("a", "Hint", "One"), ("empty", "", "One"));
            Build(db);
            Write(Text(Group("One")), Source, "a", "Edited {name}");

            var texts = TableBuild.ReadSourceTexts(Store, Lib, db, Source);

            CollectionAssert.AreEquivalent(new[] { "a" }, texts.Keys);
            Assert.AreEqual("Edited {name}", texts["a"]);
        }

        [Test]
        public void CsvImport_RoutesEachRowToTheTableOfItsKey()
        {
            const int audio = 1 << 1;
            var db = Globals(("a", "Innkeeper", "One"), ("b", "Smith", "Two"), ("keep", "Keeper", "Two"));
            foreach (var t in db.GlobalKeys) if (t.Key == "a") t.AssetFlags |= audio; // the voice table holds "a" too
            Build(db);
            Write(Text(Group("Two")), Other, "b", "To blank");
            File.WriteAllText(_csvPath, $"Key,{Source},{Other},xx-XX\na,Innkeeper,\"Auber,giste\",x\nb,Smith,,x\nghost,Ghost,Fantome,x\n");

            var (imported, failures) = TranslationImportBatch.ImportGlobalKeysCsv(Store, _csvPath, Collections);

            Assert.AreEqual(2, imported, string.Join("\n", failures));
            Assert.IsTrue(failures.Any(f => f.Contains("ghost")));
            Assert.IsTrue(failures.Any(f => f.Contains("xx-XX")));
            Assert.AreEqual("Auber,giste", Text(Group("One")).GetText(Other, "a"));
            Assert.AreEqual("", Text(Group("Two")).GetText(Other, "b"), "an empty cell replaces the text");
            Assert.AreEqual("Keeper", Text(Group("Two")).GetText(Source, "keep"), "a key absent from the CSV is untouched");
        }
    }
}
