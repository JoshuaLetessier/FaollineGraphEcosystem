using System.Collections.Generic;
using System.Linq;
using Faolline.GraphLogging;
using Unity.Localization;
using UnityEngine.Scripting;
using UnityLocalizationSettings = Unity.Localization.LocalizationSettings;

namespace Faolline.GraphLocalization.BuiltIn
{
    /// <summary>
    /// <see cref="ILocalizationProvider"/> backed by the localization built into Unity 6.7 (Resource Tables). Same
    /// lookups as the <c>com.unity.localization</c> provider: a caller that knows the key's table reads only that
    /// collection, others search the manifest's collections in order.
    /// </summary>
    public sealed class BuiltInLocalizationProvider : ILocalizationProvider, ITableScopedLocalizationProvider
    {
        private readonly TextTableLookup _lookup;

        /// <summary>
        /// Searches <paramref name="collectionNames"/> (typically every text collection in the build manifest).
        /// <paramref name="fallbackCollectionName"/> is used only when the list is empty.
        /// </summary>
        [Preserve]
        public BuiltInLocalizationProvider(IEnumerable<string> collectionNames, string fallbackCollectionName = null)
            : this(collectionNames, fallbackCollectionName, new BuiltInTextTableReader()) { }

        internal BuiltInLocalizationProvider(IEnumerable<string> collectionNames, string fallbackCollectionName, IStringTableReader reader)
            => _lookup = new TextTableLookup(collectionNames, fallbackCollectionName, reader);

        public string CurrentLocale => UnityLocalizationSettings.SelectedLocale?.Code ?? "en";

        /// <summary>
        /// Selects a locale of the project. Also works from a boot script: Unity then keeps it instead of running its
        /// startup selectors.
        /// </summary>
        public void SetLocale(string locale)
        {
            if (string.IsNullOrEmpty(locale)) return;
            var settings = UnityLocalizationSettings.Instance;
            if (settings == null || settings.AvailableLocales.Count == 0)
            {
                Logging.Warning("GraphLocalization.Playback", $"SetLocale('{locale}') ignored: the project has no " +
                    "available locales (Project Settings ▸ Localization).");
                return;
            }
            var target = settings.GetLocale(new LocaleIdentifier(locale));
            if (target != null)
            {
                UnityLocalizationSettings.SelectedLocale = target;
                return;
            }
            Logging.Warning("GraphLocalization.Playback", $"SetLocale('{locale}') ignored: no such locale among the " +
                $"project's ({string.Join(", ", settings.AvailableLocales.Where(l => l != null).Select(l => l.Code))}).");
        }

        public string Resolve(string key, string locale) => _lookup.Resolve(key);

        /// <summary>
        /// Resolves <paramref name="key"/> reading only the collection of <paramref name="table"/>. A key missing from
        /// that table is the #key marker; a table absent from the manifest falls back to <see cref="Resolve"/>.
        /// </summary>
        public string ResolveInTable(string table, string key, string locale) => _lookup.ResolveInTable(table, key);
    }
}
