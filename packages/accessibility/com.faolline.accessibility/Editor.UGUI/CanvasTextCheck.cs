using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Texts on a canvas that do not follow the player's text size.</summary>
    public sealed class CanvasTextCheck : IAccessibilityCheck
    {
        public string Title => Tr.T("Canvas texts");
        public string Guideline => Tr.T("Xbox Accessibility Guideline 101 (text resizable up to 200 %)");
        public string Hinders => Tr.T("players with low vision");

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            var sizers = Auditor.Found<ITextSizer>().ToList();
            var sized = new HashSet<GameObject>(context.Components<MonoBehaviour>()
                .Where(c => c.component != null)
                .SelectMany(c => sizers.SelectMany(s => s.SizedObjects(c.component)))
                .Where(o => o != null));

            foreach (var (path, text) in context.Components<TMP_Text>())
            {
                // A text in the world, not on a canvas, is not concerned.
                if (!(text is TextMeshProUGUI) || text.GetComponent<ReadableText>() != null || IsSized(text.transform, sized))
                    continue;
                Add(findings, path, text.transform, Tr.T("Add ReadableText next to it."));
            }
            foreach (var (path, text) in context.Components<Text>())
                if (!IsSized(text.transform, sized))
                    Add(findings, path, text.transform, Tr.T("Use a TextMeshPro text with ReadableText: the legacy one cannot follow."));
        }

        private static bool IsSized(Transform transform, HashSet<GameObject> sized)
        {
            for (var t = transform; t != null; t = t.parent)
                if (sized.Contains(t.gameObject)) return true;
            return false;
        }

        private static void Add(List<AuditFinding> findings, string path, Transform transform, string advice)
        {
            var place = AuditContext.PlaceOf(transform);
            findings.Add(new AuditFinding(path, Tr.P("The text '{0}' does not follow the text size.", place), advice, place));
        }
    }
}
