using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// A standalone EditorWindow around one graph — kept for editors that want their own window (e.g. a fork of the
    /// starterGraph template made before the unified editor). The ecosystem's own graph types open in the single
    /// <see cref="GraphEditorWindow"/> instead: for a new graph type, derive from <see cref="GraphEditorPanel"/> and
    /// register it with <see cref="GraphEditorWindowRegistry.RegisterPanel"/>.
    /// <para>
    /// Same extension points as the panel (it hosts one): <see cref="CreateGraphView"/> (required),
    /// <see cref="CreateNodeInspectorView"/>, <see cref="OnGraphLoaded"/>, <see cref="PopulateToolbar"/>,
    /// <see cref="PopulateToolbarRight"/>, <see cref="OnRefresh"/>.
    /// </para>
    /// </summary>
    public abstract class BaseGraphEditorWindow : EditorWindow
    {
        // Forwards the panel's extension points to this window's virtuals (a nested type may call them).
        private sealed class HostedPanel : GraphEditorPanel
        {
            private readonly BaseGraphEditorWindow _window;
            public HostedPanel(BaseGraphEditorWindow window) => _window = window;
            protected override BaseGraphView CreateGraphView() => _window.CreateGraphView();
            protected override BaseNodeInspectorView CreateNodeInspectorView() => _window.CreateNodeInspectorView();
            protected override void OnGraphLoaded(BaseGraph graph) => _window.OnGraphLoaded(graph);
            protected override void PopulateToolbar(UnityEditor.UIElements.Toolbar toolbar) => _window.PopulateToolbar(toolbar);
            protected override void PopulateToolbarRight(UnityEditor.UIElements.Toolbar toolbar) => _window.PopulateToolbarRight(toolbar);
            protected override void OnRefresh() => _window.OnRefresh();
            public static VisualElement Separator() => ToolbarSeparator();
        }

        private HostedPanel _panel;

        // Serialized so the open graph survives a domain reload (entering Play, a script recompile, or reopening
        // Unity with the window docked): Unity tears the window down (OnDisable) and rebuilds it (OnEnable) with
        // the plain fields reset, so OnEnable reloads this graph into the freshly built panel.
        [SerializeField] private BaseGraph _persistedGraph;
        private BaseGraph _pendingGraph;

        /// <summary>The canvas hosted in this window. Available after OnEnable.</summary>
        protected BaseGraphView GraphView => _panel?.GraphView;

        /// <summary>The embedded inspector; non-null only when <see cref="CreateNodeInspectorView"/> returns one.</summary>
        protected BaseNodeInspectorView Inspector => _panel?.Inspector;

        /// <summary>The graph currently loaded into the canvas. Null when no graph is open.</summary>
        protected BaseGraph LoadedGraph => _panel != null ? _panel.LoadedGraph : _pendingGraph;

        /// <summary>Called once in OnEnable. Return the concrete BaseGraphView subclass for this window.</summary>
        protected abstract BaseGraphView CreateGraphView();

        /// <summary>
        /// Override to embed a <see cref="BaseNodeInspectorView"/> beside the canvas (wired to the canvas selection
        /// automatically). The default returns null: the canvas alone.
        /// </summary>
        protected virtual BaseNodeInspectorView CreateNodeInspectorView() => null;

        /// <summary>Loads <paramref name="graph"/> into the canvas (deferred until OnEnable if needed).</summary>
        protected void LoadGraph(BaseGraph graph)
        {
            _persistedGraph = graph;   // remember it across domain reloads (see field doc)
            if (_panel != null) _panel.LoadGraph(graph);
            else _pendingGraph = graph;
        }

        /// <summary>Called after a graph is loaded into the canvas. No-op by default.</summary>
        protected virtual void OnGraphLoaded(BaseGraph graph) { }

        /// <summary>Add a lib's action buttons (after Save / Arrange / ↻ Refresh and a divider). No-op by default.</summary>
        protected virtual void PopulateToolbar(UnityEditor.UIElements.Toolbar toolbar) { }

        /// <summary>Add right-aligned controls (settings rather than actions). No-op by default.</summary>
        protected virtual void PopulateToolbarRight(UnityEditor.UIElements.Toolbar toolbar) { }

        /// <summary>A thin vertical divider for grouping toolbar items by usage.</summary>
        protected static VisualElement ToolbarSeparator() => HostedPanel.Separator();

        /// <summary>
        /// Rebuilds the canvas from the graph data (layout + viewport preserved) and reloads the window's dynamic
        /// data (<see cref="OnRefresh"/>). Runs on every Save and from the ↻ Refresh button.
        /// </summary>
        public void Refresh()
        {
            if (_panel != null) _panel.Refresh();
            else OnRefresh();
        }

        /// <summary>Reload a window's dynamic data on top of the canvas rebuild. No-op by default.</summary>
        protected virtual void OnRefresh() { }

        private void OnEnable()
        {
            _panel = new HostedPanel(this);
            rootVisualElement.Add(_panel.Build());

            var graph = _pendingGraph != null ? _pendingGraph : _persistedGraph;
            _pendingGraph = null;
            if (graph != null) _panel.LoadGraph(graph);

            EditorApplication.quitting += OnEditorQuitting;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.quitting -= OnEditorQuitting;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            // Persist before teardown so a domain reload or a close never drops the canvas layout (positions are
            // only synced into the data on save). The disk flush happens on the genuine close paths.
            _panel?.Teardown();
            _panel = null;
        }

        private void OnDestroy()
        {
            if (_persistedGraph != null) AssetDatabase.SaveAssets();
        }

        private void OnEditorQuitting() => _panel?.SaveToDisk();

        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            // Safety net for "Enter Play Mode Options" without a domain reload (no OnDisable fires).
            if (change == PlayModeStateChange.ExitingEditMode) _panel?.PersistToData();
        }
    }
}
