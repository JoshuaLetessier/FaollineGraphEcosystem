using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// The texts of the interface documents as play would show them: those written, and those components create.
    /// Styles are only resolved on a panel, so each document is rebuilt on a hidden one, then thrown away.
    /// </summary>
    internal static class DocumentTexts
    {
        private const float Width = 1920f;
        private const float Height = 1080f;
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>Tells <paramref name="visit"/> each text, while its panel still exists.</summary>
        public static void Visit(AuditContext context, List<ITextCreator> creators, float dpi, Action<DocumentText> visit)
        {
            // Prefab instances included: a scene may give them other panel settings.
            foreach (var (path, root) in context.Hierarchies)
            foreach (var document in root.GetComponentsInChildren<UIDocument>(true))
            {
                var panel = PanelOf(document);
                if (panel == null || panel.renderMode == PanelRenderMode.WorldSpace) continue;
                Rebuild(context, path, document, panel, creators, ScaleOf(panel, dpi), visit);
            }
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

        private static void Rebuild(AuditContext context, string path, UIDocument document, PanelSettings panel,
            List<ITextCreator> creators, float scale, Action<DocumentText> visit)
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

                var owners = new List<Component>();
                var created = new List<(TextElement element, string path, string place)>();
                var objectPlace = AuditContext.PlaceOf(document.transform);
                // A view may sit on another object than the document it fills.
                foreach (var (from, other) in context.Hierarchies)
                foreach (var component in other.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (from != path || component == null) continue;
                    owners.Add(component);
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

                void Tell(TextElement element, string at, string place, string made) => visit(new DocumentText
                {
                    Element = element, Root = root, Document = document, Owners = owners,
                    Path = at, Place = place, Made = made,
                    Scale = Mathf.Abs(element.worldTransform.lossyScale.y) * scale
                });
                foreach (var element in written)
                {
                    if (string.IsNullOrEmpty(element.text) && InterfaceDocumentCheck.IsControlPart(element)) continue;
                    Tell(element, AssetDatabase.GetAssetPath(tree), InterfaceDocumentCheck.ElementPlace(element, own), null);
                }
                foreach (var (element, at, place) in created) Tell(element, at, place, element.name);
            }
            finally
            {
                Object.DestroyImmediate(holder);
                Object.DestroyImmediate(copy);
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
