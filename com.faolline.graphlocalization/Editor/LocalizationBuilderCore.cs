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
        private const string CollectionsRoot = "Assets/Localization/Collections";

        private const string UnityEditorAssembly = "com.faolline.graphlocalization.Localization.Unity.Editor";

        [MenuItem("Faolline/Localization/Build All Tables")]
        public static void BuildAll()
        {
            var notice = UnityConversionNotice();
            if (notice != null)
            {
                // Saving a graph triggers a build: repeating this on every save would flood the console.
                if (LocalizationAutoBuilder.Building)
                    Logging.WarningOnce("GraphLocalization.Validation", nameof(UnityConversionNotice), notice);
                else
                    Logging.Warning("GraphLocalization.Validation", notice);
                return;
            }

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

            if (mode == LocalizationMode.UnityLocalization)
            {
                // Unity Localization sync (via reflection — keeps this assembly dependency-free)
                bool genText = settingsAsset == null || settingsAsset.GeneratesStringTables;
                bool genAsset = settingsAsset != null && settingsAsset.GeneratesAssetTables;
                var collections = TrySyncToUnityLocalization(adapter.LibName, db, validation, genText, genAsset);
                if (collections != null)
                {
                    // The syncer returns [textNames..., "|", assetNames...].
                    bool inAssets = false;
                    foreach (var c in collections)
                    {
                        if (c == "|") { inAssets = true; continue; }
                        if (inAssets) newUnityAssetCollections.Add(c);
                        else newUnityCollections.Add(c);
                    }
                }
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

            bool changed = !ListsEqual(libEntry.UnityCollections, newUnityCollections)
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

        /// <summary>
        /// Why the Unity tables must not be written or compared — Unity converted the project to its built-in
        /// localization — or null when they can be (including in CSV mode, or without com.unity.localization).
        /// </summary>
        internal static string UnityConversionNotice()
        {
            var settings = LocalizationSettingsLoader.Load();
            if (settings == null || settings.Mode != LocalizationMode.UnityLocalization) return null;
            var type = Type.GetType("Faolline.GraphLocalization.Unity.Editor.UnityLocalizationConversion, " + UnityEditorAssembly);
            return type?.GetMethod("GetNotice")?.Invoke(null, null) as string;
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

        private static string[] TrySyncToUnityLocalization(string libName, LocalizationDatabase db,
            LocaleValidationMode validation, bool generateStringTables, bool generateAssetTables)
        {
            var settingsAsset = LocalizationSettingsLoader.Load();
            if (settingsAsset == null)
            {
                Logging.Warning("GraphLocalization.Validation", $"LocalizationBuilderCore: [{libName}] No LocalizationSettingsAsset found. " +
                    "Create one via Faolline ▸ Localization ▸ Localization Settings. Skipping Phase 2.");
                return null;
            }

            if (settingsAsset.Mode != LocalizationMode.UnityLocalization)
                return null;

            var syncerType = Type.GetType(
                "Faolline.GraphLocalization.Unity.Editor.UnityLocalizationSyncer, " +
                "com.faolline.graphlocalization.Localization.Unity.Editor");

            if (syncerType == null)
            {
                Logging.Warning("GraphLocalization.Validation", $"LocalizationBuilderCore: [{libName}] Unity Localization adapter not found. Skipping Phase 2.");
                return null;
            }

            var method = syncerType.GetMethod("SyncDatabase",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (method == null)
            {
                Logging.Error("GraphLocalization.Validation", $"LocalizationBuilderCore: [{libName}] SyncDatabase method not found.");
                return null;
            }

            return method.Invoke(null, new object[] { libName, db, validation, generateStringTables, generateAssetTables, settingsAsset.UnitySourceLocale }) as string[];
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
