using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Faolline.GraphLocalization.BuiltIn
{
    /// <summary>
    /// <see cref="ILocalizedAssetProvider"/> backed by the localization built into Unity 6.7. Resolves an asset by the
    /// same key as the text, for the selected locale; null when the key is unknown or the asset is unassigned.
    /// </summary>
    public sealed class BuiltInLocalizedAssetProvider : ILocalizedAssetProvider, ITableScopedLocalizedAssetProvider,
        ILocaleScopedLocalizedAssetProvider
    {
        private readonly AssetTableLookup _lookup;

        /// <summary>Searches <paramref name="collectionNames"/> (the manifest's asset collections).</summary>
        /// <param name="textCollectionNames">The manifest's text collections, to tell a table without assets from an unknown one.</param>
        [Preserve]
        public BuiltInLocalizedAssetProvider(IEnumerable<string> collectionNames, IEnumerable<string> textCollectionNames)
            : this(collectionNames, textCollectionNames, new BuiltInAssetTableReader()) { }

        internal BuiltInLocalizedAssetProvider(IEnumerable<string> collectionNames, IEnumerable<string> textCollectionNames,
            IAssetTableReader reader)
            => _lookup = new AssetTableLookup(collectionNames, textCollectionNames, reader);

        public T ResolveAsset<T>(string key) where T : Object => _lookup.ResolveAsset<T>(key);

        /// <summary>Resolves the asset for <paramref name="key"/> reading only <paramref name="table"/>'s asset collections.</summary>
        public T ResolveAssetInTable<T>(string table, string key) where T : Object
            => _lookup.ResolveAssetInTable<T>(table, key);

        /// <summary>Resolves the asset for <paramref name="key"/> in <paramref name="locale"/> instead of the selected one.</summary>
        public T ResolveAssetInLocale<T>(string table, string key, string locale) where T : Object
            => _lookup.ResolveAssetInTable<T>(table, key, locale);
    }
}
