using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// Tells the audit which texts a component creates during play, so that their size is judged. Any non-nested class
    /// implementing this, with a parameterless constructor, is found.
    /// </summary>
    public interface ITextCreator
    {
        /// <summary>
        /// Adds to <paramref name="root"/> the texts <paramref name="component"/> will create in
        /// <paramref name="document"/>, where and as it creates them (parent, classes, inline styles), and returns them.
        /// Each one's <see cref="VisualElement.name"/> tells it apart in the findings. <paramref name="root"/> is a
        /// copy of the document: nothing of the project is changed.
        /// </summary>
        IEnumerable<TextElement> Create(Component component, UIDocument document, VisualElement root);
    }
}
