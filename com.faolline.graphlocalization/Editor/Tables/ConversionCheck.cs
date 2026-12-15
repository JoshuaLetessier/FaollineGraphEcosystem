using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Faolline.GraphLogging;
using UnityEditor;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// Compares the tables of <c>com.unity.localization</c> with the built-in ones Unity 6.7's <i>Upgrade to Built-in
    /// Localization</i> made of them, key by key and language by language. Only reports: the conversion itself is
    /// Unity's. Needs the old tables, so it has to run before they are deleted.
    /// </summary>
    internal static class ConversionCheck
    {
        public const string MenuPath = "Faolline/Localization/Verify Conversion To Built-in Localization";

        private const string LogCategory = "GraphLocalization.Validation";
        private const int ReportedEntries = 50;

        public sealed class Result
        {
            public int Tables;
            public int Values;
            public readonly List<string> Differences = new List<string>();
        }

        [MenuItem(MenuPath, true)]
        private static bool CanRun()
            => TableStores.Find(UnityLocalizationBackend.Package) != null && TableStores.Find(UnityLocalizationBackend.BuiltIn) != null;

        [MenuItem(MenuPath)]
        private static void Run()
        {
            var old = TableStores.Find(UnityLocalizationBackend.Package);
            var converted = TableStores.Find(UnityLocalizationBackend.BuiltIn);
            if (old.IsInUse)
            {
                Logging.Report(LogCategory, "This project still uses the com.unity.localization tables: nothing to verify.");
                return;
            }
            var result = Compare(old, converted);
            if (result.Tables == 0)
                Logging.Report(LogCategory, "The com.unity.localization tables are no longer in the project: nothing to compare with.");
            else if (result.Differences.Count == 0)
                Logging.Report(LogCategory, $"Conversion verified: {result.Values} text(s) and asset(s) of {result.Tables} table(s) " +
                    "are all in the built-in tables.");
            else
                Logging.Warning(LogCategory, Format(result));
        }

        /// <summary>
        /// Every value of <paramref name="from"/> that <paramref name="to"/> does not hold in the table of the same name.
        /// Values only <paramref name="to"/> has are not differences.
        /// </summary>
        /// <param name="folder">Compare only the collections under this folder (tests); null for all.</param>
        public static Result Compare(ITableStore from, ITableStore to, string folder = null)
        {
            var result = new Result();
            foreach (var kind in new[] { TableKind.Text, TableKind.Asset })
                foreach (var source in from.Collections(kind))
                {
                    if (folder != null && !source.AssetPath.StartsWith(folder + "/", StringComparison.Ordinal)) continue;
                    result.Tables++;
                    var target = to.Find(kind, source.Name);
                    if (target == null) result.Differences.Add($"{source.Name}: table missing");
                    else Compare(kind, source, target, result);
                }
            return result;
        }

        private static void Compare(TableKind kind, ITableCollection source, ITableCollection target, Result result)
        {
            var missingLocales = source.Locales.Except(target.Locales).ToList();
            foreach (var locale in missingLocales) result.Differences.Add($"{source.Name}: language '{locale}' missing");

            foreach (var key in source.Keys)
            {
                if (!target.HasKey(key))
                {
                    result.Differences.Add($"{source.Name} / {key}: key missing");
                    continue;
                }
                foreach (var locale in source.Locales)
                {
                    if (missingLocales.Contains(locale)) continue;
                    if (kind == TableKind.Text)
                    {
                        var text = source.GetText(locale, key);
                        if (string.IsNullOrEmpty(text)) continue;
                        result.Values++;
                        var found = target.GetText(locale, key);
                        if (found != text) result.Differences.Add($"{source.Name} / {key} [{locale}]: \"{text}\" → \"{found}\"");
                    }
                    else
                    {
                        var asset = source.GetAsset(locale, key);
                        if (asset == null) continue;
                        result.Values++;
                        var found = target.GetAsset(locale, key);
                        if (found != asset)
                            result.Differences.Add($"{source.Name} / {key} [{locale}]: {asset.name} → {(found != null ? found.name : "nothing")}");
                    }
                }
            }
        }

        private static string Format(Result result)
        {
            var text = new StringBuilder($"{result.Differences.Count} difference(s) between the com.unity.localization tables " +
                "and the built-in ones. Anything edited or rebuilt since the conversion is listed too. Keep the old tables until this is settled.");
            foreach (var difference in result.Differences.Take(ReportedEntries)) text.Append("\n  • ").Append(difference);
            if (result.Differences.Count > ReportedEntries) text.Append($"\n  … and {result.Differences.Count - ReportedEntries} more.");
            return text.ToString();
        }
    }
}
