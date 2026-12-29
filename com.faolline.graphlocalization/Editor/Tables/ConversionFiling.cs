using Faolline.GraphLogging.Editor;
using System;
using System.Collections.Generic;
using Faolline.GraphLogging;
using UnityEditor;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// Unity 6.7's <i>Upgrade to Built-in Localization</i> creates every table in one flat folder. Right after it, offers
    /// to file this lib's tables in the same subfolders as before. The old folders are noted as soon as Unity saves its
    /// upgrade map, because the conversion can delete the old tables just after.
    /// </summary>
    internal static class ConversionFiling
    {
        private const string LogCategory = "GraphLocalization.AutoBuild";
        private const string UpgradeMapTypeName = "LocalizationUpgradeMap"; // com.unity.localization, not referenced here

        /// <summary>Where a table was, relative to the folder the build files this system's tables under.</summary>
        public readonly struct Place
        {
            public readonly TableKind Kind;
            public readonly string Name;
            public readonly string Folder;

            public Place(TableKind kind, string name, string folder)
            {
                Kind = kind;
                Name = name;
                Folder = folder;
            }
        }

        public static List<Place> Note(ITableStore store, string root)
        {
            var places = new List<Place>();
            foreach (var kind in new[] { TableKind.Text, TableKind.Asset })
                foreach (var col in store.Collections(kind))
                    if (col.AssetPath.StartsWith(root + "/", StringComparison.Ordinal))
                    {
                        var folder = TableBuild.FolderOf(col.AssetPath);
                        places.Add(new Place(kind, col.Name, folder.Length > root.Length ? folder.Substring(root.Length + 1) : ""));
                    }
            return places;
        }

        /// <summary>The noted tables still where the conversion created them, each with the folder it belongs in.</summary>
        public static List<(ITableCollection table, string folder)> Unfiled(IEnumerable<Place> places, ITableStore store,
            string conversionFolder, string root)
        {
            var result = new List<(ITableCollection, string)>();
            foreach (var place in places)
            {
                var table = store.Find(place.Kind, place.Name);
                if (table == null || TableBuild.FolderOf(table.AssetPath) != $"{conversionFolder}/{place.Name}") continue;
                var folder = place.Folder.Length > 0 ? $"{root}/{place.Folder}" : root;
                if (TableBuild.CanMove(table, folder)) result.Add((table, folder));
            }
            return result;
        }

        private static void Offer(List<Place> places, string conversionFolder)
        {
            var store = TableStores.Find(UnityLocalizationBackend.BuiltIn);
            if (store == null) return;
            var unfiled = Unfiled(places, store, conversionFolder, store.CollectionsRoot);
            if (unfiled.Count == 0) return;

            if (!EditorUtility.DisplayDialog(Tr.T("Graph Localization"),
                    Tr.F("Unity's conversion put your {0} graph table(s) together in {1}.\n\nFile them in the same folders as before, under {2}?\n\nOnly the folders change. Build All Tables also does it, for the tables your graphs use.", unfiled.Count, conversionFolder, store.CollectionsRoot),
                    Tr.T("File Tables"), Tr.T("Leave Them")))
                return;

            foreach (var (table, folder) in unfiled) TableBuild.MoveIfNeeded(table, folder);
            AssetDatabase.SaveAssets();
            Logging.Report(LogCategory, $"{unfiled.Count} table(s) filed under {store.CollectionsRoot}. Next: " +
                $"{ConversionCheck.MenuPath.Replace("/", " ▸ ")} if you kept the old tables, then Build All Tables.");
        }

        private sealed class Watcher : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                if (UnityEngine.Application.isBatchMode) return;
                foreach (var path in imported)
                {
                    if (!path.EndsWith(".asset", StringComparison.Ordinal)) continue;
                    if (AssetDatabase.GetMainAssetTypeAtPath(path)?.Name != UpgradeMapTypeName) continue;
                    var package = TableStores.Find(UnityLocalizationBackend.Package);
                    if (package == null) return;
                    var places = Note(package, package.CollectionsRoot);
                    var folder = TableBuild.FolderOf(path);
                    if (places.Count > 0) EditorApplication.delayCall += () => Offer(places, folder);
                    return;
                }
            }
        }
    }
}
