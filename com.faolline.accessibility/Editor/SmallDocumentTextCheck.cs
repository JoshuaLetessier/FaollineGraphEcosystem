using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Texts of interface documents that are smaller on screen than the recommended minimum.</summary>
    public sealed class SmallDocumentTextCheck : IAccessibilityCheck
    {

        private struct Found
        {
            public float Pixels, FontSize;
            public bool Shrinks;
            public string Created;
        }

        public string Title => Tr.T("Interface texts too small (undeclared texts made by code, play-time styles and world texts are not measured)");
        public string Guideline => Tr.T("Xbox Accessibility Guideline 101 (minimum text size)");
        public string Hinders => Tr.T("players with low vision");

        public void Run(AuditContext context, List<AuditFinding> findings)
        {
            var screen = context.Record.Screen;
            var dpi = context.Record.MobileDpi;
            var minimum = AuditScreens.Minimum(screen, dpi);
            var creators = Auditor.Found<ITextCreator>().ToList();
            var smallest = new Dictionary<(string path, string place), Found>();

            DocumentTexts.Visit(context, creators, screen == AuditScreen.Mobile ? dpi : 0f, text =>
            {
                var (size, shrinks) = SmallestSize(text.Element);
                var pixels = size * BodyRatio(text.Element) * text.Scale;
                if (pixels >= minimum - 0.5f) return;
                var key = (text.Path, text.Place);
                if (!smallest.TryGetValue(key, out var known) || pixels < known.Pixels)
                    smallest[key] = new Found { Pixels = pixels, FontSize = size, Shrinks = shrinks, Created = text.Made };
            });

            // A greyed choice the size of the others is the same defect, not a second one.
            foreach (var twin in smallest.Where(p => p.Value.Created == "disabled choice").ToList())
            {
                var place = twin.Key.place.Substring(0, twin.Key.place.Length - "disabled choice".Length) + "choice";
                if (smallest.TryGetValue((twin.Key.path, place), out var choice) && choice.Pixels <= twin.Value.Pixels + 0.5f)
                    smallest.Remove(twin.Key);
            }

            foreach (var pair in smallest)
            {
                var found = pair.Value;
                var wanted = found.Pixels > 0f
                    ? Mathf.CeilToInt(found.FontSize * minimum / found.Pixels)
                    : Mathf.CeilToInt(minimum);
                var height = Mathf.RoundToInt(found.Pixels);
                var least = Mathf.RoundToInt(minimum);
                findings.Add(new AuditFinding(pair.Key.path,
                    new Phrase(
                        Tr.P("The text '{0}' is {1} px high, under the {2} px minimum.", pair.Key.place, height, least).English,
                        Tr.F("The text '{0}' is {1} px high, under the {2} px minimum.", Shown(pair.Key.place, found.Created), height, least)),
                    found.Shrinks
                        ? Tr.F("Raise the smallest size it can shrink to (-unity-text-auto-size) to {0} or more.", wanted)
                        : Tr.F("Raise its font size to {0} or more.", wanted), pair.Key.place));
            }
        }

        // The ready-made views' texts have no name of their own: theirs is translated, the saved place is not.
        internal static string Shown(string place, string created)
        {
            var translated = created == "caption" ? Tr.T("caption")
                : created == "choice" ? Tr.T("choice")
                : created == "history entry" ? Tr.T("history entry")
                : created == "disabled choice" ? Tr.T("disabled choice")
                : null;
            return translated == null ? place : place.Substring(0, place.Length - created.Length) + translated;
        }

        // The font size; for a text that shrinks to fit, the smallest one it may take, whatever its font size.
        internal static (float size, bool shrinks) SmallestSize(TextElement element)
        {
            var auto = TextAutoSizeReader.Of(element);
            return auto.mode == TextAutoSizeMode.BestFit
                ? (auto.minSize.value, true)
                : (element.resolvedStyle.fontSize, false);
        }

        // How much of the font size the body height (descender to ascender) takes.
        internal static float BodyRatio(TextElement element)
        {
            var definition = element.resolvedStyle.unityFontDefinition;
            var asset = definition.fontAsset;
            if (asset != null && asset.faceInfo.pointSize > 0) return Ratio(asset.faceInfo);
            var font = definition.font != null ? definition.font : element.resolvedStyle.unityFont;
            return font != null ? BodyRatio(font) : 1f;
        }

        internal static float BodyRatio(Font font)
        {
            if (FontEngine.LoadFontFace(font, 100) != FontEngineError.Success) return 1f;
            var face = FontEngine.GetFaceInfo();
            return face.pointSize > 0 ? Ratio(face) : 1f;
        }

        private static float Ratio(FaceInfo face) => (face.ascentLine - face.descentLine) / face.pointSize * face.scale;
    }
}
