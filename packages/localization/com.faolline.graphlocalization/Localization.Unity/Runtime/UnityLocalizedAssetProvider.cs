#if GRAPHLOCALIZATION_UNITY_LOCALIZATION
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Faolline.GraphLocalization.Unity
{
    /// <summary>
    /// <see cref="ILocalizedAssetProvider"/> backed by Unity Localization **Asset Tables**. Resolves an
    /// asset by the same key as the text, for the selected locale.
    /// <para>
    /// <b>Targeted lookup</b> (<see cref="ResolveAssetInTable{T}"/>): reads only the designated table's own asset
    /// collections (<c>{table}_Audio</c>, <c>{table}_Sprite</c>…). A table the manifest knows but that has no asset
    /// collection resolves to null without opening anything; a table the manifest doesn't know at all falls back to
    /// the classic lookup, reported once per table.
    /// </para>
    /// <para>
    /// <b>Classic lookup</b> (<see cref="ResolveAsset{T}"/>): searches the manifest's asset collections in order,
    /// caching key → collection.
    /// </para>
    /// Returns null when the key is unknown or the asset is unassigned for the active locale. Gated so projects
    /// without com.unity.localization take no dependency.
    /// </summary>
    public sealed class UnityLocalizedAssetProvider : ILocalizedAssetProvider, ITableScopedLocalizedAssetProvider,
        ILocaleScopedLocalizedAssetProvider
    {
        private readonly AssetTableLookup _lookup;

        /// <summary>Searches <paramref name="collectionNames"/> (the manifest's asset collections).</summary>
        [Preserve]
        public UnityLocalizedAssetProvider(IEnumerable<string> collectionNames)
            : this(collectionNames, null, new UnityAssetTableReader()) { }

        /// <summary>
        /// As above, also knowing the manifest's text collections — which lets a targeted lookup tell a known table
        /// without asset collections (null, nothing opened) from a table the build never produced (classic lookup).
        /// </summary>
        [Preserve]
        public UnityLocalizedAssetProvider(IEnumerable<string> collectionNames, IEnumerable<string> textCollectionNames)
            : this(collectionNames, textCollectionNames, new UnityAssetTableReader()) { }

        internal UnityLocalizedAssetProvider(IEnumerable<string> collectionNames, IEnumerable<string> textCollectionNames,
            IAssetTableReader reader)
            => _lookup = new AssetTableLookup(collectionNames, textCollectionNames, reader);

        /// <summary>How many distinct tables were looked up while absent from the manifest (each warned once).</summary>
        internal int UnknownTablesReported => _lookup.UnknownTablesReported;

        public T ResolveAsset<T>(string key) where T : Object => _lookup.ResolveAsset<T>(key);

        /// <summary>
        /// Resolves the asset for <paramref name="key"/> reading only <paramref name="table"/>'s asset collections.
        /// An empty table is the classic <see cref="ResolveAsset{T}"/>.
        /// </summary>
        public T ResolveAssetInTable<T>(string table, string key) where T : Object
            => _lookup.ResolveAssetInTable<T>(table, key);

        /// <summary>Resolves the asset for <paramref name="key"/> in <paramref name="locale"/> instead of the selected one.</summary>
        public T ResolveAssetInLocale<T>(string table, string key, string locale) where T : Object
            => _lookup.ResolveAssetInTable<T>(table, key, locale);
    }
}
#endif
