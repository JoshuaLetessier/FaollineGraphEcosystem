using Faolline.GraphLogging.Editor;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.GraphLogging;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>
    /// Injects localization UI (per-node asset flags + graph-level defaults) into the graph
    /// inspector via <see cref="InspectorExtensionRegistry"/>. Auto-registered at editor load.
    /// </summary>
    [InitializeOnLoad]
    public static class LocalizationInspectorExtension
    {
        private static readonly (string label, int value)[] FlagDefs = new[]
        {
            (Tr.T("Text"),    (int)LocalizedAssetFlags.Text),
            (Tr.T("Audio"),   (int)LocalizedAssetFlags.Audio),
            (Tr.T("Sprite"),  (int)LocalizedAssetFlags.Sprite),
            (Tr.T("Texture"), (int)LocalizedAssetFlags.Texture),
            (Tr.T("Video"),   (int)LocalizedAssetFlags.Video),
            (Tr.T("Font"),    (int)LocalizedAssetFlags.Font),
        };

        private static readonly List<Func<BaseGraph, BaseNodeData, LocalizedAssetFlags>> s_shownElsewhere =
            new List<Func<BaseGraph, BaseNodeData, LocalizedAssetFlags>>();

        /// <summary>
        /// Declares the flags a graph lib's own inspector already edits for a node: "Localized Assets" leaves them out.
        /// </summary>
        public static void HideFlags(Func<BaseGraph, BaseNodeData, LocalizedAssetFlags> flagsOf)
        {
            if (flagsOf != null) s_shownElsewhere.Add(flagsOf);
        }

        static LocalizationInspectorExtension()
        {
            InspectorExtensionRegistry.RegisterNodeSection(BuildNodeSection);
            InspectorExtensionRegistry.RegisterGraphSection(BuildGraphSection);
        }

        private static void BuildNodeSection(BaseNodeData node, VisualElement parent,
            BaseGraph graph, Action markDirty)
        {
            if (node == null) return;
            if (!(graph is ILocalizedGraph localized)) return;   // only graphs that opt in carry localization flags
            var locData = localized.LocalizationFlags;

            var container = new Foldout { text = Tr.T("Localized Assets"), value = false };
            container.style.marginTop = 4;

            var currentFlags = (int)locData.GetFlags(node.Id);

            int hidden = 0;
            foreach (var flagsOf in s_shownElsewhere) hidden |= (int)flagsOf(graph, node);

            foreach (var (label, value) in FlagDefs)
            {
                if ((hidden & value) != 0) continue;
                var toggle = new Toggle(label) { value = (currentFlags & value) != 0 };
                int flagValue = value;
                toggle.RegisterValueChangedCallback(e =>
                {
                    var flags = (int)locData.GetFlags(node.Id);
                    flags = e.newValue ? flags | flagValue : flags & ~flagValue;
                    locData.SetFlags(node.Id, (LocalizedAssetFlags)flags);
                    EditorUtility.SetDirty(graph);   // flags are embedded on the graph asset now
                });
                container.Add(toggle);
            }

            parent.Add(container);
        }

        private static void BuildGraphSection(BaseGraph graph, VisualElement parent, Action markDirty)
        {
            if (!(graph is ILocalizedGraph localized)) return;
            var locData = localized.LocalizationFlags;

            var foldout = new Foldout { text = Tr.T("Localization (Graph)"), value = true };
            foldout.style.marginTop = 4;

            var currentDefault = (int)locData.DefaultFlags;

            foreach (var (label, value) in FlagDefs)
            {
                var toggle = new Toggle(label) { value = (currentDefault & value) != 0 };
                int flagValue = value;
                toggle.RegisterValueChangedCallback(e =>
                {
                    var flags = (int)locData.DefaultFlags;
                    locData.DefaultFlags = (LocalizedAssetFlags)(e.newValue ? flags | flagValue : flags & ~flagValue);
                    EditorUtility.SetDirty(graph);
                });
                foldout.Add(toggle);
            }

            var applyBtn = new Button(() =>
            {
                var nodeIds = new List<string>();
                foreach (var n in graph.Nodes)
                    if (n != null && !string.IsNullOrEmpty(n.Id)) nodeIds.Add(n.Id);
                locData.ApplyDefaultToAll(nodeIds);
                EditorUtility.SetDirty(graph);
                Logging.Report("GraphLocalization.Editor", $"Applied {locData.DefaultFlags} to {nodeIds.Count} nodes.");
            })
            { text = Tr.T("Apply to all nodes") };
            applyBtn.style.marginTop = 4;
            foldout.Add(applyBtn);

            parent.Add(foldout);
        }
    }
}
