using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Faolline.GraphLocalization.Editor;
using UnityEditor;

namespace Faolline.GraphLocalization.Unity.Editor
{
    /// <summary>
    /// Minimal -executeMethod entry point that imports externally-authored translation CSVs
    /// (Dialogue Studio's export format -- "Key" + one column per locale, RFC4180) into the
    /// table collections <i>Build All Tables</i> already created for this
    /// project's graphs. Never creates a collection itself -- an import for a dialogue whose
    /// collection doesn't exist yet (i.e. its graph was never generated/synced) is reported as a
    /// failure, not silently skipped nor auto-created, same never-guess precedent as the rest of
    /// this ecosystem's tooling.
    ///
    /// Command line: -dialogueTranslationsDir &lt;path&gt; (every "*.csv" in this folder is
    /// imported into the collection of the graph the file is named after --
    /// <see cref="LocalizationTableNames.ForGraph"/>, exactly the rule the build
    /// used to create it, so no separate manifest/lookup is needed) and/or -speakersCsv &lt;path&gt;
    /// (a single CSV of global keys -- dialogue-studio's speakers.csv -- routed row by row to the
    /// collection holding each key, see <see cref="GlobalKeyCsvRouter"/>: speaker names live in one
    /// collection per group; a key held by no collection, or by several, is a failure). Locale columns
    /// are matched by locale code ("fr", or Unity's own "French(fr)"); a column matching no project
    /// locale is a failure. At least one flag must be given. Exits 0 only if every requested import
    /// succeeded; valid rows are imported even when others fail.
    /// </summary>
    public static class TranslationImportBatch
    {
        public static void Run()
        {
            try
            {
                RunInternal();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[TranslationImportBatch] Fatal: {ex}");
                EditorApplication.Exit(1);
            }
        }

        static void RunInternal()
        {
            var store = TableStores.Active
                ?? throw new InvalidOperationException("This project has no Unity localization to import into.");
            var args = ParseArgs(Environment.GetCommandLineArgs());

            var failures = new List<string>();
            var imported = 0;
            var anyFlag = false;

            if (args.TryGetValue("-speakersCsv", out var speakersCsv))
            {
                anyFlag = true;
                var (count, speakerFailures) = ImportGlobalKeysCsv(store, speakersCsv, store.CollectionsRoot);
                imported += count;
                failures.AddRange(speakerFailures);
            }

            if (args.TryGetValue("-dialogueTranslationsDir", out var dir))
            {
                anyFlag = true;
                if (!Directory.Exists(dir))
                {
                    failures.Add($"-dialogueTranslationsDir does not exist: {dir}");
                }
                else
                {
                    foreach (var csvPath in Directory.GetFiles(dir, "*.csv"))
                    {
                        var collectionName = LocalizationTableNames.TextCollection(
                            LocalizationTableNames.ForGraph(Path.GetFileNameWithoutExtension(csvPath)));
                        if (TryImport(store, csvPath, collectionName, failures))
                            imported++;
                    }
                }
            }

            if (!anyFlag)
                throw new InvalidOperationException("Nothing to import: neither -speakersCsv nor -dialogueTranslationsDir given.");

            // Persist the imported tables: batchmode exit does not save dirty assets on its own.
            AssetDatabase.SaveAssets();

            foreach (var failure in failures)
                Console.Error.WriteLine($"[TranslationImportBatch] {failure}");

            Console.WriteLine($"[TranslationImportBatch] Imported {imported} collection(s), {failures.Count} failure(s).");

            EditorApplication.Exit(failures.Count == 0 ? 0 : 1);
        }

        /// <summary>
        /// Imports a CSV of global keys (e.g. speakers.csv) into the String Table Collections under
        /// <paramref name="collectionsRoot"/>, each row into the one collection holding its key. Returns how many
        /// collections were imported into, and one failure per problem (missing file, unroutable key, unknown
        /// locale column, import error). Never calls <c>EditorApplication.Exit</c>.
        /// </summary>
        internal static (int imported, List<string> failures) ImportGlobalKeysCsv(ITableStore store, string csvPath, string collectionsRoot)
        {
            var failures = new List<string>();
            if (!File.Exists(csvPath))
            {
                failures.Add($"-speakersCsv not found: {csvPath}");
                return (0, failures);
            }

            var prefix = collectionsRoot.TrimEnd('/') + "/";
            var collections = new Dictionary<string, ITableCollection>(StringComparer.Ordinal);
            var holdersByKey = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var col in store.Collections(TableKind.Text))
            {
                if (!col.AssetPath.StartsWith(prefix, StringComparison.Ordinal)) continue;
                collections[col.Name] = col;
                foreach (var key in col.Keys)
                {
                    if (!holdersByKey.TryGetValue(key, out var holders))
                        holdersByKey[key] = holders = new List<string>();
                    holders.Add(col.Name);
                }
            }

            var routed = GlobalKeyCsvRouter.Route(File.ReadAllText(csvPath),
                key => holdersByKey.TryGetValue(key, out var holders) ? holders : (IReadOnlyList<string>)Array.Empty<string>());
            foreach (var failure in routed.Failures) failures.Add($"{csvPath}: {failure}");

            var imported = 0;
            foreach (var bucket in routed.CsvByCollection)
                if (ImportText(store, bucket.Value, collections[bucket.Key], csvPath, failures))
                    imported++;
            return (imported, failures);
        }

        static bool TryImport(ITableStore store, string csvPath, string collectionName, List<string> failures)
        {
            if (!File.Exists(csvPath))
            {
                failures.Add($"CSV not found for collection '{collectionName}': {csvPath}");
                return false;
            }

            var collection = store.Find(TableKind.Text, collectionName);
            if (collection == null)
            {
                failures.Add($"No text table collection named '{collectionName}' -- run the graph generation/sync first.");
                return false;
            }

            return ImportText(store, File.ReadAllText(csvPath), collection, csvPath, failures);
        }

        /// <summary>
        /// Imports CSV text into <paramref name="collection"/>: the header's first column is the key, then one locale
        /// column per cell, matched by locale code (<see cref="GlobalKeyCsvRouter.LocaleCodeOfColumn"/>). A cell of the
        /// CSV replaces the table's, an empty one included; a key the collection lacks is added; entries absent from
        /// the CSV are left untouched.
        /// </summary>
        static bool ImportText(ITableStore store, string csvText, ITableCollection collection, string sourcePath, List<string> failures)
        {
            try
            {
                var records = LocalizationCsv.ParseRecords(csvText);
                if (records.Count == 0) return false;

                var columns = new List<(int index, string locale)>();
                for (int i = 1; i < records[0].Count; i++)
                {
                    var locale = GlobalKeyCsvRouter.LocaleCodeOfColumn(records[0][i]);
                    if (!store.LocaleCodes.Contains(locale))
                    {
                        failures.Add($"{sourcePath}: column '{records[0][i]}' matches no project locale -- its values were not imported.");
                        continue;
                    }
                    if (collection.Locales.Contains(locale)) columns.Add((i, locale));
                }

                foreach (var row in records.Skip(1))
                {
                    var key = row[0];
                    if (string.IsNullOrEmpty(key)) continue;
                    if (!collection.HasKey(key)) collection.AddKey(key);
                    foreach (var (index, locale) in columns)
                    {
                        var value = index < row.Count ? row[index] : string.Empty;
                        if (value.Length > 0 || collection.GetText(locale, key) != null)
                            collection.SetText(locale, key, value);
                    }
                }
                collection.MarkDirty();
                return true;
            }
            catch (Exception ex)
            {
                failures.Add($"Import failed for collection '{collection.Name}' ({sourcePath}): {ex.Message}");
                return false;
            }
        }

        static Dictionary<string, string> ParseArgs(string[] rawArgs)
        {
            var map = new Dictionary<string, string>();
            for (var i = 0; i < rawArgs.Length - 1; i++)
                if (rawArgs[i].StartsWith("-"))
                    map[rawArgs[i]] = rawArgs[i + 1];
            return map;
        }
    }
}
