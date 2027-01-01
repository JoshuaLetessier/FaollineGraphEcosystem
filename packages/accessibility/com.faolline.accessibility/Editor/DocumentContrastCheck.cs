using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>The contrast of the texts of interface documents; each subclass lists one kind of verdict.</summary>
    public abstract class DocumentContrastCheck : IAccessibilityCheck
    {
        /// <inheritdoc/>
        public abstract string Title { get; }

        /// <inheritdoc/>
        public string Guideline => Tr.T("Xbox Accessibility Guideline 102 (contrast)");

        /// <inheritdoc/>
        public string Hinders => Tr.T("players with low vision");

        private protected abstract ContrastVerdict Wanted { get; }

        /// <inheritdoc/>
        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            var screen = context.Record.Screen;
            var dpi = context.Record.MobileDpi;
            var creators = Auditor.Found<ITextCreator>().ToList();
            var colorers = Auditor.Found<ITextColors>().ToList();
            var found = new ContrastFindings(Wanted);

            DocumentTexts.Visit(context, creators, screen == AuditScreen.Mobile ? dpi : 0f, text =>
            {
                var element = text.Element;
                var style = element.resolvedStyle;
                var (size, _) = SmallDocumentTextCheck.SmallestSize(element);
                var minimum = ContrastFindings.Minimum(size * SmallDocumentTextCheck.BodyRatio(element) * text.Scale,
                    !element.enabledInHierarchy, screen, dpi);
                var backdrop = DocumentBackdrop.Behind(element, text.Root);
                var opacity = DocumentBackdrop.Opacity(element);
                Color? outline = null;
                if (style.unityTextOutlineWidth * text.Scale >= 1f)
                {
                    var around = style.unityTextOutlineColor;
                    around.a *= opacity;
                    outline = around;
                }

                void Judge(Color color, string named)
                {
                    color.a *= opacity;
                    found.Add(text.Path, text.Place, text.Made, named, backdrop, color, outline, minimum);
                }

                Judge(style.color, null);
                foreach (var colorer in colorers)
                foreach (var owner in text.Owners)
                foreach (var (name, color) in colorer.Colors(context, owner, text.Document, element))
                    Judge(color, name);
            });

            found.AddTo(findings);
        }
    }
}
