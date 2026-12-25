using System.Collections.Generic;
using Faolline.GraphDialogue.Reading;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphDialogue.UI
{
    /// <summary>
    /// Scales UI Toolkit texts from their authored size, and gives the authored style back at a scale of 1.
    /// A size that comes from a style sheet is only known once the element is laid out: it is applied then.
    /// </summary>
    internal sealed class UIToolkitTextScale
    {
        private readonly Dictionary<VisualElement, (StyleLength inline, float size)> _authored =
            new Dictionary<VisualElement, (StyleLength, float)>();

        internal void Apply(VisualElement element, float scale)
        {
            if (element == null) return;
            bool authoredScale = Mathf.Approximately(scale, 1f);
            if (!_authored.TryGetValue(element, out var authored))
            {
                if (authoredScale) return;
                var inline = element.style.fontSize;
                float size;
                if (inline.keyword == StyleKeyword.Undefined && inline.value.unit == LengthUnit.Pixel)
                    size = inline.value.value;
                else if (element.panel != null && !float.IsNaN(element.layout.width))
                    size = element.resolvedStyle.fontSize;
                else
                {
                    element.UnregisterCallback<GeometryChangedEvent>(OnLaidOut);
                    element.RegisterCallback<GeometryChangedEvent>(OnLaidOut);
                    return;
                }
                authored = (inline, size);
                _authored.Add(element, authored);
            }
            element.style.fontSize = authoredScale ? authored.inline : new StyleLength(authored.size * scale);
        }

        internal void Forget(VisualElement element) => _authored.Remove(element);

        private void OnLaidOut(GeometryChangedEvent e)
        {
            var element = (VisualElement)e.currentTarget;
            element.UnregisterCallback<GeometryChangedEvent>(OnLaidOut);
            Apply(element, DialogueReadingSettings.Current.TextScale);
        }
    }
}
