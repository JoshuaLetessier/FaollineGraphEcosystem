using System.Collections.Generic;
using Faolline.Accessibility.Editor;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>Puts <see cref="LocalizedSoundLoading"/>'s warning in the accessibility audit.</summary>
    public sealed class PreloadedVoiceCheck : IAccessibilityCheck
    {
        public string Title => Tr.T("Voices loaded at launch");
        public string Guideline => Tr.T("Not an accessibility recommendation: memory, on the devices players have");
        public string Hinders => Tr.T("players on devices with little memory");

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            var warning = LocalizedSoundLoading.Warning();
            var paths = LocalizedSoundLoading.PreloadedPaths();
            if (warning != null && paths.Count > 0)
                findings.Add(new AuditFinding(paths[0], warning, Tr.T("See 'Voices and memory' in graphlocalization.")));
        }
    }
}
