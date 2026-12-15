using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Faolline.GraphLocalization.Unity.Tests
{
    /// <summary>
    /// Unity 6.7 can convert a project's tables to its built-in localization. The databases it installs instead answer
    /// differently: a string table lists only the keys filled in ITS locale, and an asset table is never returned.
    /// The fakes below reproduce both, so this runs on every supported Unity version.
    /// </summary>
    public class ConvertedTablesReadTests
    {
        private const string Collection = "D1_Text";

        private readonly List<Object> _created = new List<Object>();
        private readonly ResourceManager _operations = new ResourceManager();
        private Locale _fr;
        private Locale _en;

        [SetUp]
        public void SetUp()
        {
            _en = Locale.CreateLocale("en");
            _fr = Locale.CreateLocale("fr");
            _created.Add(_en);
            _created.Add(_fr);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
            _operations.Dispose();
        }

        private sealed class PerLocaleStringDatabase : LocalizedStringDatabase
        {
            public ResourceManager Operations;
            public string Selected;
            public readonly Dictionary<string, StringTable> Tables = new Dictionary<string, StringTable>();
            public readonly List<string> Opened = new List<string>();

            public override AsyncOperationHandle<StringTable> GetTableAsync(TableReference tableReference, Locale locale = null)
            {
                var code = locale != null ? locale.Identifier.Code : Selected;
                Opened.Add(code);
                Tables.TryGetValue(code, out var table);
                return Operations.CreateCompletedOperation(table, null);
            }
        }

        private sealed class NoTableAssetDatabase : LocalizedAssetDatabase
        {
            public ResourceManager Operations;
            public readonly Dictionary<string, Object> Assets = new Dictionary<string, Object>();

            public override AsyncOperationHandle<AssetTable> GetTableAsync(TableReference tableReference, Locale locale = null)
                => Operations.CreateCompletedOperation<AssetTable>(null, null);

            public override AsyncOperationHandle<TObject> GetLocalizedAssetAsync<TObject>(TableReference tableReference,
                TableEntryReference tableEntryReference, Locale locale = null,
                FallbackBehavior fallbackBehavior = FallbackBehavior.UseProjectSettings)
            {
                Assets.TryGetValue(tableEntryReference.Key, out var asset);
                return Operations.CreateCompletedOperation(asset as TObject, null);
            }
        }

        private StringTable Table(Locale locale, params (string key, string value)[] entries)
        {
            var shared = ScriptableObject.CreateInstance<SharedTableData>();
            var table = ScriptableObject.CreateInstance<StringTable>();
            _created.Add(shared);
            _created.Add(table);
            table.SharedData = shared;
            table.LocaleIdentifier = locale.Identifier;
            foreach (var (key, value) in entries) table.AddEntry(key, value);
            return table;
        }

        private PerLocaleStringDatabase Strings(StringTable en, StringTable fr)
        {
            var db = new PerLocaleStringDatabase { Operations = _operations, Selected = "fr" };
            if (en != null) db.Tables["en"] = en;
            if (fr != null) db.Tables["fr"] = fr;
            return db;
        }

        private bool Read(PerLocaleStringDatabase db, bool converted, string key, out string value)
            => UnityStringTableReader.TryRead(db, new[] { _en, _fr }, converted, Collection, key, out value);

        [Test]
        public void Converted_TranslatedKey_IsTheSelectedLocaleText()
        {
            var db = Strings(Table(_en, ("line", "Hello")), Table(_fr, ("line", "Bonjour")));

            Assert.IsTrue(Read(db, converted: true, "line", out var value));
            Assert.AreEqual("Bonjour", value);
        }

        [Test]
        public void Converted_UntranslatedKey_FallsBackToAnotherLocale()
        {
            var db = Strings(Table(_en, ("line", "Hello")), Table(_fr, ("other", "Autre")));

            Assert.IsTrue(Read(db, converted: true, "line", out var value));
            Assert.AreEqual("Hello", value);
        }

        [Test]
        public void Converted_NoTableForTheSelectedLocale_FallsBackToAnotherLocale()
        {
            var db = Strings(Table(_en, ("line", "Hello")), null);

            Assert.IsTrue(Read(db, converted: true, "line", out var value));
            Assert.AreEqual("Hello", value);
        }

        [Test]
        public void Converted_KeyInNoLocale_IsNotDefined()
        {
            var db = Strings(Table(_en, ("other", "Other")), Table(_fr, ("other", "Autre")));

            Assert.IsFalse(Read(db, converted: true, "line", out _));
        }

        [Test]
        public void NotConverted_UnknownKey_OpensOnlyTheSelectedLocale()
        {
            var db = Strings(Table(_en, ("other", "Other")), Table(_fr, ("other", "Autre")));

            Assert.IsFalse(Read(db, converted: false, "line", out _));
            CollectionAssert.AreEqual(new[] { "fr" }, db.Opened, "a probed miss must not load every language");
        }

        [Test]
        public void Converted_Asset_IsFoundWithoutItsTable()
        {
            var clip = AudioClip.Create("voice", 1, 1, 8000, false);
            _created.Add(clip);
            var db = new NoTableAssetDatabase { Operations = _operations };
            db.Assets["line"] = clip;

            Assert.IsTrue(UnityAssetTableReader.TryRead<AudioClip>(db, converted: true, "D1_Audio", "line", out var found));
            Assert.AreSame(clip, found);
            Assert.IsFalse(UnityAssetTableReader.TryRead<AudioClip>(db, converted: true, "D1_Audio", "missing", out _));
        }
    }
}
