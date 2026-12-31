using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Texts on a canvas that are smaller on screen than the recommended minimum.</summary>
    public sealed class SmallCanvasTextCheck : IAccessibilityCheck
    {
        private const float Width = 1920f;
        private const float Height = 1080f;

        public string Title => Tr.T("Canvas texts too small (code and world texts are not measured)");
        public string Guideline => Tr.T("Xbox Accessibility Guideline 101 (minimum text size)");
        public string Hinders => Tr.T("players with low vision");

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            var screen = context.Record.Screen;
            var dpi = context.Record.MobileDpi;
            var minimum = AuditScreens.Minimum(screen, dpi);
            // A monitor's DPI is unknown: the one a canvas assumes when it cannot read it.
            var smallest = new Dictionary<(string path, string place), (float pixels, float fontSize)>();

            // Prefab instances included: the canvas that scales them is often the scene's.
            foreach (var (path, root) in context.Hierarchies)
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
            {
                if (!(graphic is TextMeshProUGUI) && !(graphic is Text)) continue;
                var (size, ratio) = SizeOf(graphic);

                var canvas = graphic.GetComponentsInParent<Canvas>(true).LastOrDefault();
                if (canvas == null || canvas.renderMode == RenderMode.WorldSpace) continue;

                var pixels = size * ratio * PixelsPerUnit(graphic, canvas, screen == AuditScreen.Mobile ? dpi : 0f);
                if (pixels >= minimum - 0.5f) continue;

                var key = (path, place: AuditContext.PlaceOf(graphic.transform));
                if (PrefabUtility.IsPartOfPrefabInstance(graphic))
                {
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(graphic);
                    if (source != null) key = (AssetDatabase.GetAssetPath(source), AuditContext.PlaceOf(source.transform));
                }
                if (!smallest.TryGetValue(key, out var known) || pixels < known.pixels) smallest[key] = (pixels, size);
            }

            foreach (var pair in smallest)
            {
                var (pixels, size) = pair.Value;
                var wanted = pixels > 0f ? Mathf.CeilToInt(size * minimum / pixels) : Mathf.CeilToInt(minimum);
                findings.Add(new AuditFinding(pair.Key.path,
                    Tr.P("The text '{0}' is {1} px high, under the {2} px minimum.", pair.Key.place,
                        Mathf.RoundToInt(pixels), Mathf.RoundToInt(minimum)),
                    Tr.F("Raise its font size to {0} or more.", wanted), pair.Key.place));
            }
        }

        // The font size, the smallest one for a text that sizes itself, and how much of it the body height takes.
        internal static (float size, float ratio) SizeOf(Graphic graphic)
        {
            if (graphic is TMP_Text tmp)
            {
                var size = tmp.enableAutoSizing ? tmp.fontSizeMin : tmp.fontSize;
                if (tmp.font == null || tmp.font.faceInfo.pointSize <= 0) return (size, 1f);
                var face = tmp.font.faceInfo;
                return (size, (face.ascentLine - face.descentLine) / face.pointSize * face.scale);
            }
            var legacy = (Text)graphic;
            return (legacy.resizeTextForBestFit ? legacy.resizeTextMinSize : legacy.fontSize, 1f);
        }

        internal static float PixelsPerUnit(Graphic graphic, Canvas canvas, float dpi)
        {
            var pixels = ScaleOf(canvas, dpi);
            for (var t = graphic.transform; t != canvas.transform; t = t.parent) pixels *= Mathf.Abs(t.localScale.y);
            return pixels;
        }

        // What the canvas scaler will do on a 1080p screen. A DPI of 0: unknown.
        internal static float ScaleOf(Canvas canvas, float dpi)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return 1f;
            switch (scaler.uiScaleMode)
            {
                case CanvasScaler.ScaleMode.ConstantPixelSize:
                    return scaler.scaleFactor;
                case CanvasScaler.ScaleMode.ConstantPhysicalSize:
                    var perInch = scaler.physicalUnit == CanvasScaler.Unit.Centimeters ? 2.54f
                        : scaler.physicalUnit == CanvasScaler.Unit.Millimeters ? 25.4f
                        : scaler.physicalUnit == CanvasScaler.Unit.Inches ? 1f
                        : scaler.physicalUnit == CanvasScaler.Unit.Points ? 72f : 6f;
                    return (dpi > 0f ? dpi : scaler.fallbackScreenDPI) / perInch;
                default:
                    var width = Width / Mathf.Max(1f, scaler.referenceResolution.x);
                    var height = Height / Mathf.Max(1f, scaler.referenceResolution.y);
                    if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand) return Mathf.Min(width, height);
                    if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Shrink) return Mathf.Max(width, height);
                    return Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(width, 2f), Mathf.Log(height, 2f), scaler.matchWidthOrHeight));
            }
        }
    }
}
