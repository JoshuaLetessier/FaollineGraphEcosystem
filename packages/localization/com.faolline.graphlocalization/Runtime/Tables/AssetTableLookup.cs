using System.Collections.Generic;
using Faolline.GraphLogging;

namespace Faolline.GraphLocalization
{
    /// <summary>
    /// Finds a key's localized asset among the build manifest's asset collections, for either of Unity's localization
    /// systems. Returns null when the key is unknown or the asset is unassigned for the requested locale (none given: the
    /// active one).
    /// </summary>
    internal sealed class AssetTableLookup
    {
        private readonly List<string> _collections = new List<string>();
        private readonly HashSet<string> _collectionSet = new HashSet<string>();
        private readonly HashSet<string> _textCollections = new HashSet<string>();
        private readonly Dictionary<string, string> _keyToCollection = new Dictionary<string, string>();
        private readonly HashSet<string> _unknownTablesReported = new HashSet<string>();
        private readonly IAssetTableReader _reader;

        /// <param name="textCollections">
        /// The manifest's text collections: they let a targeted lookup tell a known table without asset collections
        /// (null, nothing opened) from a table the build never produced (classic lookup).
        /// </param>
        public AssetTableLookup(IEnumerable<string> collections, IEnumerable<string> textCollections, IAssetTableReader reader)
        {
            _reader = reader;
            if (collections != null)
                foreach (var c in collections)
                    if (!string.IsNullOrEmpty(c) && _collectionSet.Add(c)) _collections.Add(c);
            if (textCollections != null)
                foreach (var c in textCollections)
                    if (!string.IsNullOrEmpty(c)) _textCollections.Add(c);
        }

        /// <summary>How many distinct tables were looked up while absent from the manifest (each warned once).</summary>
        public int UnknownTablesReported => _unknownTablesReported.Count;

        /// <summary>Searches the manifest's asset collections in order, caching which one holds each key.</summary>
        public T ResolveAsset<T>(string key, string locale = null) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(key)) return null;

            if (_keyToCollection.TryGetValue(key, out var cached) && _reader.TryRead<T>(cached, key, locale, out var cachedAsset))
                return cachedAsset;

            foreach (var collection in _collections)
            {
                if (!_reader.TryRead<T>(collection, key, locale, out var asset)) continue;
                _keyToCollection[key] = collection;
                return asset;
            }
            return null;
        }

        /// <summary>
        /// Resolves the asset for <paramref name="key"/> reading only <paramref name="table"/>'s asset collections.
        /// An empty table is the classic <see cref="ResolveAsset{T}"/>.
        /// </summary>
        public T ResolveAssetInTable<T>(string table, string key, string locale = null) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (string.IsNullOrEmpty(table)) return ResolveAsset<T>(key, locale);

            bool anyCandidate = false;
            foreach (var (_, typeName) in LocalizationTableNames.AssetTypes)
            {
                var collection = LocalizationTableNames.AssetCollection(table, typeName);
                if (!_collectionSet.Contains(collection)) continue;
                anyCandidate = true;
                if (_reader.TryRead<T>(collection, key, locale, out var asset)) return asset;
            }
            if (anyCandidate) return null;

            // No asset collection for this table: a known table simply has no localized assets. Only a table the
            // manifest has never heard of (renamed/cloned graph, stale build) falls back to the classic lookup.
            if (_textCollections.Count == 0 || _textCollections.Contains(LocalizationTableNames.TextCollection(table)))
                return null;

            if (_unknownTablesReported.Add(table))
                Logging.Warning("GraphLocalization.Playback",
                    $"Table '{table}' is not in the localization manifest (renamed or cloned graph, " +
                    "or tables not rebuilt). Searching every asset table instead — run Faolline ▸ Localization ▸ Build " +
                    "All Tables, and look graphs up by their asset name.");
            return ResolveAsset<T>(key, locale);
        }
    }
}
