using System;
using System.Collections.Generic;
using Faolline.GraphLogging;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// Central entry point for building all localization tables. Iterates every registered
    /// <see cref="IGraphLocalizationAdapter"/>, scans graph assets into a transient
    /// <see cref="LocalizationDatabase"/>, then exports to CSV or syncs to Unity Localization tables.
    /// Results are recorded in the <see cref="GraphLocalizationManifest"/> for runtime discovery.
    /// Menu: Faolline ▸ Localization ▸ Build All Tables
    /// </summary>
    public static class LocalizationBuilderCore
    {
        [MenuItem("Faolline/Localization/Build All Tables")]
        public static void BuildAll()
        {
            var adapters = GraphLocalizationAdapterRegistry.DiscoverAdapters();
            if (adapters.Count == 0)
            {
                Logging.Warning("GraphLocalization.Validation", "LocalizationBuilderCore: No IGraphLocalizationAdapter found in the project. " +
                    "Implement one (e.g. DialogueGraphLocalizationAdapter) so your graphs can be indexed.");
                return;
            }

            var settingsAsset = LocalizationSettingsLoader.Load();
            if (settingsAsset == null)
            {
                settingsAsset = EnsureSettingsAsset();
                Logging.Report("GraphLocalization.AutoBuild", "LocalizationBuilderCore: Auto-created GraphLocalizationSettings with defaults.");
            }
            var validation = settingsAsset?.LocaleValidation ?? LocaleValidationMode.Warn;

            var manifest = GetOrCreateManifest();

            bool manifestChanged = false;
            foreach (var adapter in adapters)
            {
                try
                {
                    if (BuildForAdapter(adapter, validation, manifest)) manifestChanged = true;
                }
                catch (Exception ex)
                {
                    Logging.Error("GraphLocalization.Validation", $"LocalizationBuilderCore: Error building '{adapter.LibName}': {ex}");
                }
            }

            // Only touch the asset (and its LastBuildTime) when the exported artifacts actually changed —
            // this file is committed, and rewriting it on every no-op auto-build (e.g. saving an unrelated
            // graph) would force a commit each time nothing about the localization output moved.
            if (manifestChanged)
            {
                EditorUtility.SetDirty(manifest);
                AssetDatabase.SaveAssets();
            }

            Logging.Info("GraphLocalization.AutoBuild", $"LocalizationBuilderCore: Done. {adapters.Count} lib(s) processed.");

            LocalizedLineTable.NotifyAllChanged();

            // Refresh the dashboard if it is already open.
            if (EditorWindow.HasOpenInstances<LocalizationDashboardWindow>())
                EditorWindow.GetWindow<LocalizationDashboardWindow>().Refresh();
        }

        /// <summary>Builds one adapter's tables and, only if the recorded artifacts actually differ from
        /// what the manifest already holds, writes them back (bumping LastBuildTime). Returns whether the
        /// manifest entry changed, so callers can skip dirtying/saving the (committed) manifest asset on a
        /// no-op rebuild.</summary>
        private static bool BuildForAdapter(IGraphLocalizationAdapter adapter, LocaleValidationMode validation,
            GraphLocalizationManifest manifest)
        {
            // Phase 1: scan + index (transient — not persisted)
            var db = new LocalizationDatabase();
            adapter.ScanAndIndex(db);

            // Phase 2: export to the configured backend, recording the produced artifacts in the manifest
            // so the runtime providers can find keys spread across per-graph collections/files.
            var settingsAsset = LocalizationSettingsLoader.Load();
            var mode = settingsAsset?.Mode ?? LocalizationMode.Csv;
            var libEntry = manifest.GetOrCreateLib(adapter.LibName);

            var newUnityCollections = new List<string>();
            var newUnityAssetCollections = new List<string>();
            var newCsvFiles = new List<TextAsset>();
            bool backendChanged = false;

            if (mode == LocalizationMode.UnityLocalization)
            {
                var store = TableStores.Active;
                if (store == null)
                {
                    Logging.Warning("GraphLocalization.Validation", $"[{adapter.LibName}] This project has no Unity localization: " +
                        "install com.unity.localization, or use Unity 6.7 or later. Tables not built.");
                    return false;
                }

                var built = TableBuild.Sync(store, adapter.LibName, db, validation, settingsAsset.GeneratesStringTables,
                    settingsAsset.GeneratesAssetTables, settingsAsset.UnitySourceLocale, previousCollections: libEntry.UnityCollections,
                    previousAssetCollections: libEntry.UnityAssetCollections);
                if (built == null) return false; // nothing was built: the manifest still describes the tables the game reads
                newUnityCollections = built.TextCollections;
                newUnityAssetCollections = built.AssetCollections;
                backendChanged = manifest.UnityBackend != store.Backend;
                manifest.UnityBackend = store.Backend;
            }
            else
            {
                // CSV export
                var locales = settingsAsset != null ? settingsAsset.CsvLocales : new[] { "en" };
                var sourceLocale = locales != null && locales.Count > 0 ? locales[0] : "en";
                var folder = settingsAsset != null ? settingsAsset.CsvOutputFolder : "Assets/Localization/Csv";
                var paths = CsvLocalizationExporter.Export(adapter.LibName, db, locales, sourceLocale, folder, validation);
                foreach (var path in paths)
                {
                    if (string.IsNullOrEmpty(path)) continue;
                    var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                    if (asset != null) newCsvFiles.Add(asset);
                }
            }

            // Phase 3: the tables are the reference and a filled cell is never overwritten, so report the graph texts
            // that no longer match their table (the graph view is out of date). Report only — nothing is written.
            GraphTextSync.ReportAfterBuild(adapter.LibName, db);

            bool changed = backendChanged
                || !ListsEqual(libEntry.UnityCollections, newUnityCollections)
                || !ListsEqual(libEntry.UnityAssetCollections, newUnityAssetCollections)
                || !ListsEqual(libEntry.CsvFiles, newCsvFiles)
                || libEntry.TotalGraphsScanned != db.TotalGraphsScanned
                || libEntry.TotalKeysFound != db.TotalKeysFound;
            if (!changed) return false;

            libEntry.UnityCollections = newUnityCollections;
            libEntry.UnityAssetCollections = newUnityAssetCollections;
            libEntry.CsvFiles = newCsvFiles;
            libEntry.LastBuildTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            libEntry.TotalGraphsScanned = db.TotalGraphsScanned;
            libEntry.TotalKeysFound = db.TotalKeysFound;
            return true;
        }

        private static bool ListsEqual<T>(List<T> a, List<T> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (!Equals(a[i], b[i])) return false;
            return true;
        }

        /// <summary>
        /// The configured Resources root for the manifest (settings asset, default
        /// <c>Assets/Resources</c>), ensured to exist. Warns when it is not under a <c>Resources</c> folder
        /// (the runtime loads the manifest by name via <c>Resources.Load</c>).
        /// </summary>
        private static string ResolveResourcesRoot()
        {
            var settings = LocalizationSettingsLoader.Load();
            var root = settings != null && !string.IsNullOrEmpty(settings.ResourcesRoot)
                ? settings.ResourcesRoot : "Assets/Resources";

            bool underResources = false;
            foreach (var seg in root.Replace('\\', '/').Split('/')) if (seg == "Resources") { underResources = true; break; }
            if (!underResources)
                Logging.Warning("GraphLocalization.Validation", $"LocalizationBuilderCore: ResourcesRoot '{root}' is not under a 'Resources' " +
                    "folder; the runtime loads the manifest/databases via Resources.Load and won't find them. " +
                    "Use e.g. 'Assets/MyGame/Resources'.");

            EnsureFolder(root);
            return root;
        }

        private static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            var leaf = System.IO.Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf)) return;
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static GraphLocalizationManifest GetOrCreateManifest()
        {
            // Prefer an existing manifest anywhere (it is loaded by name at runtime); else create under the root.
            var existingDefault = AssetDatabase.LoadAssetAtPath<GraphLocalizationManifest>(
                $"Assets/Resources/{GraphLocalizationManifest.ResourceName}.asset");
            if (existingDefault != null) return existingDefault;

            var root = ResolveResourcesRoot();
            var path = $"{root}/{GraphLocalizationManifest.ResourceName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<GraphLocalizationManifest>(path);
            if (existing != null) return existing;

            var manifest = ScriptableObject.CreateInstance<GraphLocalizationManifest>();
            AssetDatabase.CreateAsset(manifest, path);
            AssetDatabase.SaveAssets();
            Logging.Report("GraphLocalization.AutoBuild", $"LocalizationBuilderCore: Created localization manifest at {path}");
            return manifest;
        }

        private static LocalizationSettingsAsset EnsureSettingsAsset()
        {
            var existing = LocalizationSettingsLoader.Load();
            if (existing != null) return existing;

            var path = LocalizationSettingsLoader.GetDefaultAssetPath();
            var folder = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(folder) && !AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets", "Resources");

            var asset = ScriptableObject.CreateInstance<LocalizationSettingsAsset>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
