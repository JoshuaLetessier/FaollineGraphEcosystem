using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Editor
{
    /// <summary>The lines of the ready-made caption view, at the size set on it.</summary>
    public sealed class CaptionTextCreator : ITextCreator
    {
        public IEnumerable<TextElement> Create(Component component, UIDocument document, VisualElement root)
        {
            if (!(component is CaptionView) || component.GetComponent<UIDocument>() != document) yield break;
            var label = new Label { name = "caption" };
            label.AddToClassList(CaptionView.CaptionClass);
            CaptionView.Colour(label);
            label.style.fontSize = new SerializedObject(component).FindProperty("fontSize").floatValue;
            root.Add(label);
            yield return label;
        }
    }
}
