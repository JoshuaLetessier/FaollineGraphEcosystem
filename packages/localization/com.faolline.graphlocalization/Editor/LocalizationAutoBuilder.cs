using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// Automatically rebuilds localization tables when an asset holding localized texts is saved (a graph, when
    /// graph localization is installed: see <see cref="RebuildWhenSaved"/>).
    /// Coalesces rapid saves into a single deferred build (300 ms debounce).
    /// A reentrance guard prevents infinite loops (BuildAll itself saves assets).
    /// Disable via the AutoBuild toggle on <see cref="LocalizationSettingsAsset"/>.
    /// </summary>
    public sealed class LocalizationAutoBuilder : AssetPostprocessor
    {
        private static double _pendingBuildTime;
        private static bool _buildScheduled;
        internal static bool Building;

        private static readonly List<Func<Object, bool>> s_sources = new List<Func<Object, bool>>();

        /// <summary>Saving an asset for which <paramref name="isSource"/> is true rebuilds the tables.</summary>
        internal static void RebuildWhenSaved(Func<Object, bool> isSource) => s_sources.Add(isSource);

        internal static bool IsRebuildSource(Object asset) => asset != null && s_sources.Any(isSource => isSource(asset));

        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths)
        {
            if (Building) return;
            if (!ShouldAutoBuild()) return;

            bool graphChanged = false;
            foreach (var path in importedAssets)
            {
                if (path.EndsWith(".asset") && IsSourcePath(path))
                { graphChanged = true; break; }
            }

            if (!graphChanged) return;

            _pendingBuildTime = EditorApplication.timeSinceStartup + 0.3;
            if (!_buildScheduled)
            {
                _buildScheduled = true;
                EditorApplication.update += DeferredBuild;
            }
        }

        private static void DeferredBuild()
        {
            if (EditorApplication.timeSinceStartup < _pendingBuildTime) return;

            _buildScheduled = false;
            EditorApplication.update -= DeferredBuild;

            if (GraphLocalizationAdapterRegistry.DiscoverAdapters().Count == 0) return;

            Building = true;
            try { LocalizationBuilderCore.BuildAll(); }
            finally { Building = false; }
        }

        private static bool IsSourcePath(string path)
        {
            if (path.Contains("Localization") || path.Contains("Resources")) return false;
            return IsRebuildSource(AssetDatabase.LoadMainAssetAtPath(path));
        }

        private static bool ShouldAutoBuild()
        {
            var settings = LocalizationSettingsLoader.Load();
            return settings == null || settings.AutoBuild;
        }
    }
}
