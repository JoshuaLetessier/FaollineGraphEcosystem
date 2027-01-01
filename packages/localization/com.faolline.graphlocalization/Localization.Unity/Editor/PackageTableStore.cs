using System.Collections.Generic;
using System.Linq;
using Faolline.GraphLocalization.Editor;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;
using UnityLocalizationSettings = UnityEngine.Localization.Settings.LocalizationSettings;

namespace Faolline.GraphLocalization.Unity.Editor
{
    /// <summary>The String and Asset Tables of the <c>com.unity.localization</c> package.</summary>
    internal sealed class PackageTableStore : ITableStore
    {
        public UnityLocalizationBackend Backend => UnityLocalizationBackend.Package;

        public bool IsInUse
        {
            get
            {
#if GRAPHLOCALIZATION_UNITY_LOCALIZATION_2 && GRAPHLOCALIZATION_BUILTIN_LOCALIZATION
                if (UnityEditor.Localization.Upgrade.UpgradeState.HasUpgraded) return false;
#endif
                return LocalizationEditorSettings.ActiveLocalizationSettings != null;
            }
        }

        public bool SupportsTakes => false;

        public string CollectionsRoot => "Assets/Localization/Collections";

        public IReadOnlyList<string> LocaleCodes
        {
            get
            {
                var locales = LocalizationEditorSettings.GetLocales();
                return locales == null
                    ? new List<string>()
                    : locales.Where(l => l != null).Select(l => l.Identifier.Code).ToList();
            }
        }

        public string ProjectLocaleCode
        {
            get
            {
                try { return UnityLocalizationSettings.ProjectLocale?.Identifier.Code; }
                catch { return null; } // throws while the project has no settings
            }
        }

        public IReadOnlyList<ITableCollection> Collections(TableKind kind)
        {
            var all = kind == TableKind.Text
                ? LocalizationEditorSettings.GetStringTableCollections().Cast<LocalizationTableCollection>()
                : LocalizationEditorSettings.GetAssetTableCollections();
            return all.Where(c => c != null && c.SharedData != null).Select(c => (ITableCollection)new Collection(c)).ToList();
        }

        public ITableCollection Find(TableKind kind, string name)
            => Wrap(kind == TableKind.Text
                ? LocalizationEditorSettings.GetStringTableCollection(name)
                : (LocalizationTableCollection)LocalizationEditorSettings.GetAssetTableCollection(name));

        /// <summary>None: this system loads its assets through Addressables.</summary>
        public IReadOnlyList<UnityEngine.AudioClip> DirectlyReferencedSounds() => new List<UnityEngine.AudioClip>();

        public ITableCollection Create(TableKind kind, string name, string parentFolder, ITableCollection sibling)
            => Wrap(kind == TableKind.Text
                ? LocalizationEditorSettings.CreateStringTableCollection(name, $"{parentFolder}/{name}")
                : (LocalizationTableCollection)LocalizationEditorSettings.CreateAssetTableCollection(name, $"{parentFolder}/{name}"));

        private static ITableCollection Wrap(LocalizationTableCollection collection)
            => collection != null && collection.SharedData != null ? new Collection(collection) : null;

        private sealed class Collection : ITableCollection
        {
            private readonly LocalizationTableCollection _collection;

            public Collection(LocalizationTableCollection collection) => _collection = collection;

            private SharedTableData Shared => _collection.SharedData;

            private IEnumerable<LocalizationTable> Tables
                => _collection.Tables.Select(t => t.asset).Where(t => t != null);

            private LocalizationTable Table(string locale) => Tables.FirstOrDefault(t => t.LocaleIdentifier.Code == locale);

            public string Name => _collection.TableCollectionName;
            public string AssetPath => AssetDatabase.GetAssetPath(_collection);

            public IReadOnlyList<UnityEngine.Object> Files
            {
                get
                {
                    var files = new List<UnityEngine.Object> { Shared };
                    files.AddRange(Tables);
                    files.Add(_collection);
                    return files;
                }
            }

            public string ReadProblem => null;

            public IReadOnlyList<string> Keys
                => Shared.Entries.Where(e => e != null && !string.IsNullOrEmpty(e.Key)).Select(e => e.Key).ToList();

            public bool HasKey(string key) => Shared.GetEntry(key) != null;
            public bool EnsureKey(string key) => HasKey(key) || Shared.AddKey(key) != null;

            public void RemoveKey(string key)
            {
                var entry = Shared.GetEntry(key);
                if (entry == null) return;
                foreach (var table in Tables)
                {
                    if (table is StringTable text) { if (text.GetEntry(entry.Id) != null) text.RemoveEntry(entry.Id); }
                    else if (table is AssetTable asset) { if (asset.GetEntry(entry.Id) != null) asset.RemoveEntry(entry.Id); }
                }
                Shared.RemoveKey(entry.Id);
            }

            public IReadOnlyList<string> Locales => Tables.Select(t => t.LocaleIdentifier.Code).ToList();
            public void AddLocale(string locale) => _collection.AddNewTable(new UnityEngine.Localization.LocaleIdentifier(locale));

            public string GetText(string locale, string key)
            {
                var entry = (Table(locale) as StringTable)?.GetEntry(key);
                return entry == null ? null : entry.Value ?? string.Empty;
            }

            public void SetText(string locale, string key, string value)
            {
                if (!(Table(locale) is StringTable table)) return;
                var entry = table.GetEntry(key);
                if (entry == null) table.AddEntry(key, value);
                else entry.Value = value;
            }

            public UnityEngine.Object GetAsset(string locale, string key)
            {
                var entry = (Table(locale) as AssetTable)?.GetEntry(key);
                if (entry == null || entry.IsEmpty) return null;
                var path = AssetDatabase.GUIDToAssetPath(entry.Guid);
                if (string.IsNullOrEmpty(path)) return null;
                return entry.IsSubAsset
                    ? AssetDatabase.LoadAllAssetsAtPath(path).FirstOrDefault(a => a != null && a.name == entry.SubAssetName)
                    : AssetDatabase.LoadMainAssetAtPath(path);
            }

            public void SetAsset(string locale, string key, UnityEngine.Object asset)
            {
                if (!(_collection is AssetTableCollection assets) || !(Table(locale) is AssetTable table)) return;
                if (asset != null) assets.AddAssetToTable(table, key, asset);
                else if (table.GetEntry(key) is { IsEmpty: false }) assets.RemoveAssetFromTable(table, key);
            }

            public string GetNote(string key) => null;
            public void SetNote(string key, string note) { }
            public VoiceTake GetTake(string locale, string key) => null;
            public void SetTake(string locale, string key, VoiceTake take) { }

            public void MarkDirty()
            {
                EditorUtility.SetDirty(Shared);
                foreach (var table in Tables) EditorUtility.SetDirty(table);
            }
        }
    }
}
