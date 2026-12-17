using System;
using System.Collections.Generic;
using System.Linq;
using Faolline.GraphLogging;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// Builds a graph lib's tables in one of Unity's localization systems (<see cref="ITableStore"/>), and reads them
    /// back. Collections are created under <c>{root}/{libName}/</c> to keep libs isolated: one per graph
    /// (<c>{graph}_Text</c>) and one per global-key group (<c>{lib}_{group}_Text</c> under <c>_Global/</c>), every name
    /// coming from <see cref="LocalizationTableNames"/>. When a key moves to another collection of the same lib (group
    /// change, graph rename, the pre-0.10 shared <c>Global_Text</c>), its existing translations are carried into the new
    /// collection before the old entry goes away.
    /// </summary>
    internal static class TableBuild
    {
        private const string LogCategory = "GraphLocalization.Validation";
        private const string GlobalFolderName = "_Global";

        /// <summary>The collection names a build produced.</summary>
        public sealed class Result
        {
            public readonly List<string> TextCollections = new List<string>();
            public readonly List<string> AssetCollections = new List<string>();
        }

        /// <summary>
        /// Builds one lib. Returns null, after a warning, when the project has no locale: nothing was built.
        /// Asset Tables are created per flag type (Audio, Sprite, etc.) only for keys with matching flags.
        /// </summary>
        /// <param name="previousCollections">
        /// The text collections the last build recorded for this lib (<paramref name="previousAssetCollections"/>: the
        /// asset ones). They belong to it wherever they are: Unity's
        /// conversion to the built-in system creates them in one flat folder.
        /// </param>
        public static Result Sync(ITableStore store, string libName, LocalizationDatabase database,
            LocaleValidationMode validation, bool textTables, bool assetTables, string sourceLocaleCode,
            string collectionsRoot = null, IReadOnlyCollection<string> previousCollections = null,
            IReadOnlyCollection<string> previousAssetCollections = null)
        {
            if (database == null) return null;

            var locales = store.LocaleCodes;
            if (locales.Count == 0)
            {
                Logging.Warning(LogCategory, $"[{libName}] No locales configured in Project Settings > Localization. Tables not built.");
                return null;
            }

            var libFolder = $"{collectionsRoot ?? store.CollectionsRoot}/{LocalizationTableNames.Sanitize(libName)}";
            EnsureFolderPath(libFolder);
            var sourceLocale = SourceLocale(store, libName, sourceLocaleCode, warn: true);
            var owned = OwnedCollections(store, TableKind.Text, libFolder, previousCollections);
            int carried = 0;
            var managed = new List<ITableCollection>();
            var result = new Result();

            // Where every key of this lib must end up — computed first, so translations of keys that moved
            // can be read out of their old collection before any orphan entry is removed.
            var plan = new List<(string table, string folder, IReadOnlyList<LocalizationKeyEntry> keys)>();
            foreach (var t in database.Tables(libName))
                plan.Add((t.Table, t.IsGraphTable ? $"{libFolder}/{t.Table}" : $"{libFolder}/{GlobalFolderName}/{t.Table}", t.Keys));

            var carry = textTables ? CollectCarry(owned, plan) : null;
            var ownedAssets = OwnedCollections(store, TableKind.Asset, libFolder, previousAssetCollections);
            var assetCarry = assetTables ? CollectAssetCarry(ownedAssets, plan) : null;
            var keptUnflagged = new List<string>();

            // Per-graph collections in {lib}/{graph}/, global groups in {lib}/_Global/{table}/.
            foreach (var (table, folder, keys) in plan)
            {
                var textName = LocalizationTableNames.TextCollection(table);
                result.TextCollections.Add(textName);
                EnsureFolderPath(folder);
                var text = store.Find(TableKind.Text, textName);
                if (textTables)
                {
                    if (text == null) text = store.Create(TableKind.Text, textName, folder, owned.FirstOrDefault());
                    MoveIfNeeded(text, $"{folder}/{textName}");
                    EnsureLocales(text, locales);
                    carried += SyncEntries(text, keys, sourceLocale, carry);
                    managed.Add(text);
                }
                if (assetTables)
                    carried += SyncAssetCollections(store, table, folder, keys, locales, text ?? owned.FirstOrDefault(),
                        assetCarry, keptUnflagged, result.AssetCollections);
            }

            if (carried > 0)
                Logging.Info("GraphLocalization.AutoBuild", $"[{libName}] Carried {carried} " +
                    "existing translation(s) into the table their key moved to.");
            if (keptUnflagged.Count > 0)
                Logging.Warning(LogCategory, $"[{libName}] Assigned asset(s) or note(s) kept although their key no longer " +
                    $"asks for an asset: {string.Join(", ", keptUnflagged)}. Tick the asset type again on the node, or empty them.");
            if (!assetTables) ReportFlaggedWithoutTables(libName, plan);

            var orphans = owned.Select(c => c.Name).Except(result.TextCollections).ToList();
            if (assetTables)
                orphans.AddRange(ownedAssets.Select(c => c.Name).Except(result.AssetCollections));
            ReportOrphans(libName, orphans);
            AssetDatabase.SaveAssets();
            ReportUnreadable(libName, managed);
            ReportCoverage(libName, managed, locales, validation);
            return result;
        }

        /// <summary>
        /// The source-locale text (key → value, non-empty only) of every key of <paramref name="database"/>, read in
        /// the collection <see cref="Sync"/> files that key in. Read-only: a missing collection or cell is simply
        /// absent from the result. When a key sits in several tables of the lib, the first one wins (build order).
        /// </summary>
        public static Dictionary<string, string> ReadSourceTexts(ITableStore store, string libName,
            LocalizationDatabase database, string sourceLocaleCode)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (database == null || store.LocaleCodes.Count == 0) return result;
            // The build already warned about a missing source locale; reading must not repeat it.
            var source = SourceLocale(store, libName, sourceLocaleCode, warn: false);

            foreach (var t in database.Tables(libName))
            {
                var col = store.Find(TableKind.Text, LocalizationTableNames.TextCollection(t.Table));
                if (col == null) continue;
                foreach (var entry in t.Keys)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.Key) || result.ContainsKey(entry.Key)) continue;
                    var value = col.GetText(source, entry.Key);
                    if (!string.IsNullOrEmpty(value)) result[entry.Key] = value;
                }
            }
            return result;
        }

        // ── Folders ──────────────────────────────────────────────────────────────

        /// <summary>Creates every missing folder of an <c>Assets/…</c> path.</summary>
        internal static void EnsureFolderPath(string path)
        {
            var parts = path.Split('/');
            var current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        /// <summary>
        /// Relocates an existing collection into <paramref name="desiredFolder"/> (its own per-collection
        /// subfolder). GUIDs are preserved, so cross-references stay intact. No-op when already there.
        /// </summary>
        internal static void MoveIfNeeded(ITableCollection col, string desiredFolder)
        {
            if (col == null || !CanMove(col, desiredFolder)) return;
            var currentFolder = FolderOf(col.AssetPath);

            EnsureFolderPath(desiredFolder);
            foreach (var asset in col.Files)
            {
                var path = AssetDatabase.GetAssetPath(asset);
                if (string.IsNullOrEmpty(path)) continue;
                var newPath = $"{desiredFolder}/{System.IO.Path.GetFileName(path)}";
                if (path == newPath) continue;
                var error = AssetDatabase.MoveAsset(path, newPath);
                if (!string.IsNullOrEmpty(error))
                    Logging.Warning(LogCategory, $"Could not move '{path}' → '{newPath}': {error}");
            }

            if (System.IO.Directory.Exists(currentFolder) && !System.IO.Directory.EnumerateFileSystemEntries(currentFolder).Any())
                AssetDatabase.DeleteAsset(currentFolder);
        }

        /// <summary>
        /// Whether a collection is elsewhere and may be moved. A Resources folder decides how the tables are loaded:
        /// leaving or entering one would change that behind the user's back.
        /// </summary>
        internal static bool CanMove(ITableCollection col, string desiredFolder)
        {
            if (string.IsNullOrEmpty(col.AssetPath)) return false;
            var currentFolder = FolderOf(col.AssetPath);
            return currentFolder != desiredFolder && IsUnderResources(currentFolder) == IsUnderResources(desiredFolder);
        }

        internal static bool IsUnderResources(string folder) => $"{folder}/".IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) >= 0;

        internal static string FolderOf(string path) => System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');

        // ── Collections ──────────────────────────────────────────────────────────

        private static List<ITableCollection> OwnedCollections(ITableStore store, TableKind kind, string libFolder,
            IReadOnlyCollection<string> previous)
        {
            var prefix = libFolder + "/";
            return store.Collections(kind)
                .Where(c => c.AssetPath.StartsWith(prefix, StringComparison.Ordinal) || (previous != null && previous.Contains(c.Name)))
                .OrderBy(c => c.Name, StringComparer.Ordinal)
                .ToList();
        }

        private static void EnsureLocales(ITableCollection col, IReadOnlyList<string> locales)
        {
            var present = new HashSet<string>(col.Locales, StringComparer.Ordinal);
            foreach (var locale in locales)
                if (!present.Contains(locale)) col.AddLocale(locale);
        }

        /// <summary>
        /// Non-empty values (key → locale code → value) of every key that currently sits in a collection of this
        /// lib OTHER than the one it is now desired in — including orphan collections (the pre-0.10 shared
        /// <c>Global_Text</c>, a renamed graph's old collection, an emptied group). The first non-empty value per
        /// (key, locale) wins.
        /// </summary>
        private static Dictionary<string, Dictionary<string, string>> CollectCarry(IReadOnlyList<ITableCollection> owned,
            List<(string table, string folder, IReadOnlyList<LocalizationKeyEntry> keys)> plan)
        {
            var targetByKey = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (table, _, keys) in plan)
            {
                var textName = LocalizationTableNames.TextCollection(table);
                foreach (var k in keys)
                    if (k != null && !string.IsNullOrWhiteSpace(k.Key) && !targetByKey.ContainsKey(k.Key))
                        targetByKey[k.Key] = textName;
            }

            var carry = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
            foreach (var col in owned)
            {
                foreach (var key in col.Keys)
                {
                    if (!targetByKey.TryGetValue(key, out var target) || target == col.Name) continue;
                    foreach (var locale in col.Locales)
                    {
                        var value = col.GetText(locale, key);
                        if (string.IsNullOrEmpty(value)) continue;
                        if (!carry.TryGetValue(key, out var byLocale))
                            carry[key] = byLocale = new Dictionary<string, string>(StringComparer.Ordinal);
                        if (!byLocale.ContainsKey(locale)) byLocale[locale] = value;
                    }
                }
            }
            return carry;
        }

        private static void ReportOrphans(string libName, List<string> orphans)
        {
            if (orphans.Count > 0)
                Logging.Warning(LogCategory, $"[{libName}] Orphan collection(s) " +
                    $"no longer produced by the build (not deleted automatically): {string.Join(", ", orphans)}. " +
                    "Translations of any key that moved to another table were carried over; once you have checked " +
                    "nothing else uses them, these collections can be deleted.");
        }

        // ── Asset tables (same keys as the text tables) ──────────────────────────

        private sealed class CarriedAssets
        {
            public string Note;
            public readonly Dictionary<string, (UnityEngine.Object asset, VoiceTake take)> ByLocale =
                new Dictionary<string, (UnityEngine.Object, VoiceTake)>(StringComparer.Ordinal);
        }

        /// <summary>
        /// Assigned assets (asset type → key → locale code → asset) of the keys that left their table: renamed graph,
        /// group change. A key its table still has is not one of them, even when another table has it too.
        /// </summary>
        private static Dictionary<(string type, string key), CarriedAssets> CollectAssetCarry(
            IReadOnlyList<ITableCollection> owned,
            List<(string table, string folder, IReadOnlyList<LocalizationKeyEntry> keys)> plan)
        {
            var keysByTable = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var planned = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (table, _, keys) in plan)
            {
                var names = new HashSet<string>(keys.Where(k => k != null && !string.IsNullOrWhiteSpace(k.Key)).Select(k => k.Key), StringComparer.Ordinal);
                keysByTable[table] = names;
                planned.UnionWith(names);
            }

            var carry = new Dictionary<(string, string), CarriedAssets>();
            foreach (var (_, typeName) in LocalizationTableNames.AssetTypes)
            {
                var suffix = LocalizationTableNames.AssetCollection(string.Empty, typeName);
                foreach (var col in owned.Where(c => c.Name.EndsWith(suffix, StringComparison.Ordinal)))
                {
                    keysByTable.TryGetValue(col.Name.Substring(0, col.Name.Length - suffix.Length), out var stillThere);
                    foreach (var key in col.Keys)
                    {
                        if (!planned.Contains(key) || (stillThere != null && stillThere.Contains(key))) continue;
                        if (!HasAsset(col, key)) continue;
                        if (!carry.TryGetValue((typeName, key), out var kept))
                            carry[(typeName, key)] = kept = new CarriedAssets();
                        if (string.IsNullOrEmpty(kept.Note)) kept.Note = col.GetNote(key);
                        foreach (var locale in col.Locales)
                        {
                            var asset = col.GetAsset(locale, key);
                            if (asset != null && !kept.ByLocale.ContainsKey(locale))
                                kept.ByLocale[locale] = (asset, col.GetTake(locale, key));
                        }
                    }
                }
            }
            return carry;
        }

        private static void ReportFlaggedWithoutTables(string libName,
            List<(string table, string folder, IReadOnlyList<LocalizationKeyEntry> keys)> plan)
        {
            int mask = LocalizationTableNames.AssetTypes.Aggregate(0, (m, t) => m | t.flag);
            int count = plan.SelectMany(p => p.keys).Count(k => k != null && (k.AssetFlags & mask) != 0);
            if (count > 0)
                Logging.Warning(LogCategory, $"[{libName}] {count} key(s) ask for a localized asset (voice, image…), but the " +
                    "localization settings only build the text tables: set Unity Table Mode to Both.");
        }

        /// <summary>
        /// A key that no longer asks for an asset keeps the one it has (reported in <paramref name="keptUnflagged"/>):
        /// unticking a box must not throw a recording away. Returns how many assets were carried over.
        /// </summary>
        private static int SyncAssetCollections(ITableStore store, string table, string folder,
            IReadOnlyList<LocalizationKeyEntry> keys, IReadOnlyList<string> locales, ITableCollection sibling,
            Dictionary<(string type, string key), CarriedAssets> carry,
            List<string> keptUnflagged, List<string> outNames)
        {
            int carried = 0;
            foreach (var (flag, typeName) in LocalizationTableNames.AssetTypes)
            {
                var desired = new HashSet<string>(StringComparer.Ordinal);
                var name = LocalizationTableNames.AssetCollection(table, typeName);
                var col = store.Find(TableKind.Asset, name);
                foreach (var k in keys)
                {
                    if (k == null || string.IsNullOrWhiteSpace(k.Key)) continue;
                    if ((k.AssetFlags & flag) != 0) desired.Add(k.Key);
                    else if (carry.ContainsKey((typeName, k.Key)) || HasAsset(col, k.Key))
                    {
                        if (desired.Add(k.Key)) keptUnflagged.Add($"{k.Key} ({name})");
                    }
                }
                if (desired.Count == 0) continue;

                outNames.Add(name);
                col ??= store.Create(TableKind.Asset, name, folder, sibling);
                if (col == null) continue;

                MoveIfNeeded(col, $"{folder}/{name}");
                EnsureLocales(col, locales);
                foreach (var key in desired)
                {
                    if (!col.EnsureKey(key) || !carry.TryGetValue((typeName, key), out var previous)) continue;
                    if (string.IsNullOrEmpty(col.GetNote(key))) col.SetNote(key, previous.Note);
                    foreach (var locale in col.Locales)
                    {
                        if (!previous.ByLocale.TryGetValue(locale, out var cell) || col.GetAsset(locale, key) != null) continue;
                        col.SetAsset(locale, key, cell.asset);
                        col.SetTake(locale, key, cell.take);
                        carried++;
                    }
                }
                foreach (var key in col.Keys.Where(k => !desired.Contains(k)).ToList())
                    col.RemoveKey(key);
                col.MarkDirty();
            }
            return carried;
        }

        private static bool HasAsset(ITableCollection col, string key)
            => col != null && col.HasKey(key) &&
               (!string.IsNullOrEmpty(col.GetNote(key)) || col.Locales.Any(l => col.GetAsset(l, key) != null));

        // ── Entries ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Adds/keeps the desired keys and removes the rest. An EMPTY value (in any locale) is filled, in order of
        /// precedence, from the value carried over from the key's previous collection, then — source locale only —
        /// from the key's default hint. A non-empty value already in this collection is never overwritten.
        /// Returns how many values were carried over.
        /// </summary>
        private static int SyncEntries(ITableCollection col, IReadOnlyList<LocalizationKeyEntry> keys,
            string sourceLocale, Dictionary<string, Dictionary<string, string>> carry)
        {
            int count = 0;
            var desired = new HashSet<string>(StringComparer.Ordinal);
            var locales = col.Locales;
            foreach (var keyEntry in keys)
            {
                if (keyEntry == null || string.IsNullOrWhiteSpace(keyEntry.Key)) continue;
                var key = keyEntry.Key;
                desired.Add(key);
                if (!col.EnsureKey(key)) continue;

                carry.TryGetValue(key, out var previous);
                foreach (var locale in locales)
                {
                    if (!string.IsNullOrEmpty(col.GetText(locale, key))) continue;

                    if (previous != null && previous.TryGetValue(locale, out var value))
                        count++;
                    else if (locale == sourceLocale && !string.IsNullOrEmpty(keyEntry.DefaultHint))
                        value = keyEntry.DefaultHint;
                    else continue;

                    col.SetText(locale, key, value);
                }
            }

            foreach (var key in col.Keys.Where(k => !desired.Contains(k)).ToList())
                col.RemoveKey(key);
            col.MarkDirty();
            return count;
        }

        private static void ReportUnreadable(string libName, IEnumerable<ITableCollection> managed)
        {
            foreach (var problem in managed.Where(c => c.ReadProblem != null).GroupBy(c => c.ReadProblem, c => c.Name))
                Logging.Warning(LogCategory, $"[{libName}] The game cannot read {string.Join(", ", problem)}: {problem.Key}.");
        }

        // ── Coverage ─────────────────────────────────────────────────────────────

        private static void ReportCoverage(string libName, List<ITableCollection> managed, IReadOnlyList<string> locales,
            LocaleValidationMode validation)
        {
            if (validation == LocaleValidationMode.Permissive) return;
            foreach (var locale in locales)
            {
                int total = 0, filled = 0;
                foreach (var col in managed)
                {
                    foreach (var key in col.Keys)
                    {
                        total++;
                        if (!string.IsNullOrEmpty(col.GetText(locale, key))) filled++;
                    }
                }
                if (total == 0 || filled >= total) continue;
                var msg = $"[{libName}] Locale '{locale}': {filled}/{total} " +
                          $"({Mathf.RoundToInt(100f * filled / total)}%), {total - filled} missing.";
                if (validation == LocaleValidationMode.Strict) Logging.Error(LogCategory, msg);
                else Logging.Warning(LogCategory, msg);
            }
        }

        // ── Source locale ─────────────────────────────────────────────────────────

        // Resolution order: the explicit code from LocalizationSettingsAsset.UnitySourceLocale, then the
        // Project Locale, then the first configured locale — the last one WITH a warning, because it is an
        // accident: authored French text would silently be filed as the 'en' source column.
        internal static string SourceLocale(ITableStore store, string libName, string sourceLocaleCode, bool warn)
        {
            var locales = store.LocaleCodes;
            if (!string.IsNullOrEmpty(sourceLocaleCode))
            {
                if (locales.Contains(sourceLocaleCode)) return sourceLocaleCode;
                if (warn) Logging.Warning(LogCategory, $"[{libName}] Unity Source Locale '{sourceLocaleCode}' " +
                    "(from the localization settings) is not among the project's locales " +
                    "(Project Settings ▸ Localization); falling back.");
            }
            var project = store.ProjectLocaleCode;
            if (!string.IsNullOrEmpty(project)) return project;
            if (warn) Logging.Warning(LogCategory, $"[{libName}] No source locale declared: neither the " +
                "settings' Unity Source Locale nor a Project Locale is set. Using the FIRST configured " +
                $"locale ('{locales[0]}') as the source — authored text will be pre-filled " +
                "into that column. Set one of the two if this is not the authoring language.");
            return locales[0];
        }
    }
}
