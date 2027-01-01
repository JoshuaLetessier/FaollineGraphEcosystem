using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// The backgrounds drawn before a text in its panel: those of the elements around it, and of earlier elements
    /// covering it. UI Toolkit applies opacity element by element, so each layer is blended on its own.
    /// </summary>
    internal static class DocumentBackdrop
    {
        public static ContrastBackdrop Behind(TextElement text, VisualElement root)
        {
            var backdrop = new ContrastBackdrop();
            Walk(root, text, 1f, backdrop);
            return backdrop;
        }

        /// <summary>The opacity of the element and those around it; an invisible one is judged as once shown.</summary>
        public static float Opacity(VisualElement element)
        {
            var opacity = 1f;
            for (var e = element; e != null; e = e.hierarchy.parent)
                opacity *= Shown(e.resolvedStyle.opacity);
            return opacity;
        }

        private static float Shown(float opacity) => opacity <= 0f ? 1f : opacity;

        // In drawing order; true once the text is reached, as what follows is drawn over it.
        private static bool Walk(VisualElement element, TextElement text, float opacity, ContrastBackdrop backdrop)
        {
            opacity *= Shown(element.resolvedStyle.opacity);
            bool around = false;
            for (var e = (VisualElement)text; e != null && !around; e = e.hierarchy.parent) around = e == element;

            var style = element.resolvedStyle;
            if (!around && (style.display == DisplayStyle.None || style.visibility == Visibility.Hidden
                    || style.opacity <= 0f)) return false;
            // A text that is hidden has no layout: what is around is all that can be told.
            if (element == text || around && !LaidOut(text)) Add(element, opacity, backdrop);
            else
            {
                var under = text.worldBound;
                var over = element.worldBound;
                bool covers = over.xMin <= under.xMin + 0.5f && over.yMin <= under.yMin + 0.5f
                    && over.xMax >= under.xMax - 0.5f && over.yMax >= under.yMax - 0.5f;
                if (covers && (around || over.Overlaps(under))) Add(element, opacity, backdrop);
                else if (over.Overlaps(under) && Painted(element)) backdrop.Unknown();
            }

            if (element == text) return true;
            for (int i = 0; i < element.hierarchy.childCount; i++)
                if (Walk(element.hierarchy[i], text, opacity, backdrop)) return true;
            return false;
        }

        private static bool LaidOut(VisualElement element)
        {
            if (!(element.worldBound.width > 0f && element.worldBound.height > 0f)) return false;
            for (var e = element; e != null; e = e.hierarchy.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        private static bool Painted(VisualElement element)
            => HasImage(element) || element.resolvedStyle.backgroundColor.a > 0f;

        private static bool HasImage(VisualElement element)
        {
            var image = element.resolvedStyle.backgroundImage;
            return image.texture != null || image.sprite != null || image.renderTexture != null
                || image.vectorImage != null;
        }

        private static void Add(VisualElement element, float opacity, ContrastBackdrop backdrop)
        {
            if (HasImage(element))
            {
                backdrop.Unknown();
                return;
            }
            var color = element.resolvedStyle.backgroundColor;
            color.a *= opacity;
            backdrop.Add(color);
        }
    }
}
