using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
        private const float Width = 1920f;
        private const float Height = 1080f;
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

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

            // Prefab instances included: a scene may give them other panel settings.
            foreach (var (path, root) in context.Hierarchies)
            foreach (var document in root.GetComponentsInChildren<UIDocument>(true))
            {
                var panel = PanelOf(document);
                if (panel == null || panel.renderMode == PanelRenderMode.WorldSpace) continue;
                Measure(context, path, document, panel, creators, ScaleOf(panel, screen == AuditScreen.Mobile ? dpi : 0f), smallest, minimum);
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
        private static string Shown(string place, string created)
        {
            var translated = created == "caption" ? Tr.T("caption")
                : created == "choice" ? Tr.T("choice")
                : created == "history entry" ? Tr.T("history entry")
                : null;
            return translated == null ? place : place.Substring(0, place.Length - created.Length) + translated;
        }

        // The documents around this one, outermost first, then itself: play puts each inside the one before.
        private static List<UIDocument> Chain(UIDocument document)
        {
            var chain = new List<UIDocument>();
            for (var t = document.transform; t != null; t = t.parent)
                if (t.TryGetComponent(out UIDocument known)) chain.Insert(0, known);
            return chain;
        }

        private static PanelSettings PanelOf(UIDocument document)
            => Chain(document).Select(d => d.panelSettings).FirstOrDefault(p => p != null);

        // Styles are only resolved on a panel: the document is rebuilt on a hidden one, then thrown away.
        private static void Measure(AuditContext context, string path, UIDocument document, PanelSettings panel, List<ITextCreator> creators,
            float scale, Dictionary<(string, string), Found> smallest, float minimum)
        {
            var copy = Object.Instantiate(panel);
            copy.hideFlags = HideFlags.HideAndDontSave;
            copy.targetTexture = null;
            var holder = new GameObject("Accessibility audit") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                holder.AddComponent<UIDocument>().panelSettings = copy;
                var root = holder.GetComponent<UIDocument>().rootVisualElement;
                if (root == null) return;
                var tree = document.visualTreeAsset;
                var own = root;
                var chain = Chain(document);
                for (int i = 0; i < chain.Count; i++)
                {
                    if (i > 0)
                    {
                        var inside = new VisualElement();
                        own.Add(inside);
                        own = inside;
                    }
                    if (chain[i].visualTreeAsset != null) chain[i].visualTreeAsset.CloneTree(own);
                }
                var written = own.Query<TextElement>().ToList();

                var created = new List<(TextElement element, string path, string place)>();
                var objectPlace = AuditContext.PlaceOf(document.transform);
                // A view may sit on another object than the document it fills.
                foreach (var (from, other) in context.Hierarchies)
                foreach (var component in other.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (from != path || component == null) continue;
                    foreach (var creator in creators)
                    foreach (var element in creator.Create(component, document, own))
                    {
                        // Reported in the prefab only when the prefab holds what to change.
                        var source = SourceOf(component, document);
                        created.Add(source.HasValue
                            ? (element, source.Value.path, $"{source.Value.place}/{element.name}")
                            : (element, path, $"{objectPlace}/{element.name}"));
                    }
                }

                root.panel.GetType().GetMethod("ValidateLayout", Any, null, Type.EmptyTypes, null)?.Invoke(root.panel, null);

                foreach (var element in written)
                {
                    if (string.IsNullOrEmpty(element.text) && InterfaceDocumentCheck.IsControlPart(element)) continue;
                    Keep(element, (AssetDatabase.GetAssetPath(tree), InterfaceDocumentCheck.ElementPlace(element, own)), null);
                }
                foreach (var (element, at, place) in created) Keep(element, (at, place), element.name);
            }
            finally
            {
                Object.DestroyImmediate(holder);
                Object.DestroyImmediate(copy);
            }

            void Keep(TextElement element, (string, string) key, string made)
            {
                var (size, shrinks) = SmallestSize(element);
                var pixels = size * BodyRatio(element) * Mathf.Abs(element.worldTransform.lossyScale.y) * scale;
                if (pixels >= minimum - 0.5f) return;
                if (!smallest.TryGetValue(key, out var known) || pixels < known.Pixels)
                    smallest[key] = new Found { Pixels = pixels, FontSize = size, Shrinks = shrinks, Created = made };
            }
        }

        private static (string path, string place)? SourceOf(Component component, UIDocument document)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(component)) return null;
            if (PrefabUtility.GetCorrespondingObjectFromSource(component) == null) return null;
            var property = new SerializedObject(component).GetIterator();
            while (property.Next(true))
                if (property.prefabOverride) return null;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(document);
            if (source == null) return null;
            return (AssetDatabase.GetAssetPath(source), AuditContext.PlaceOf(source.transform));
        }

        // The font size; for a text that shrinks to fit, the smallest one it may take, whatever its font size.
        private static (float size, bool shrinks) SmallestSize(TextElement element)
        {
            var auto = TextAutoSizeReader.Of(element);
            return auto.mode == TextAutoSizeMode.BestFit
                ? (auto.minSize.value, true)
                : (element.resolvedStyle.fontSize, false);
        }

        // How much of the font size the body height (descender to ascender) takes.
        private static float BodyRatio(TextElement element)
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

        // What the panel settings will do on a 1080p screen. A DPI of 0: unknown.
        private static float ScaleOf(PanelSettings panel, float dpi)
        {
            var scale = panel.scale > 0f ? panel.scale : 1f;
            switch (panel.scaleMode)
            {
                case PanelScaleMode.ConstantPhysicalSize:
                    var screen = dpi > 0f ? dpi : panel.fallbackDpi;
                    return panel.referenceDpi > 0f && screen > 0f ? screen / panel.referenceDpi * scale : scale;
                case PanelScaleMode.ScaleWithScreenSize:
                    var width = Width / Mathf.Max(1, panel.referenceResolution.x);
                    var height = Height / Mathf.Max(1, panel.referenceResolution.y);
                    // A panel divides the screen by its reference: Expand keeps the smaller factor.
                    if (panel.screenMatchMode == PanelScreenMatchMode.Expand) return Mathf.Min(width, height) * scale;
                    if (panel.screenMatchMode == PanelScreenMatchMode.Shrink) return Mathf.Max(width, height) * scale;
                    return Mathf.Lerp(width, height, Mathf.Clamp01(panel.match)) * scale;
                default:
                    return scale;
            }
        }
    }
}
