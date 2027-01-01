using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Editor
{
    /// <summary>A component that sizes texts itself, so the audit must not report them as not following.</summary>
    public interface ITextSizer
    {
        /// <summary>The objects whose texts <paramref name="component"/> sizes, with their children.</summary>
        IEnumerable<GameObject> SizedObjects(Component component);

        /// <summary>Whether <paramref name="component"/> sizes <paramref name="element"/> of <paramref name="document"/>.</summary>
        bool Sizes(Component component, UIDocument document, VisualElement element);
    }
}
