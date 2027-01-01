using Faolline.Graph.Localization.Editor;
using System.Collections.Generic;
using Faolline.Accessibility.Editor;
using Faolline.GraphLocalization.Editor;
using UnityEngine;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>Recorded lines are told by their subtitles: they need no caption.</summary>
    public sealed class DialogueCaptionExclusion : ICaptionExclusion
    {
        public IEnumerable<AudioClip> Excluded(AuditContext context)
        {
            foreach (var (_, graph) in context.Assets<DialogueGraph>())
            foreach (var clip in Voices(graph, new LocalizedLineTable(graph, DialogueLocalizationKeys.ForLine)))
                yield return clip;
        }

        internal static IEnumerable<AudioClip> Voices(DialogueGraph graph, LocalizedLineTable lines)
        {
            foreach (var node in graph.Nodes)
            {
                if (!(node is DialogueLineNodeData)) continue;
                foreach (var locale in lines.Locales)
                {
                    var voice = lines.GetVoice(locale, node);
                    if (voice != null) yield return voice;
                }
            }
        }
    }
}
