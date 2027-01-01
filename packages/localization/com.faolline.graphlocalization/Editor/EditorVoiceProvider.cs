using System;
using UnityEngine;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// Reads voices straight from the localization tables, outside Play mode: an editor Run hears the voices as they are
    /// in the project, in the language asked for at each line. Follows no fallback language, so a missing voice is heard
    /// as missing.
    /// </summary>
    public sealed class EditorVoiceProvider : ILocalizedAssetProvider, ITableScopedLocalizedAssetProvider
    {
        private readonly Func<string> _locale;
        private readonly ITableStore _store;

        /// <param name="locale">The locale code to read; null or empty is silence.</param>
        public EditorVoiceProvider(Func<string> locale) : this(locale, TableStores.Active) { }

        internal EditorVoiceProvider(Func<string> locale, ITableStore store)
        {
            _locale = locale;
            _store = store;
        }

        /// <summary>Always null: a voice is only looked up in its own graph's table.</summary>
        public T ResolveAsset<T>(string key) where T : UnityEngine.Object => null;

        public T ResolveAssetInTable<T>(string table, string key) where T : UnityEngine.Object
        {
            var locale = _locale();
            if (_store == null || typeof(T) != typeof(AudioClip) || string.IsNullOrEmpty(table) || string.IsNullOrEmpty(locale)) return null;
            return _store.Find(TableKind.Asset, LocalizationTableNames.AssetCollection(table, "Audio"))?.GetAsset(locale, key) as T;
        }
    }
}
