using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Editor
{
    /// <summary>One text of a rebuilt document, and where to report it.</summary>
    internal struct DocumentText
    {
        public TextElement Element;

        /// <summary>The root of the hidden panel.</summary>
        public VisualElement Root;

        public UIDocument Document;

        /// <summary>The components of the same prefab or scene.</summary>
        public List<Component> Owners;

        public string Path;
        public string Place;

        /// <summary>For a text created during play, what it is.</summary>
        public string Made;

        /// <summary>Pixels on screen of one unit of the element.</summary>
        public float Scale;
    }
}
