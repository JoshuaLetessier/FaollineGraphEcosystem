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
    /// A throwaway folder with unique names over one of Unity's localization systems, so the project's own tables are
    /// never touched.
    /// </summary>
    public abstract class TableStoreFixture
    {
        protected string _csvPath;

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

        protected const int Audio = 1 << 1;

        internal ITableCollection Voices(string graph)
            => Store.Find(TableKind.Asset, LocalizationTableNames.AssetCollection(graph, "Audio"));

        protected string Voice(string graph, string locale, string key = "line")
        {
            var asset = Voices(graph).GetAsset(locale, key);
            return asset != null ? asset.name : null;
        }

        protected AudioClip Clip(string name)
        {
            var clip = AudioClip.Create(name, 8, 1, 8000, false);
            AssetDatabase.CreateAsset(clip, $"{Root}/{name}.asset");
            return clip;
        }
    }
}
