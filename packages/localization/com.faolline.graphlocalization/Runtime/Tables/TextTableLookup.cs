using System.Collections.Generic;
using Faolline.GraphLogging;

namespace Faolline.GraphLocalization
{
    /// <summary>
    /// Finds a key's text among the build manifest's collections, for either of Unity's localization systems.
    /// Both lookups return the #key marker when no collection contains the key.
    /// </summary>
    internal sealed class TextTableLookup
    {
        private readonly List<string> _collections = new List<string>();
        private readonly HashSet<string> _collectionSet = new HashSet<string>();
        private readonly Dictionary<string, string> _keyToCollection = new Dictionary<string, string>();
        private readonly HashSet<string> _unknownTablesReported = new HashSet<string>();
        private readonly IStringTableReader _reader;
        private bool _warnedNoCollections;

        /// <param name="fallbackCollection">Used only when <paramref name="collections"/> is empty.</param>
        public TextTableLookup(IEnumerable<string> collections, string fallbackCollection, IStringTableReader reader)
        {
            _reader = reader;
            if (collections != null)
                foreach (var c in collections)
                    if (!string.IsNullOrEmpty(c) && _collectionSet.Add(c)) _collections.Add(c);
            if (_collections.Count == 0 && !string.IsNullOrEmpty(fallbackCollection) && _collectionSet.Add(fallbackCollection))
                _collections.Add(fallbackCollection);
        }

        /// <summary>How many distinct tables were looked up while absent from the manifest (each warned once).</summary>
        public int UnknownTablesReported => _unknownTablesReported.Count;

        /// <summary>Searches the collections in manifest order and caches which one holds each key.</summary>
        public string Resolve(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            if (_collections.Count == 0 && !_warnedNoCollections)
            {
                _warnedNoCollections = true;
                Logging.Warning("GraphLocalization.Playback", "The localization manifest has no table collections to " +
                    "search. Run Faolline ▸ Localization ▸ Build All Tables to (re)generate the manifest.");
            }

            // Fast path: a collection already known to hold this key.
            if (_keyToCollection.TryGetValue(key, out var cached) && _reader.TryRead(cached, key, out var cachedValue))
                return string.IsNullOrEmpty(cachedValue) ? $"#{key}" : cachedValue;

            foreach (var collection in _collections)
            {
                if (!_reader.TryRead(collection, key, out var value)) continue;
                _keyToCollection[key] = collection;
                return string.IsNullOrEmpty(value) ? $"#{key}" : value;
            }
            return $"#{key}";
        }

        /// <summary>
        /// Reads only the collection of <paramref name="table"/> (<see cref="LocalizationTableNames.TextCollection"/>),
        /// so unrelated tables are never loaded. An empty table is the classic <see cref="Resolve"/>; a table absent
        /// from the manifest (e.g. a graph renamed "X(Clone)" by Instantiate) falls back to it too, reported once per
        /// table.
        /// </summary>
        public string ResolveInTable(string table, string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (string.IsNullOrEmpty(table)) return Resolve(key);

            var collection = LocalizationTableNames.TextCollection(table);
            if (!_collectionSet.Contains(collection))
            {
                if (_unknownTablesReported.Add(table))
                    Logging.Warning("GraphLocalization.Playback",
                        $"Table '{table}' is not in the localization manifest (renamed or cloned graph, " +
                        "or tables not rebuilt). Searching every table instead — run Faolline ▸ Localization ▸ Build All " +
                        "Tables, and look graphs up by their asset name.");
                return Resolve(key);
            }

            return _reader.TryRead(collection, key, out var value) && !string.IsNullOrEmpty(value) ? value : $"#{key}";
        }
    }
}
