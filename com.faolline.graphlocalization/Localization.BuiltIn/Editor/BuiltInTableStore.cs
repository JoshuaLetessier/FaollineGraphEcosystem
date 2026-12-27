using System;
using System.Collections.Generic;
using System.Linq;
using Faolline.GraphLocalization.Editor;
using Faolline.GraphLogging;
using Unity.Localization;
using Unity.Localization.Editor;
using Unity.Localization.Providers;
using UnityEditor;
using UnityLocalizationSettings = Unity.Localization.LocalizationSettings;

namespace Faolline.GraphLocalization.BuiltIn.Editor
{
    /// <summary>
    /// The Resource Tables of Unity 6.7's built-in localization. Unity has one kind of table there, holding texts and
    /// assets alike; which kind a collection is comes from the name the build gave it.
    /// </summary>
    internal sealed class BuiltInTableStore : ITableStore
    {
        public UnityLocalizationBackend Backend => UnityLocalizationBackend.BuiltIn;
        public bool IsInUse => Settings != null;
        public bool SupportsTakes => true;
        public string CollectionsRoot => "Assets/Localization/ResourceTables";

        private static UnityLocalizationSettings Settings => LocalizationEditorSettings.ActiveSettings;

        public IReadOnlyList<string> LocaleCodes
        {
            get
            {
                var settings = Settings;
                return settings == null
                    ? new List<string>()
                    : settings.AvailableLocales.Where(l => l != null).Select(l => l.Code).ToList();
            }
        }

        public string ProjectLocaleCode
        {
            get
            {
                var settings = Settings;
                return settings != null ? settings.ProjectLocale?.Code : null;
            }
        }

        public IReadOnlyList<ITableCollection> Collections(TableKind kind)
            => LocalizationEditorSettings.GetCollections()
                .Where(c => c.SharedData != null && KindOf(c) == kind)
                .Select(c => (ITableCollection)new Collection(c, kind)).ToList();

        public ITableCollection Find(TableKind kind, string name)
        {
            var collection = LocalizationEditorSettings.GetCollection(name);
            return collection != null && collection.SharedData != null ? new Collection(collection, kind) : null;
        }

        public IReadOnlyList<UnityEngine.AudioClip> DirectlyReferencedSounds()
            => Settings == null
                ? new List<UnityEngine.AudioClip>()
                : LocalizationEditorSettings.GetCollections()
                    .Where(c => c.SharedData != null)
                    .SelectMany(c => c.Tables)
                    .SelectMany(t => t.Entries)
                    .Select(e => (e as AssetEntry)?.DirectAsset as UnityEngine.AudioClip)
                    .Where(clip => clip != null)
                    .Distinct()
                    .ToList();

        private static TableKind KindOf(ResourceTableCollection collection)
        {
            var name = collection.TableCollectionName;
            if (name == LocalizationTableNames.TextCollection(WithoutSuffix(name))) return TableKind.Text;
            foreach (var (_, typeName) in LocalizationTableNames.AssetTypes)
                if (name == LocalizationTableNames.AssetCollection(WithoutSuffix(name), typeName)) return TableKind.Asset;
            return collection.Tables.Any(t => t != null && t.Entries.Any(e => e is IAssetEntry)) ? TableKind.Asset : TableKind.Text;
        }

        private static string WithoutSuffix(string name)
        {
            var i = name.LastIndexOf('_');
            return i > 0 ? name.Substring(0, i) : name;
        }

        public ITableCollection Create(TableKind kind, string name, string parentFolder, ITableCollection sibling)
        {
            var settings = Settings;
            if (settings == null) return null;

            var model = sibling is Collection built ? built.Source : null;
            if (model != null && TableBuild.IsUnderResources(TableBuild.FolderOf(sibling.AssetPath)))
                parentFolder = TableBuild.FolderOf(TableBuild.FolderOf(sibling.AssetPath));

            // Unity would number the folder, and name the collection after it.
            var folder = $"{parentFolder}/{name}";
            if (AssetDatabase.IsValidFolder(folder) && !System.IO.Directory.EnumerateFileSystemEntries(folder).Any())
                AssetDatabase.DeleteAsset(folder);

            ResourceTableCollection collection;
            var selected = settings.SelectedProvider;
            try
            {
                if (model != null) settings.SelectedProvider = model;
                collection = LocalizationEditorSettings.CreateCollection(parentFolder, name);
            }
            finally { settings.SelectedProvider = selected; }
            if (collection == null) return null;

            if (collection.TableCollectionName != name)
            {
                collection.SharedData.TableCollectionName = name;
                EditorUtility.SetDirty(collection.SharedData);
                AssetDatabase.SaveAssetIfDirty(collection.SharedData);
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(collection)); // Unity registers the new name
            }
            EditorUtility.SetDirty(settings);
            return new Collection(collection, kind);
        }

        private sealed class Collection : ITableCollection
        {
            private readonly ResourceTableCollection _collection;
            private readonly TableKind _kind;

            public Collection(ResourceTableCollection collection, TableKind kind)
            {
                _collection = collection;
                _kind = kind;
            }

            /// <summary>The content source serving the tables, or null when it is not in the settings.</summary>
            public IAssetProvider Source
            {
                get
                {
                    var settings = Settings;
                    return settings == null ? null
                        : settings.Database.AssetProvider.Providers.FirstOrDefault(p => p != null && p.Id == _collection.ProviderId);
                }
            }

            private SharedTableData Shared => _collection.SharedData;
            private IEnumerable<ResourceTable> Tables => _collection.Tables.Where(t => t != null);
            private ResourceTable Table(string locale) => _collection.GetTable(new LocaleIdentifier(locale));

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

            public string ReadProblem
            {
                get
                {
                    var source = Source;
                    if (source == null)
                        return $"its Content Source ({_collection.ProviderId}) is not in Project Settings ▸ Localization; add it there";
                    return source is ISynchronousAssetProvider
                        ? null
                        : $"its Content Source ({source.GetType().Name}) only loads asynchronously, and graph texts are read at once; " +
                          "choose Direct References, Resources or Addressables in the collection's inspector";
                }
            }

            public IReadOnlyList<string> Keys
                => Shared.Entries.Where(e => e != null && !string.IsNullOrEmpty(e.Key)).Select(e => e.Key).ToList();

            public bool HasKey(string key) => Shared.GetEntry(key) != null;

            public bool EnsureKey(string key)
            {
                var entry = Shared.GetEntry(key) ?? Shared.AddKey(key);
                if (entry == null) return false;
                if (_kind == TableKind.Asset && Tables.All(t => t.GetEntry(entry.Id) == null))
                    foreach (var table in Tables) table.AddEntry(NewAssetEntry(entry.Id));
                return true;
            }

            // The entry type decides how the asset is loaded; Unity's own window picks it by content source too.
            private IResourceEntry NewAssetEntry(long id)
            {
                var model = Tables.SelectMany(t => t.Entries).FirstOrDefault(e => e is IAssetEntry)?.GetType();
                if (model == null && Source?.GetType().Name == "AddressablesProvider")
                    model = Type.GetType("UnityEngine.Localization.Addressables.AddressablesAssetEntry, Unity.Localization");
                return model != null && model.GetConstructor(new[] { typeof(long) }) != null
                    ? (IResourceEntry)Activator.CreateInstance(model, id)
                    : new AssetEntry(id);
            }

            public void RemoveKey(string key)
            {
                var entry = Shared.GetEntry(key);
                if (entry == null) return;
                foreach (var table in Tables) table.RemoveEntry(entry.Id);
                Shared.RemoveKey(key);
            }

            public IReadOnlyList<string> Locales => Tables.Select(t => t.LocaleIdentifier.Code).ToList();

            public void AddLocale(string locale)
                => LocalizationEditorSettings.AddTable(_collection, Settings.GetLocale(new LocaleIdentifier(locale)));

            public string GetText(string locale, string key)
            {
                var table = Table(locale);
                var entry = table != null ? table.GetEntry<StringEntry>(key) : null;
                return entry == null ? null : entry.Value ?? string.Empty;
            }

            public void SetText(string locale, string key, string value)
            {
                var table = Table(locale);
                if (table != null) table.AddStringEntry(key, value);
            }

            public UnityEngine.Object GetAsset(string locale, string key)
            {
                var table = Table(locale);
                switch (table != null ? table.GetEntry(key) : null)
                {
                    case AssetEntry direct:
                        return direct.DirectAsset;
                    case ResourceAssetEntry resource:
                        return resource.TryLoadAsset(out var asset) ? asset : null;
                    case AssetEntryBase<string> addressable:
                        return FromGuidAddress(addressable.Default);
                    default:
                        return null;
                }
            }

            public void SetAsset(string locale, string key, UnityEngine.Object asset)
            {
                var table = Table(locale);
                var shared = Shared.GetEntry(key);
                if (table == null || shared == null) return;

                var entry = table.GetEntry(shared.Id);
                if (!(entry is IAssetEntry))
                {
                    if (asset == null) return;
                    table.AddEntry(entry = NewAssetEntry(shared.Id));
                }
                switch (entry)
                {
                    case AssetEntry direct:
                        direct.DirectAsset = asset;
                        break;
                    case ResourceAssetEntry resource when asset == null || ResourcesAddress(asset) != null:
                        resource.Default = ResourcesAddress(asset);
                        break;
                    case ResourceAssetEntry resource: // the new asset is outside Resources: this cell references it directly
                        var replacement = new AssetEntry(shared.Id) { DirectAsset = asset };
                        foreach (var item in resource.Metadata.Entries) replacement.Metadata.AddMetadata(item);
                        table.AddEntry(replacement);
                        break;
                    case AssetEntryBase<string> addressable:
                        addressable.Default = ToGuidAddress(asset);
                        if (asset != null) MarkAddressable(asset, table.LocaleIdentifier);
                        break;
                }
            }

            private static string ResourcesAddress(UnityEngine.Object asset)
            {
                const string folder = "/Resources/";
                var path = AssetDatabase.GetAssetPath(asset);
                var i = string.IsNullOrEmpty(path) ? -1 : path.LastIndexOf(folder, StringComparison.OrdinalIgnoreCase);
                if (i < 0) return null;
                var address = System.IO.Path.ChangeExtension(path.Substring(i + folder.Length), null);
                return AssetDatabase.IsSubAsset(asset) ? $"{address}[{asset.name}]" : address;
            }

            private static string ToGuidAddress(UnityEngine.Object asset)
            {
                var path = AssetDatabase.GetAssetPath(asset);
                if (string.IsNullOrEmpty(path)) return null;
                var guid = AssetDatabase.AssetPathToGUID(path);
                return AssetDatabase.IsSubAsset(asset) ? $"{guid}[{asset.name}]" : guid;
            }

            // Not public in com.unity.localization, whose table window does this when an asset is assigned there.
            private static void MarkAddressable(UnityEngine.Object asset, LocaleIdentifier locale)
            {
                var mark = Type.GetType("UnityEditor.Localization.Addressables.AddressablesAssetMarker, Unity.Localization.Editor")
                    ?.GetMethod("Mark", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(UnityEngine.Object), typeof(LocaleIdentifier) }, null);
                if (mark != null) mark.Invoke(null, new object[] { asset, locale });
                else
                    Logging.Warning("GraphLocalization.Validation", $"'{asset.name}' could not be marked Addressable: " +
                        "tick Addressable in its inspector, or the game cannot load it.");
            }

            // An Addressables entry stores "guid" or "guid[sub-asset name]".
            private static UnityEngine.Object FromGuidAddress(string address)
            {
                if (string.IsNullOrEmpty(address)) return null;
                int bracket = address.IndexOf('[');
                var path = AssetDatabase.GUIDToAssetPath(bracket < 0 ? address : address.Substring(0, bracket));
                if (string.IsNullOrEmpty(path)) return null;
                if (bracket < 0) return AssetDatabase.LoadMainAssetAtPath(path);
                var name = address.Substring(bracket + 1).TrimEnd(']');
                return AssetDatabase.LoadAllAssetsAtPath(path).FirstOrDefault(a => a != null && a.name == name);
            }

            public string GetNote(string key) => Shared.GetEntry(key)?.Metadata.GetMetadata<Comment>()?.CommentText;

            public void SetNote(string key, string note)
            {
                var metadata = Shared.GetEntry(key)?.Metadata;
                if (metadata == null) return;
                var comment = metadata.GetMetadata<Comment>();
                if (string.IsNullOrEmpty(note))
                {
                    if (comment != null) metadata.RemoveMetadata(comment);
                    return;
                }
                if (comment == null) metadata.AddMetadata(comment = new Comment());
                comment.CommentText = note;
            }

            public VoiceTake GetTake(string locale, string key)
            {
                var table = Table(locale);
                var take = table != null ? table.GetEntry(key)?.Metadata.GetMetadata<VoiceTakeMetadata>() : null;
                return take == null ? null : new VoiceTake { State = take.State, RecordedText = take.RecordedText };
            }

            public void SetTake(string locale, string key, VoiceTake take)
            {
                var table = Table(locale);
                var metadata = table != null ? table.GetEntry(key)?.Metadata : null;
                if (metadata == null) return;
                var existing = metadata.GetMetadata<VoiceTakeMetadata>();
                if (take == null)
                {
                    if (existing != null) metadata.RemoveMetadata(existing);
                    return;
                }
                if (existing == null) metadata.AddMetadata(existing = new VoiceTakeMetadata());
                existing.State = take.State;
                existing.RecordedText = take.RecordedText;
            }

            public void MarkDirty()
            {
                EditorUtility.SetDirty(_collection);
                EditorUtility.SetDirty(Shared);
                foreach (var table in Tables) EditorUtility.SetDirty(table);
            }
        }
    }
}
