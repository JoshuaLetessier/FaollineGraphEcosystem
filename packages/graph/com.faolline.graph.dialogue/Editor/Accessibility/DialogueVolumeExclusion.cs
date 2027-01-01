using System.Collections.Generic;
using Faolline.Accessibility.Editor;
using Faolline.Graph.Dialogue.UI;
using UnityEditor;
using UnityEngine;

namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>A dialogue driver gives its voice source the speech volume when it plays: nothing to add.</summary>
    public sealed class DialogueVolumeExclusion : IVolumeExclusion
    {
        public IEnumerable<AudioSource> Excluded(AuditContext context)
        {
            // Every driver, those of prefab instances too: a scene may point one at another source.
            foreach (var (_, root) in context.Hierarchies)
            foreach (var driver in root.GetComponentsInChildren<DialogueDriver>(true))
            foreach (var source in VoiceSources(driver))
                yield return source;
        }

        internal static IEnumerable<AudioSource> VoiceSources(DialogueDriver driver)
        {
            var voice = new SerializedObject(driver).FindProperty("voiceSource").objectReferenceValue as AudioSource;
            // With the sources of the prefabs it comes from: those are the ones audited.
            for (var source = voice; source != null; source = PrefabUtility.GetCorrespondingObjectFromSource(source))
                yield return source;
        }
    }
}
