using Faolline.Graph.Localization.Editor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Faolline.Graph;
using Faolline.GraphLocalization.Editor;
using Faolline.EditorTools;
using UnityEditor;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>Writes the spreadsheet of the lines and one script per character into a folder.</summary>
    internal static class VoiceScriptExport
    {
        /// <param name="graphs">Every dialogue of the project: file names are unique across all of them.</param>
        public static VoiceScriptReport Run(IReadOnlyList<DialogueGraph> graphs,
            Func<DialogueGraph, Func<BaseNodeData, string>, LocalizedLineTable> table, VoiceScriptOptions options,
            string folder)
        {
            var report = new VoiceScriptReport();
            var all = new List<(DialogueGraph graph, VoiceScriptLine line)>();
            string sourceLocale = null;
            foreach (var graph in graphs)
            {
                var opened = table(graph, DialogueLocalizationKeys.ForLine);
                sourceLocale ??= opened.SourceLocale;
                if (opened.CanBuild && (options.Dialogue == null || options.Dialogue == graph)) report.WithoutTable.Add(graph.name);
                all.AddRange(VoiceScriptCollector.Collect(graph, table, options.Locale).Select(line => (graph, line)));
            }
            report.LongNames = VoiceFileNames.Assign(all.Select(a => a.line).ToList());

            var lines = all.Where(a => options.Dialogue == null || a.graph == options.Dialogue).Select(a => a.line)
                .Where(l => options.Speaker == null || l.SpeakerId == options.Speaker)
                .ToList();
            // Before "what is left", which holds voiced lines only: the others must still be told about.
            report.Unvoiced = lines.Count(l => !l.Voiced);
            if (options.OnlyLeft) lines.RemoveAll(l => !l.LeftToRecord);
            report.Lines = lines.Count;

            var names = SpeakerNames();
            string NameOf(string id) => string.IsNullOrEmpty(id) ? Tr.T("(no speaker)")
                : names.TryGetValue(id, out var name) ? name : id;

            var language = VoiceFileNames.Part(options.Locale);
            var bom = new UTF8Encoding(true);
            File.WriteAllText(Path.Combine(folder, $"lines_{language}.csv"),
                VoiceScriptCsv.Write(lines, options.Locale != sourceLocale, NameOf), bom);

            var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var character in lines.Where(l => l.Voiced).GroupBy(l => l.SpeakerId).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var name = VoiceFileNames.Part(character.Key.Length > 0 ? character.Key : "nospeaker");
                var file = $"script_{name}_{language}";
                for (int i = 2; !written.Add(file); i++) file = $"script_{name}-{i}_{language}";
                File.WriteAllText(Path.Combine(folder, file + ".html"),
                    VoiceScriptHtml.Write(NameOf(character.Key), options.Locale, character.ToList(), NameOf), new UTF8Encoding(false));
                report.Scripts++;
            }
            // Named, not deleted: the folder is the developer's.
            report.OldScripts.AddRange(Directory.GetFiles(folder, $"script_*_{language}.html").Select(Path.GetFileName)
                .Where(f => !written.Contains(Path.GetFileNameWithoutExtension(f))).OrderBy(f => f, StringComparer.Ordinal));
            return report;
        }

        /// <summary>Every dialogue of the project, in asset-path order.</summary>
        public static List<DialogueGraph> AllDialogues()
            => AssetDatabase.FindAssets("t:DialogueGraph").Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<DialogueGraph>)
                .Where(g => g != null).ToList();

        // The display name of each speaker id that has an asset.
        private static Dictionary<string, string> SpeakerNames()
        {
            var names = new Dictionary<string, string>();
            foreach (var path in AssetDatabase.FindAssets("t:Speaker").Select(AssetDatabase.GUIDToAssetPath)
                         .OrderBy(p => p, StringComparer.Ordinal))
            {
                var speaker = AssetDatabase.LoadAssetAtPath<Speaker>(path);
                if (speaker == null || string.IsNullOrEmpty(speaker.SpeakerId) || names.ContainsKey(speaker.SpeakerId)) continue;
                // "Speaker" is what a new asset holds before anyone names it.
                var name = speaker.DisplayNameFallback;
                if (!string.IsNullOrEmpty(name) && name != "Speaker") names[speaker.SpeakerId] = name;
            }
            return names;
        }
    }
}
