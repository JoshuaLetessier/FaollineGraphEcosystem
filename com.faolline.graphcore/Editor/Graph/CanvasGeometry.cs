using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Where a canvas element really is. GraphElement.GetPosition() reads the layout, which stays empty until the
    /// canvas is drawn (a background tab, a canvas rebuilt after a script reload): reading it then gives (0,0).
    /// SetPosition, dragging and resizing all write the inline style, so that is read first, the layout only for
    /// a value the style does not hold.
    /// </summary>
    public static class CanvasGeometry
    {
        /// <summary>
        /// The element's rect in its parent's space. False when its position is known neither from its style nor
        /// from a real layout (then leave the saved position alone). Width / height may be NaN when unknown.
        /// </summary>
        public static bool TryGetRect(VisualElement element, out Rect rect)
        {
            rect = default;
            if (element == null) return false;
            var laid = element.layout;
            float x = Pick(element.style.left, laid.x);
            float y = Pick(element.style.top, laid.y);
            float w = Pick(element.style.width, laid.width);
            float h = Pick(element.style.height, laid.height);
            if (float.IsNaN(x) || float.IsNaN(y)) return false;
            // A layout never computed reads (0,0,NaN,NaN): not a position.
            bool fromStyle = element.style.left.keyword == StyleKeyword.Undefined && element.style.top.keyword == StyleKeyword.Undefined;
            if (!fromStyle && float.IsNaN(laid.width)) return false;
            rect = new Rect(x, y, w, h);
            return true;
        }

        private static float Pick(StyleLength value, float fallback)
            => value.keyword == StyleKeyword.Undefined && value.value.unit == LengthUnit.Pixel ? value.value.value : fallback;
    }
}
