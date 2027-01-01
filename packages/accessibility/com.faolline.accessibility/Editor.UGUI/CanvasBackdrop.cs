using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// What a canvas draws behind a text: the graphics around it, and earlier ones covering it. Rectangles are
    /// computed from the anchors on a 1920×1080 screen; rotations are not followed, layout groups not replayed.
    /// </summary>
    internal static class CanvasBackdrop
    {
        public static ContrastBackdrop Behind(Graphic text, Canvas canvas)
        {
            var backdrop = new ContrastBackdrop();
            var under = RectIn(text.transform, canvas.transform);
            // The hierarchy order is the drawing order.
            foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic == text) break;
                if (!graphic.enabled || graphic is TMP_Text || graphic is Text || graphic is TMP_SubMeshUI) continue;
                bool around = text.transform.IsChildOf(graphic.transform);
                if (!around && !ShownBeside(graphic.transform, text.transform)) continue;
                // A layout group's rectangles are not saved: what is around is then taken to cover.
                if (!around || !Driven(graphic.transform) && !Driven(text.transform))
                {
                    var over = RectIn(graphic.transform, canvas.transform);
                    bool covers = over.xMin <= under.xMin + 0.5f && over.yMin <= under.yMin + 0.5f
                        && over.xMax >= under.xMax - 0.5f && over.yMax >= under.yMax - 0.5f;
                    if (!covers)
                    {
                        if (over.Overlaps(under) && graphic.color.a > 0f) backdrop.Unknown();
                        continue;
                    }
                }
                Add(graphic, text, backdrop);
            }
            // A button's own graphic is around its label; one on the text's object is not drawn behind it.
            return backdrop;
        }

        /// <summary>The opacity canvas groups give; an invisible one is judged as once shown.</summary>
        public static float Opacity(Transform transform)
        {
            var opacity = 1f;
            for (var t = transform; t != null; t = t.parent)
            {
                if (!t.TryGetComponent(out CanvasGroup group)) continue;
                opacity *= group.alpha <= 0f ? 1f : group.alpha;
                if (group.ignoreParentGroups) break;
            }
            return opacity;
        }

        /// <summary>Whether a control around the text is disabled, and the tint it then gives the text itself.</summary>
        public static bool Disabled(Graphic text, out Color tint)
        {
            tint = Color.white;
            var disabled = false;
            foreach (var control in text.GetComponentsInParent<Selectable>(true))
            {
                if (control.targetGraphic == text && control.transition == Selectable.Transition.ColorTint)
                    tint = (control.interactable ? control.colors.normalColor : control.colors.disabledColor)
                        * control.colors.colorMultiplier;
                disabled |= !control.interactable;
            }
            return disabled;
        }

        private static void Add(Graphic graphic, Graphic text, ContrastBackdrop backdrop)
        {
            var color = graphic.color;
            var control = graphic.GetComponent<Selectable>();
            if (control != null && control.targetGraphic == graphic && control.transition == Selectable.Transition.ColorTint)
                color *= (control.interactable ? control.colors.normalColor : control.colors.disabledColor)
                    * control.colors.colorMultiplier;
            color.a *= Opacity(graphic.transform);
            if (color.a <= 0f) return;
            // A mask hides its own graphic.
            if (graphic.TryGetComponent(out Mask mask) && !mask.showMaskGraphic) return;

            if (graphic is Image image && Plain(image.sprite) && image.material == image.defaultMaterial
                || graphic is RawImage raw && raw.texture == null && raw.material == raw.defaultMaterial)
                backdrop.Add(color);
            else backdrop.Unknown();
        }

        // No sprite, or one of Unity's white control shapes.
        private static bool Plain(Sprite sprite)
            => sprite == null || AssetDatabase.GetAssetPath(sprite) == "Resources/unity_builtin_extra"
                && new[] { "UISprite", "Background", "InputFieldBackground" }.Contains(sprite.name);

        // An inactive branch beside the text is another screen; above both, it is the screen being judged.
        private static bool ShownBeside(Transform graphic, Transform text)
        {
            for (var t = graphic; t != null && !text.IsChildOf(t); t = t.parent)
                if (!t.gameObject.activeSelf || t.TryGetComponent(out CanvasGroup group) && group.alpha <= 0f) return false;
            return true;
        }

        private static bool Driven(Transform transform)
            => transform.parent != null && transform.parent.TryGetComponent(out LayoutGroup _)
               || transform.TryGetComponent(out ContentSizeFitter _);

        private static Rect RectIn(Transform transform, Transform canvas)
        {
            if (transform == canvas) return new Rect(0f, 0f, ScreenSize(canvas).x, ScreenSize(canvas).y);
            var parent = RectIn(transform.parent, canvas);
            if (!(transform is RectTransform rect)) return parent;
            var min = parent.position + Vector2.Scale(parent.size, rect.anchorMin) + rect.offsetMin;
            var max = parent.position + Vector2.Scale(parent.size, rect.anchorMax) + rect.offsetMax;
            var pivot = min + Vector2.Scale(max - min, rect.pivot);
            var scale = new Vector2(Mathf.Abs(rect.localScale.x), Mathf.Abs(rect.localScale.y));
            return Rect.MinMaxRect(pivot.x + (min.x - pivot.x) * scale.x, pivot.y + (min.y - pivot.y) * scale.y,
                pivot.x + (max.x - pivot.x) * scale.x, pivot.y + (max.y - pivot.y) * scale.y);
        }

        private static Vector2 ScreenSize(Transform canvas)
            => new Vector2(1920f, 1080f) / SmallCanvasTextCheck.ScaleOf(canvas.GetComponent<Canvas>(), 0f);
    }
}
