using System;
using System.Collections.Generic;
using Faolline.GraphLogging;
using UnityEngine;

namespace Faolline.GraphLocalization
{
    /// <summary>
    /// Project-wide localization configuration asset. One per project, stored in Resources.
    /// </summary>
    public class LocalizationSettingsAsset : ScriptableObject
    {
        [Header("Provider")]
        [SerializeField, Tooltip("Project-wide localization backend.\n\n" +
            "• Csv: lightweight in-memory table, no external package.\n" +
            "• UnityLocalization: Unity's own tables (built into Unity 6.7, or the com.unity.localization package).")]
        private LocalizationMode _mode = LocalizationMode.Csv;

        [SerializeField, Tooltip("UnityLocalization mode: which tables Build All Tables generates.\n\n" +
            "• Text: String Tables only (classic).\n" +
            "• Asset: Asset Tables only (localized audio).\n" +
            "• Both: String + mirror Asset Tables.")]
        private UnityTableMode _unityTableMode = UnityTableMode.Text;

        [SerializeField, Tooltip("UnityLocalization mode: locale code of the SOURCE language — the language the " +
            "authored node/choice/speaker text is written in; the build pre-fills that locale's table column. " +
            "Empty: falls back to the Project Locale (Project Settings ▸ Localization), else the first " +
            "configured locale WITH a warning — an alphabetical accident can silently file French authored " +
            "text under 'en'. (CSV mode instead uses the first entry of Csv Locales.)")]
        private string _unitySourceLocale = string.Empty;

        [Header("CSV mode")]
        [SerializeField, Tooltip("Locale codes to generate as columns in the CSV files (Csv mode). " +
            "The first locale is the source — its column is pre-filled with the node/choice/speaker " +
            "default text. Others start empty for translators.")]
        private List<string> _csvLocales = new List<string> { "en" };

        [SerializeField, Tooltip("Folder where per-lib CSV files are written (Csv mode).")]
        private string _csvOutputFolder = "Assets/Localization/Csv";

        [SerializeField, Tooltip("Folder where the build writes the GraphLocalizationManifest. " +
            "MUST be (or be under) a 'Resources' folder so the runtime can load it by name — " +
            "e.g. 'Assets/Resources' (default) or 'Assets/MyGame/Resources'.")]
        private string _resourcesRoot = "Assets/Resources";

        [Header("Build-time validation")]
        [SerializeField, Tooltip("How the table builder reports per-locale translation gaps.\n\n" +
            "• Permissive: accept gaps silently.\n" +
            "• Warn (default): log warnings, never block.\n" +
            "• Strict: log gaps as errors (pre-release QA gate).")]
        private LocaleValidationMode _localeValidation = LocaleValidationMode.Warn;

        [Header("Editor")]
        [SerializeField, Tooltip("When enabled, localization tables are rebuilt automatically whenever a graph asset is saved. Disable for large projects where the rebuild is slow.")]
        private bool _autoBuild = true;

        [Header("Runtime playback")]
        [SerializeField, Tooltip("How the player reacts when a key cannot be resolved during playback.\n\n" +
            "• Permissive: use the #key fallback silently.\n" +
            "• Audit (default): use the fallback, warn, and record the key for a report.\n" +
            "• Strict: throw a LocalizationException on the first missing key.")]
        private LocalizationStrictMode _playerStrictMode = LocalizationStrictMode.Audit;

        public bool AutoBuild => _autoBuild;
        public LocalizationMode Mode => _mode;
        /// <summary>UnityLocalization mode: which tables the build generates.</summary>
        public UnityTableMode UnityTableMode => _unityTableMode;

        /// <summary>True when the build should create/sync String Tables (Text or Both).</summary>
        public bool GeneratesStringTables => _unityTableMode != UnityTableMode.Asset;

        /// <summary>True when the build should create/sync Asset Tables (Asset or Both).</summary>
        public bool GeneratesAssetTables => _unityTableMode != UnityTableMode.Text;
        public LocaleValidationMode LocaleValidation => _localeValidation;
        public LocalizationStrictMode PlayerStrictMode => _playerStrictMode;

        /// <summary>
        /// UnityLocalization mode: locale code of the source language (authored text). Empty means
        /// "resolve at build time": Project Locale, else first configured locale with a warning.
        /// </summary>
        public string UnitySourceLocale => _unitySourceLocale ?? string.Empty;

        /// <summary>Locale codes generated as CSV columns (Csv mode). First is the source locale.</summary>
        public IReadOnlyList<string> CsvLocales => _csvLocales;

        /// <summary>Folder where per-lib CSV files are written (Csv mode).</summary>
        public string CsvOutputFolder => string.IsNullOrEmpty(_csvOutputFolder) ? "Assets/Localization/Csv" : _csvOutputFolder;

        /// <summary>
        /// Folder where the build writes the manifest + per-lib databases. Must be (or be under) a
        /// <c>Resources</c> folder so the runtime can load them by name. Defaults to <c>Assets/Resources</c>.
        /// </summary>
        public string ResourcesRoot => string.IsNullOrEmpty(_resourcesRoot) ? "Assets/Resources" : _resourcesRoot.TrimEnd('/');

        public LocalizationSettings CreateSettings(string locale = "en")
        {
            var provider = CreateProviderForMode();
            return new LocalizationSettings(provider, locale)
            {
                StrictMode = _playerStrictMode,
                AssetProvider = CreateAssetProviderForMode()
            };
        }

        /// <summary>
        /// Builds the localized-asset provider for UnityLocalization mode (via reflection, like the string
        /// provider). Returns null in CSV mode or when no asset collections were produced.
        /// </summary>
        private ILocalizedAssetProvider CreateAssetProviderForMode()
        {
            if (_mode != LocalizationMode.UnityLocalization) return null;

            var manifest = GraphLocalizationManifest.Load();
            var collections = manifest != null ? manifest.AllUnityAssetCollections() : null;
            if (collections == null || collections.Count == 0) return null;

            var type = UnityProviderType(manifest.UnityBackend,
                Type.GetType("Faolline.GraphLocalization.Unity.UnityLocalizedAssetProvider, com.faolline.graphlocalization.Localization.Unity"),
                Type.GetType("Faolline.GraphLocalization.BuiltIn.BuiltInLocalizedAssetProvider, com.faolline.graphlocalization.Localization.BuiltIn"));
            if (type == null || !typeof(ILocalizedAssetProvider).IsAssignableFrom(type)) return null;

            // Prefer the overload that also knows the text collections (lets a table-targeted asset lookup tell a
            // known table without asset tables from a table the build never produced).
            var withText = type.GetConstructor(new[] { typeof(IEnumerable<string>), typeof(IEnumerable<string>) });
            if (withText != null)
                return withText.Invoke(new object[] { collections, manifest.AllUnityCollections() }) as ILocalizedAssetProvider;

            var ctor = type.GetConstructor(new[] { typeof(IEnumerable<string>) });
            if (ctor == null) return null;

            return ctor.Invoke(new object[] { collections }) as ILocalizedAssetProvider;
        }

        private ILocalizationProvider CreateProviderForMode()
        {
            var manifest = GraphLocalizationManifest.Load();

            if (_mode == LocalizationMode.UnityLocalization)
            {
                // The Unity providers live in gated assemblies that reference this Runtime, so we cannot
                // reference them back (circular). Construct them via reflection instead. Falls back to CSV if
                // the system that holds the tables is absent.
                var collections = manifest != null ? manifest.AllUnityCollections() : new List<string>();
                var backend = manifest != null ? manifest.UnityBackend : UnityLocalizationBackend.Package;
                var unityProvider = TryCreateUnityProvider(backend, collections, null);
                if (unityProvider != null) return unityProvider;
                Logging.Warning("GraphLocalization.Playback", "Mode is UnityLocalization but the project has no Unity " +
                    "localization (install com.unity.localization, or use Unity 6.7 or later). Falling back to CSV.");
            }

            // CSV mode (or fallback): merge every generated CSV so keys spread across per-graph files resolve.
            var provider = new CsvLocalizationProvider("Key,en\n", "en");
            if (manifest != null)
                foreach (var csv in manifest.AllCsvFiles())
                    if (csv != null) provider.Append(csv.text);
            return provider;
        }

        // The system the tables were built with; the other one when it is gone — a project converted to the built-in
        // system that removed the package before its next build. Table names are the same in both.
        // Types come as literals at the call sites: code stripping only keeps those.
        private static Type UnityProviderType(UnityLocalizationBackend backend, Type package, Type builtIn)
            => backend == UnityLocalizationBackend.BuiltIn ? builtIn ?? package : package ?? builtIn;

        private static ILocalizationProvider TryCreateUnityProvider(UnityLocalizationBackend backend,
            IEnumerable<string> collections, string fallbackCollectionName)
        {
            var type = UnityProviderType(backend,
                Type.GetType("Faolline.GraphLocalization.Unity.UnityLocalizationProvider, com.faolline.graphlocalization.Localization.Unity"),
                Type.GetType("Faolline.GraphLocalization.BuiltIn.BuiltInLocalizationProvider, com.faolline.graphlocalization.Localization.BuiltIn"));
            if (type == null || !typeof(ILocalizationProvider).IsAssignableFrom(type)) return null;

            var ctor = type.GetConstructor(new[] { typeof(IEnumerable<string>), typeof(string) });
            if (ctor == null) return null;

            return ctor.Invoke(new object[] { collections, fallbackCollectionName }) as ILocalizationProvider;
        }
    }
}
