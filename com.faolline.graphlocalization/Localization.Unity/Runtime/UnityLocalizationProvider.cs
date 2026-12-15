#if GRAPHLOCALIZATION_UNITY_LOCALIZATION
using System.Collections.Generic;
using UnityEngine.Scripting;
using UnityLocalizationSettings = UnityEngine.Localization.Settings.LocalizationSettings;

namespace Faolline.GraphLocalization.Unity
{
    /// <summary>
    /// <see cref="ILocalizationProvider"/> backed by Unity's com.unity.localization String Tables.
    /// Keys are spread across per-graph and per-group collections (good for translators, and for packaging
    /// tables separately, e.g. one Addressables group per chapter).
    /// <para>
    /// <b>Targeted lookup</b> (<see cref="ResolveInTable"/>): a caller that knows the key's table — a dialogue's
    /// graph, a speaker's group, a quest's graph — reads ONLY that collection, so unrelated tables are never
    /// loaded. A table absent from the build manifest (e.g. a graph renamed "X(Clone)" by Instantiate) falls back
    /// to the classic lookup, reported once per table.
    /// </para>
    /// <para>
    /// <b>Classic lookup</b> (<see cref="Resolve"/>): searches the manifest's collections in order and caches which
    /// collection holds each key.
    /// </para>
    /// Both return the #key fallback when no collection contains the key. Lives in a gated assembly so projects
    /// without com.unity.localization take no dependency.
    /// </summary>
    public sealed class UnityLocalizationProvider : ILocalizationProvider, ITableScopedLocalizationProvider
    {
        private readonly TextTableLookup _lookup;

        /// <summary>
        /// Searches <paramref name="collectionNames"/> (typically every collection in the build manifest).
        /// <paramref name="fallbackCollectionName"/> is used only when the list is empty (back-compat).
        /// </summary>
        [Preserve]
        public UnityLocalizationProvider(IEnumerable<string> collectionNames, string fallbackCollectionName = null)
            : this(collectionNames, fallbackCollectionName, new UnityStringTableReader()) { }

        /// <summary>Back-compat single-collection constructor.</summary>
        public UnityLocalizationProvider(string tableCollectionName) : this(null, tableCollectionName) { }

        internal UnityLocalizationProvider(IEnumerable<string> collectionNames, string fallbackCollectionName, IStringTableReader reader)
            => _lookup = new TextTableLookup(collectionNames, fallbackCollectionName, reader);

        /// <summary>How many distinct tables were looked up while absent from the manifest (each warned once).</summary>
        internal int UnknownTablesReported => _lookup.UnknownTablesReported;

        // Unity Localization loads its locales asynchronously: before initialization completes,
        // AvailableLocales is empty and SelectedLocale null — an early SetLocale used to no-op SILENTLY
        // (worst in a player build, where a locale set from a boot script simply never applied). We block
        // once on the initialization handle (the documented synchronous pattern) before touching locales.
        private bool _initAttempted;

        private void EnsureInitialized()
        {
            if (_initAttempted) return;
            _initAttempted = true;
            try { UnityLocalizationSettings.InitializationOperation.WaitForCompletion(); }
            catch (System.Exception e)
            {
                Faolline.GraphLogging.Logging.Warning("GraphLocalization.Playback",
                    $"Unity Localization failed to initialize: {e.Message}. " +
                    "Locale queries/changes may not apply.");
            }
        }

        public string CurrentLocale
        {
            get
            {
                EnsureInitialized();
                var locale = UnityLocalizationSettings.SelectedLocale;
                return locale != null ? locale.Identifier.Code : "en";
            }
        }

        public void SetLocale(string locale)
        {
            if (string.IsNullOrEmpty(locale)) return;
            EnsureInitialized();
            var available = UnityLocalizationSettings.AvailableLocales;
            if (available == null || available.Locales == null || available.Locales.Count == 0)
            {
                Faolline.GraphLogging.Logging.Warning("GraphLocalization.Playback",
                    $"SetLocale('{locale}') ignored: Unity Localization has no available " +
                    "locales (initialization failed, or no locales are configured in Project Settings ▸ " +
                    "Localization).");
                return;
            }
            var target = available.GetLocale(new UnityEngine.Localization.LocaleIdentifier(locale));
            if (target != null)
            {
                UnityLocalizationSettings.SelectedLocale = target;
                return;
            }
            var codes = new List<string>();
            foreach (var l in available.Locales)
                if (l != null) codes.Add(l.Identifier.Code);
            Faolline.GraphLogging.Logging.Warning("GraphLocalization.Playback",
                $"SetLocale('{locale}') ignored: no such locale among the project's " +
                $"({string.Join(", ", codes)}).");
        }

        public string Resolve(string key, string locale) => _lookup.Resolve(key);

        /// <summary>
        /// Resolves <paramref name="key"/> reading only the collection of <paramref name="table"/>
        /// (<see cref="LocalizationTableNames.TextCollection"/>). A key missing from that table is the #key marker —
        /// no other collection is opened. An empty table is the classic <see cref="Resolve"/>; a table absent from
        /// the manifest falls back to it too, reported once per table.
        /// </summary>
        public string ResolveInTable(string table, string key, string locale) => _lookup.ResolveInTable(table, key);
    }
}
#endif
