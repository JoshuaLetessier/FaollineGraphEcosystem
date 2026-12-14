using System;
using System.Collections.Generic;
using System.Linq;
using Faolline.GraphLocalization.Editor;

namespace Faolline.GraphLocalization.Unity.Editor
{
    /// <summary>
    /// Script entry points kept for projects that call them directly: each builds or reads whichever of Unity's
    /// localization systems the project uses (<see cref="TableStores.Active"/>). The rules live in
    /// <see cref="TableBuild"/>; <i>Build All Tables</i> does not go through here.
    /// </summary>
    public static class UnityLocalizationSyncer
    {
        /// <summary>
        /// Builds the tables of one graph lib. Returns text collection names, a "|" separator, then asset
        /// collection names; empty when there is nothing to build or no locale.
        /// </summary>
        public static string[] SyncDatabase(string libName, LocalizationDatabase database,
            LocaleValidationMode validation, bool generateStringTables, bool generateAssetTables,
            string sourceLocaleCode = null)
            => Sync(TableStores.Active, libName, database, validation, generateStringTables, generateAssetTables,
                sourceLocaleCode, null);

        /// <summary>Same, in the package's tables and under an explicit collections root (tests use a throwaway one).</summary>
        internal static string[] SyncDatabase(string libName, LocalizationDatabase database,
            LocaleValidationMode validation, bool generateStringTables, bool generateAssetTables,
            string sourceLocaleCode, string collectionsRoot)
            => Sync(new PackageTableStore(), libName, database, validation, generateStringTables, generateAssetTables,
                sourceLocaleCode, collectionsRoot);

        private static string[] Sync(ITableStore store, string libName, LocalizationDatabase database,
            LocaleValidationMode validation, bool textTables, bool assetTables, string sourceLocaleCode, string root)
        {
            var built = TableBuild.Sync(store, libName, database, validation, textTables, assetTables, sourceLocaleCode, root);
            return built == null
                ? Array.Empty<string>()
                : built.TextCollections.Append("|").Concat(built.AssetCollections).ToArray();
        }

        /// <summary>
        /// The non-empty source-locale value of every key of <paramref name="database"/>, read from the collection
        /// the build files that key in (and from no other). Source locale resolved as by the build. Read-only.
        /// </summary>
        public static Dictionary<string, string> ReadSourceTexts(string libName, LocalizationDatabase database,
            string sourceLocaleCode)
            => TableBuild.ReadSourceTexts(TableStores.Active, libName, database, sourceLocaleCode);

        /// <summary>The project's locale codes, in their configured order (empty when none).</summary>
        public static string[] GetAvailableLocaleCodes() => TableStores.Active.LocaleCodes.ToArray();
    }
}
