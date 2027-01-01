using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Faolline.Accessibility.Editor
{
    /// <summary>The contrast of canvas texts; each subclass lists one kind of verdict.</summary>
    public abstract class CanvasContrastCheck : IAccessibilityCheck
    {
        /// <inheritdoc/>
        public abstract string Title { get; }

        /// <inheritdoc/>
        public string Guideline => Tr.T("Xbox Accessibility Guideline 102 (contrast)");

        /// <inheritdoc/>
        public string Hinders => Tr.T("players with low vision");

        private protected abstract ContrastVerdict Wanted { get; }

        /// <inheritdoc/>
        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            var screen = context.Record.Screen;
            var dpi = context.Record.MobileDpi;
            var colorers = Auditor.Found<ITextColors>().ToList();
            var found = new ContrastFindings(Wanted);

            foreach (var (path, root) in context.Hierarchies)
            {
                var owners = root.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null).ToList();
                foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                {
                    if (!(graphic is TMP_Text) && !(graphic is Text)) continue;
                    var canvas = graphic.GetComponentsInParent<Canvas>(true).LastOrDefault();
                    if (canvas == null || canvas.renderMode == RenderMode.WorldSpace) continue;

                    var scale = SmallCanvasTextCheck.PixelsPerUnit(graphic, canvas, screen == AuditScreen.Mobile ? dpi : 0f);
                    var (size, ratio) = SmallCanvasTextCheck.SizeOf(graphic);
                    var disabled = CanvasBackdrop.Disabled(graphic, out var tint);
                    var minimum = ContrastFindings.Minimum(size * ratio * scale, disabled, screen, dpi);
                    var backdrop = CanvasBackdrop.Behind(graphic, canvas);
                    var opacity = CanvasBackdrop.Opacity(graphic.transform);
                    var outline = Outline(graphic, size, scale);
                    if (outline is Color around) outline = new Color(around.r, around.g, around.b, around.a * opacity);

                    var key = (path, place: AuditContext.PlaceOf(graphic.transform));
                    if (PrefabUtility.IsPartOfPrefabInstance(graphic))
                    {
                        var source = PrefabUtility.GetCorrespondingObjectFromSource(graphic);
                        if (source != null) key = (AssetDatabase.GetAssetPath(source), AuditContext.PlaceOf(source.transform));
                    }

                    void Judge(Color color, string named)
                    {
                        color *= tint;
                        color.a *= opacity;
                        found.Add(key.path, key.place, null, named, backdrop, color, outline, minimum);
                    }

                    foreach (var color in ColorsOf(graphic)) Judge(color, null);
                    foreach (var colorer in colorers)
                    foreach (var owner in owners)
                    foreach (var (name, color) in colorer.Colors(context, owner, graphic))
                        Judge(color, name);
                }
            }

            found.AddTo(findings);
        }

        // A gradient is judged on each of its colours.
        private static IEnumerable<Color> ColorsOf(Graphic graphic)
        {
            if (!(graphic is TMP_Text text))
            {
                yield return graphic.color;
                yield break;
            }
            var face = text.fontSharedMaterial != null && text.fontSharedMaterial.HasProperty(ShaderUtilities.ID_FaceColor)
                ? text.fontSharedMaterial.GetColor(ShaderUtilities.ID_FaceColor)
                : Color.white;
            var tint = text.color * face;
            if (!text.enableVertexGradient)
            {
                yield return tint;
                yield break;
            }
            var gradient = text.colorGradientPreset != null
                ? new VertexGradient(text.colorGradientPreset.topLeft, text.colorGradientPreset.topRight,
                    text.colorGradientPreset.bottomLeft, text.colorGradientPreset.bottomRight)
                : text.colorGradient;
            yield return tint * gradient.topLeft;
            yield return tint * gradient.topRight;
            yield return tint * gradient.bottomLeft;
            yield return tint * gradient.bottomRight;
        }

        // The colour of an outline at least a pixel wide on screen. Shadows do not count.
        private static Color? Outline(Graphic graphic, float size, float scale)
        {
            if (graphic is TMP_Text text)
            {
                var material = text.fontSharedMaterial;
                if (material == null || text.font == null || !material.HasProperty(ShaderUtilities.ID_OutlineWidth)) return null;
                var points = text.font.faceInfo.pointSize;
                var width = points > 0
                    ? material.GetFloat(ShaderUtilities.ID_OutlineWidth)
                        * material.GetFloat(ShaderUtilities.ID_GradientScale) * size / points * scale
                        * (material.HasProperty(ShaderUtilities.ID_ScaleRatio_A) ? material.GetFloat(ShaderUtilities.ID_ScaleRatio_A) : 1f)
                    : 0f;
                return width >= 1f ? material.GetColor(ShaderUtilities.ID_OutlineColor) : (Color?)null;
            }
            foreach (var shadow in graphic.GetComponents<Shadow>())
                if (shadow is Outline outline && outline.enabled
                    && Mathf.Min(Mathf.Abs(outline.effectDistance.x), Mathf.Abs(outline.effectDistance.y)) * scale >= 1f)
                    return outline.effectColor;
            return null;
        }
    }
}
