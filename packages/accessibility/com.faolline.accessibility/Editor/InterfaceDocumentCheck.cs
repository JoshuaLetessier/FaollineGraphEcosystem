using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// UI Toolkit: documents that do not apply the reading settings, and texts that do not follow the text size.
    /// Elements created by code during play are not seen.
    /// </summary>
    public sealed class InterfaceDocumentCheck : IAccessibilityCheck
    {
        public string Title => Tr.T("Interface documents (UI Toolkit; elements created by code are not seen)");
        public string Guideline => Tr.T("Xbox Accessibility Guideline 101 (text resizable up to 200 %)");
        public string Hinders => Tr.T("players with low vision");

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            var sizers = Auditor.Found<ITextSizer>().ToList();
            var owners = context.Components<MonoBehaviour>().Where(c => c.component != null).ToList();

            foreach (var (path, document) in context.Components<UIDocument>())
            {
                // The caption view sizes its own lines.
                if (document.visualTreeAsset == null || document.GetComponent<CaptionView>() != null) continue;
                var place = AuditContext.PlaceOf(document.transform);
                if (document.GetComponent<ToolkitReadingApplier>() == null)
                {
                    findings.Add(new AuditFinding(path, Tr.P("'{0}' does not apply the player's reading settings.", place),
                        Tr.T("Add ToolkitReadingApplier next to its UIDocument, then mark texts with the class a11y-text."),
                        place));
                    continue;
                }

                var root = document.visualTreeAsset.CloneTree();
                foreach (var element in root.Query<TextElement>().ToList())
                {
                    if (string.IsNullOrEmpty(element.text) && IsControlPart(element)) continue;
                    if (Marked(element) || owners.Any(o => sizers.Any(s => s.Sizes(o.component, document, element))))
                        continue;
                    var name = !string.IsNullOrEmpty(element.name) ? element.name
                        : !string.IsNullOrEmpty(element.text) ? element.text : element.GetType().Name;
                    findings.Add(new AuditFinding(path, Tr.P("The text '{0}' of '{1}' does not follow the text size.", name, place),
                        Tr.T("Give it, or a parent, the class a11y-text."), $"{place}/{ElementPlace(element)}"));
                }
            }
        }

        private static bool Marked(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
                if (e.ClassListContains(ToolkitReadingApplier.TextClass)) return true;
            return false;
        }

        // The empty text inside one of Unity's controls, as opposed to a label or button of the game.
        internal static bool IsControlPart(VisualElement element)
            => element.GetClasses().Any(c => c.StartsWith("unity-") && (c.Contains("__") || c.Contains("--inner-")));

        internal static string ElementPlace(VisualElement element, VisualElement root = null)
        {
            var parts = new List<string>();
            for (var e = element; e != root && e.parent != null; e = e.parent)
            {
                if (string.IsNullOrEmpty(e.name))
                {
                    parts.Add($"{e.GetType().Name}{e.parent.IndexOf(e)}");
                    continue;
                }
                // Twins are told apart, so that setting one aside keeps the other.
                int twin = 0;
                for (int i = 0; i < e.parent.IndexOf(e); i++)
                    if (e.parent[i].name == e.name) twin++;
                parts.Add(twin > 0 ? $"{e.name}#{twin}" : e.name);
            }
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
