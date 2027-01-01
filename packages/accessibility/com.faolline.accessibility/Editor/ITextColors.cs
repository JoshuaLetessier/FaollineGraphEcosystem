using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// Tells the audit which colours a component gives a text during play, so that their contrast is judged. Any
    /// non-nested class implementing this, with a parameterless constructor, is found.
    /// </summary>
    public interface ITextColors
    {
        /// <summary>
        /// The colours <paramref name="component"/> gives <paramref name="element"/> of <paramref name="document"/>,
        /// each with a name telling it apart in the findings.
        /// </summary>
        /// <param name="context">What the audit looks at: only its colours are judged.</param>
        /// <param name="component">A component of the document's prefab or scene.</param>
        /// <param name="document">The document.</param>
        /// <param name="element">One of its texts.</param>
        IEnumerable<(string name, Color color)> Colors(AuditContext context, Component component, UIDocument document,
            VisualElement element);

        /// <summary>The same for a canvas text.</summary>
        IEnumerable<(string name, Color color)> Colors(AuditContext context, Component component, Component text);
    }
}
