using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Scales UI Toolkit texts from their authored size, and gives the authored style back at a scale of 1.
    /// The authored size is remembered once per element, whoever asks: a text is never scaled twice. A size that
    /// comes from a style sheet is only known once the element is laid out, and is applied then.
    /// </summary>
    public static class ToolkitTextScale
    {
        private sealed class Authored
        {
            public StyleLength Inline;
            public float Size;
        }

        private static readonly ConditionalWeakTable<VisualElement, Authored> Cache =
            new ConditionalWeakTable<VisualElement, Authored>();
        private static readonly ConditionalWeakTable<VisualElement, StrongBox<float>> Pending =
            new ConditionalWeakTable<VisualElement, StrongBox<float>>();

        /// <summary>Shows <paramref name="element"/>'s text at <paramref name="scale"/> times its authored size.</summary>
        public static void Apply(VisualElement element, float scale)
        {
            if (element == null) return;
            bool authoredScale = Mathf.Approximately(scale, 1f);
            if (!Cache.TryGetValue(element, out var authored))
            {
                if (authoredScale) { Pending.Remove(element); return; }
                if (!TryCapture(element, out authored))
                {
                    Pending.GetValue(element, _ => new StrongBox<float>()).Value = scale;
                    element.UnregisterCallback<GeometryChangedEvent>(OnLaidOut);
                    element.RegisterCallback<GeometryChangedEvent>(OnLaidOut);
                    return;
                }
            }
            element.style.fontSize = authoredScale ? authored.Inline : new StyleLength(authored.Size * scale);
        }

        // Reading every authored size before changing any keeps a child from inheriting a scaled one.
        internal static void Capture(VisualElement element)
        {
            if (element != null && !Cache.TryGetValue(element, out _)) TryCapture(element, out _);
        }

        private static bool TryCapture(VisualElement element, out Authored authored)
        {
            authored = null;
            var inline = element.style.fontSize;
            float size;
            if (inline.keyword == StyleKeyword.Undefined && inline.value.unit == LengthUnit.Pixel)
                size = inline.value.value;
            else if (element.panel != null && !float.IsNaN(element.layout.width))
                size = element.resolvedStyle.fontSize;
            else
                return false;
            authored = new Authored { Inline = inline, Size = size };
            Cache.Add(element, authored);
            return true;
        }

        private static void OnLaidOut(GeometryChangedEvent e)
        {
            var element = (VisualElement)e.currentTarget;
            element.UnregisterCallback<GeometryChangedEvent>(OnLaidOut);
            if (!Pending.TryGetValue(element, out var scale)) return;
            Pending.Remove(element);
            Apply(element, scale.Value);
        }
    }
}
