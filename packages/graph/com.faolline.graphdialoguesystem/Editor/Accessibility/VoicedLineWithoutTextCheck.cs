using Faolline.Graph.Localization.Editor;
using System.Collections.Generic;
using Faolline.Accessibility.Editor;
using Faolline.GraphLocalization.Editor;
using UnityEditor;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>Lines heard in a language but not written in it: nothing to read for who cannot hear them.</summary>
    public sealed class VoicedLineWithoutTextCheck : IAccessibilityCheck
    {
        public string Title => Tr.T("Voiced lines without text");
        public string Guideline => Tr.T("Xbox Accessibility Guideline 104 (subtitles for all speech)");
        public string Hinders => Tr.T("players who are deaf or hard of hearing");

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
                            Tr.P("The line '{0}' of '{1}' has a voice but no text in '{2}'.", node.Title, graph.name, locale),
                            Tr.T("Write its text in that language."), $"{node.Id} {locale}"));
            }
        }
    }
}
