using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Faolline.GraphLogging;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Opt-in map from a concrete <see cref="BaseGraph"/> type to the editor that edits it. Populated by each
    /// downstream lib's editor (via an <c>[InitializeOnLoadMethod]</c>) so GraphCore keeps ZERO knowledge of any
    /// specific lib — the same pattern as <c>NodeTypeColorRegistry</c>.
    /// <para>
    /// The preferred registration is a <b>panel</b> (<see cref="RegisterPanel"/>): every graph type with a panel
    /// opens in the single <see cref="GraphEditorWindow"/> (one tab per graph). <see cref="Register"/> (an
    /// opener action, e.g. a standalone window) remains for editors that are not panels.
    /// </para>
    /// </summary>
    public static class GraphEditorWindowRegistry
    {
        private static readonly Dictionary<Type, Action<BaseGraph>> Openers = new Dictionary<Type, Action<BaseGraph>>();
        private static readonly Dictionary<Type, Func<GraphEditorPanel>> Panels = new Dictionary<Type, Func<GraphEditorPanel>>();

        /// <summary>
        /// Registers the panel that edits graphs of <paramref name="graphType"/> (and of its subtypes without their
        /// own panel) inside the unified <see cref="GraphEditorWindow"/>. The last registration for a type wins.
        /// Null args are ignored with a <c>[GraphCore]</c> warning.
        /// </summary>
        public static void RegisterPanel(Type graphType, Func<GraphEditorPanel> factory)
        {
            if (graphType == null || factory == null)
            {
                Logging.Warning("GraphCore", "[GraphCore] GraphEditorWindowRegistry.RegisterPanel: null graphType/factory ignored.");
                return;
            }
            Panels[graphType] = factory;
        }

        /// <summary>Removes the panel registered for exactly <paramref name="graphType"/> (no-op if none).</summary>
        public static void UnregisterPanel(Type graphType)
        {
            if (graphType != null) Panels.Remove(graphType);
        }

        /// <summary>True if a panel is registered for <paramref name="graphType"/> or one of its base graph types.</summary>
        public static bool HasPanel(Type graphType) => FindPanelFactory(graphType) != null;

        /// <summary>Creates a fresh panel for <paramref name="graphType"/> (or its nearest registered base type).</summary>
        public static bool TryCreatePanel(Type graphType, out GraphEditorPanel panel)
        {
            var factory = FindPanelFactory(graphType);
            panel = factory?.Invoke();
            return panel != null;
        }

        /// <summary>The graph types that have a registered panel (what the unified window can open).</summary>
        public static IReadOnlyCollection<Type> PanelGraphTypes => Panels.Keys;

        private static Func<GraphEditorPanel> FindPanelFactory(Type graphType)
        {
            for (var t = graphType; t != null && typeof(BaseGraph).IsAssignableFrom(t); t = t.BaseType)
                if (Panels.TryGetValue(t, out var factory)) return factory;
            return null;
        }

        /// <summary>Registers the action that opens a graph of <paramref name="graphType"/> in its window. The
        /// last registration for a type wins. Null args are ignored with a <c>[GraphCore]</c> warning.</summary>
        public static void Register(Type graphType, Action<BaseGraph> opener)
        {
            if (graphType == null || opener == null)
            {
                Logging.Warning("GraphCore", "[GraphCore] GraphEditorWindowRegistry.Register: null graphType/opener ignored.");
                return;
            }
            Openers[graphType] = opener;
        }

        /// <summary>Removes the opener registered for exactly <paramref name="graphType"/> (no-op if none).</summary>
        public static void Unregister(Type graphType)
        {
            if (graphType != null) Openers.Remove(graphType);
        }

        /// <summary>Finds an opener registered for <paramref name="graphType"/> or any of its base graph types.</summary>
        public static bool TryGetOpener(Type graphType, out Action<BaseGraph> opener)
        {
            opener = null;
            for (var t = graphType; t != null && typeof(BaseGraph).IsAssignableFrom(t); t = t.BaseType)
                if (Openers.TryGetValue(t, out opener)) return true;
            return false;
        }

        /// <summary>
        /// Opens <paramref name="graph"/>: in the unified <see cref="GraphEditorWindow"/> when a panel is registered
        /// for its type, else through its registered opener. Falls back to selecting/pinging the asset (with a
        /// <c>[GraphCore]</c> diagnostic) when the graph is null or nothing is registered. Never throws.
        /// </summary>
        public static void Open(BaseGraph graph)
        {
            if (graph != null && HasPanel(graph.GetType()))
            {
                GraphEditorWindow.Open(graph);
                return;
            }

            if (graph != null && TryGetOpener(graph.GetType(), out var opener))
            {
                opener(graph);
                return;
            }

            if (graph != null)
            {
                Selection.activeObject = graph;
                EditorGUIUtility.PingObject(graph);
                Logging.Warning("GraphCore", $"[GraphCore] No editor registered for graph type '{graph.GetType().Name}'; " +
                                "selected the asset instead. Register one via GraphEditorWindowRegistry.Register.");
            }
            else
            {
                Logging.Warning("GraphCore", "[GraphCore] GraphEditorWindowRegistry.Open: target graph is null (nothing to open).");
            }
        }

        /// <summary>
        /// Test hook — clears the opener registrations (not the panels: clearing those would leave the unified
        /// window unable to open any lib's graph until the next domain reload). Prefer <see cref="Unregister"/> /
        /// <see cref="UnregisterPanel"/> for the types a test registered.
        /// </summary>
        public static void Clear() => Openers.Clear();
    }
}
