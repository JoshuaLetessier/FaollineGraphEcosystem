using System.Collections.Generic;
using Faolline.Accessibility.Editor;
using Faolline.GraphLocalization.Editor;
using UnityEditor;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>Lines heard in a language but not written in it: nothing to read for who cannot hear them.</summary>
    public sealed class VoicedLineWithoutTextCheck : IAccessibilityCheck
    {
        public string Title => "Voiced lines without text";
        public string Guideline => "Xbox Accessibility Guideline 104 (subtitles for all speech)";
        public string Hinders => "players who are deaf or hard of hearing";

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            foreach (var (_, graph) in context.Assets<DialogueGraph>())
                Look(graph, new LocalizedLineTable(graph, DialogueLocalizationKeys.ForLine), findings);
        }

        internal static void Look(DialogueGraph graph, LocalizedLineTable lines, List<AuditFinding> findings)
        {
            var path = AssetDatabase.GetAssetPath(graph);
            foreach (var node in graph.Nodes)
            {
                if (!(node is DialogueLineNodeData)) continue;
                foreach (var locale in lines.Locales)
                    if (lines.GetVoice(locale, node) != null && string.IsNullOrEmpty(lines.GetText(locale, node)))
                        findings.Add(new AuditFinding(path,
                            $"The line '{node.Title}' of '{graph.name}' has a voice but no text in '{locale}'.",
                            "Write its text in that language.", $"{node.Id} {locale}"));
            }
        }
    }
}
