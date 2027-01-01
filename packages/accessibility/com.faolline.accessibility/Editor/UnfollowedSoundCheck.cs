using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Sound sources of the build the player's volumes do not reach, but for the master.</summary>
    public sealed class UnfollowedSoundCheck : IAccessibilityCheck
    {
        public string Title => Tr.T("Sounds that follow no volume");
        public string Guideline => Tr.T("Xbox Accessibility Guideline 105, Game Accessibility Guidelines (Hearing)");
        public string Hinders => Tr.T("players who cannot follow speech over the other sounds");

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            var given = new HashSet<AudioSource>();
            foreach (var exclusion in Auditor.Found<IVolumeExclusion>()) given.UnionWith(exclusion.Excluded(context));

            foreach (var (path, source) in context.Components<AudioSource>())
            {
                if (given.Contains(source)
                    || source.GetComponents<VolumedSource>().Any(v => v.Source == source && v.Category != null)) continue;
                findings.Add(new AuditFinding(path, Tr.P("The sound source '{0}' follows no volume.", source.name),
                    Tr.T("Add a Volumed Source component to it and choose its category."),
                    AuditContext.PlaceOf(source.transform)));
            }
        }
    }
}
