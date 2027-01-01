using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Sounds of the build with no caption, not declared silent nor told by something else.</summary>
    public sealed class CaptionlessSoundCheck : IAccessibilityCheck
    {
        public string Title => Tr.T("Sounds without a caption");
        public string Guideline => Tr.T("Xbox Accessibility Guideline 104, Game Accessibility Guidelines (Hearing)");
        public string Hinders => Tr.T("players who are deaf or hard of hearing, or play with the sound off");

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            var told = new HashSet<AudioClip>(AssetDatabase.FindAssets("t:" + nameof(CaptionCatalogue))
                .Select(guid => AssetDatabase.LoadAssetAtPath<CaptionCatalogue>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(c => c != null)
                .SelectMany(c => c.entries)
                .Where(e => e != null)
                .SelectMany(e => e.sounds));
            foreach (var exclusion in Auditor.Found<ICaptionExclusion>()) told.UnionWith(exclusion.Excluded(context));

            foreach (var (path, clip) in context.Assets<AudioClip>())
            {
                if (clip == null || told.Contains(clip) || context.Record.IsSilent(path)) continue;
                findings.Add(new AuditFinding(path, Tr.P("The sound '{0}' has no caption.", clip.name),
                    Tr.T("Describe it in a caption catalogue, or declare that it carries no information.")));
            }
        }
    }
}
