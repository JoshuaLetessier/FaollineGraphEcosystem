using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// The editing surface for one graph — toolbar (Save / Arrange / ↻ Refresh + a lib's own buttons), the
    /// <see cref="BaseGraphView"/> canvas and an optional node inspector — as a plain <see cref="VisualElement"/>
    /// container, not a window. The unified <see cref="GraphEditorWindow"/> hosts one per open graph (one per tab
    /// and per breadcrumb level); a lib registers its subclass with
    /// <see cref="GraphEditorWindowRegistry.RegisterPanel"/>. <see cref="BaseGraphEditorWindow"/> hosts one too, so a
    /// standalone window keeps working.
    /// <para>
    /// Override <see cref="CreateGraphView"/> (required), <see cref="CreateNodeInspectorView"/> to add the
    /// inspector pane, <see cref="PopulateToolbar"/>/<see cref="PopulateToolbarRight"/> for buttons/settings,
    /// <see cref="OnGraphLoaded"/> and <see cref="OnRefresh"/>.
    /// </para>
    /// </summary>
    public abstract class GraphEditorPanel
    {
        private BaseGraphView _graphView;
        private BaseNodeInspectorView _inspector;
        private BaseGraph _loadedGraph;
        private BaseGraph _pendingGraph;
        private VisualElement _root;

        /// <summary>The panel's root element (toolbar + canvas [+ inspector]). Built by <see cref="Build"/>.</summary>
        public VisualElement Root => _root;

        /// <summary>The canvas. Available after <see cref="Build"/>.</summary>
        public BaseGraphView GraphView => _graphView;

        /// <summary>The inspector pane; non-null only when <see cref="CreateNodeInspectorView"/> returns one.</summary>
        public BaseNodeInspectorView Inspector => _inspector;

        /// <summary>The graph loaded into the canvas, or null.</summary>
        public BaseGraph LoadedGraph => _loadedGraph;

        /// <summary>True once <see cref="Build"/> ran (and until <see cref="Teardown"/>).</summary>
        public bool IsBuilt => _root != null;

        /// <summary>
        /// Called when a node of this graph asks to open another graph (a SubGraph or GraphLink double-click). The
        /// host sets it to navigate (the unified window descends in the same tab); null falls back to
        /// <see cref="GraphEditorWindowRegistry.Open"/>.
        /// </summary>
        public Action<BaseGraph> LinkedGraphRequested { get; set; }

        /// <summary>Return the concrete canvas for this graph type. Called once by <see cref="Build"/>.</summary>
        protected abstract BaseGraphView CreateGraphView();

        /// <summary>
        /// Return a <see cref="BaseNodeInspectorView"/> to show beside the canvas (wired to the canvas selection
        /// automatically), or null (the default) for the canvas alone.
        /// </summary>
        protected virtual BaseNodeInspectorView CreateNodeInspectorView() => null;

        /// <summary>Called after a graph is loaded into the canvas (e.g. hand it to the inspector). No-op by default.</summary>
        protected virtual void OnGraphLoaded(BaseGraph graph) { }

        /// <summary>
        /// Add a lib's action buttons. Called after the shared document tools (Save / Arrange / ↻ Refresh) and the
        /// divider that follows them. Use <see cref="ToolbarSeparator"/> to group by usage. No-op by default.
        /// </summary>
        protected virtual void PopulateToolbar(UnityEditor.UIElements.Toolbar toolbar) { }

        /// <summary>Add right-aligned controls (settings rather than actions, e.g. a language picker). No-op by default.</summary>
        protected virtual void PopulateToolbarRight(UnityEditor.UIElements.Toolbar toolbar) { }

        /// <summary>
        /// Called when the panel is torn down (its tab closed, its window closed), before the UI goes: end a Run session
        /// here (detach its canvas probe). No-op by default.
        /// </summary>
        protected virtual void OnTeardown() { }

        /// <summary>Reload a panel's dynamic data on top of the canvas rebuild (see <see cref="Refresh"/>). No-op by default.</summary>
        protected virtual void OnRefresh() { }

        /// <summary>Builds the panel's UI. Idempotent. A graph loaded before Build is applied now.</summary>
        public VisualElement Build()
        {
            if (_root != null) return _root;

            _root = new VisualElement { name = "graph-editor-panel" };
            _root.style.flexGrow = 1f;
            _root.style.flexDirection = FlexDirection.Column;

            _graphView = CreateGraphView();
            _graphView.LinkedGraphRequested = OnLinkedGraphRequested;
            _inspector = CreateNodeInspectorView();

            _root.Add(BuildToolbar());

            if (_inspector != null)
            {
                var split = new TwoPaneSplitView(1, 300f, TwoPaneSplitViewOrientation.Horizontal);
                split.style.flexGrow = 1f;
                split.Add(_graphView);
                split.Add(_inspector);
                _root.Add(split);

                _graphView.NodeSelected += _inspector.BindNode;
                _graphView.SelectionCleared += _inspector.ClearInspector;
                _inspector.ClearInspector();
            }
            else
            {
                _graphView.style.flexGrow = 1f;
                _root.Add(_graphView);
            }

            _root.Add(_dock);

            _root.RegisterCallback<KeyDownEvent>(OnKeyDown);

            if (_pendingGraph != null)
            {
                var g = _pendingGraph;
                _pendingGraph = null;
                LoadGraph(g);
            }
            return _root;
        }

        /// <summary>Loads <paramref name="graph"/> into the canvas (deferred until <see cref="Build"/> if needed).</summary>
        public void LoadGraph(BaseGraph graph)
        {
            _loadedGraph = graph;
            if (_graphView == null) { _pendingGraph = graph; return; }
            _graphView.LoadGraph(graph);
            OnGraphLoaded(graph);
        }

        /// <summary>
        /// Rebuilds the canvas from the graph data (layout + viewport preserved) and reloads the panel's dynamic
        /// data (<see cref="OnRefresh"/>). Runs on every Save and from the ↻ Refresh button.
        /// </summary>
        public void Refresh()
        {
            _graphView?.ReloadView();
            OnRefresh();
        }

        /// <summary>Syncs the canvas into the graph data and marks it dirty, without writing to disk.</summary>
        public void PersistToData() => _graphView?.AutoSave(writeToDisk: false);

        /// <summary>Syncs the canvas into the graph data and writes it to disk.</summary>
        public void SaveToDisk() => _graphView?.AutoSave(writeToDisk: true);

        /// <summary>Persists the canvas into the data, unwires the canvas/inspector and drops the UI.</summary>
        public void Teardown()
        {
            OnTeardown();   // a Run session ends even when the panel was never shown
            if (_root == null) return;
            PersistToData();
            if (_inspector != null && _graphView != null)
            {
                _graphView.NodeSelected -= _inspector.BindNode;
                _graphView.SelectionCleared -= _inspector.ClearInspector;
            }
            if (_graphView != null) _graphView.LinkedGraphRequested = null;
            _root.UnregisterCallback<KeyDownEvent>(OnKeyDown);
            _root.RemoveFromHierarchy();
            _root = null;
            _graphView = null;
            _inspector = null;
            _pendingGraph = _loadedGraph;   // a later Build reloads the same graph
        }

        // ── Dock (below the canvas) ───────────────────────────────────────────

        private readonly GraphEditorDock _dock = new GraphEditorDock();

        /// <summary>
        /// Shows <paramref name="content"/> in the resizable area below the canvas, in front of what is already there:
        /// with several panels, each has a tab called <paramref name="title"/>.
        /// </summary>
        protected void ShowInDock(VisualElement content, string title) => _dock.Show(content, title);

        /// <summary>Removes <paramref name="content"/> from the area below the canvas, which closes when empty.</summary>
        protected void HideFromDock(VisualElement content) => _dock.Hide(content);

        /// <summary>The panel in front below the canvas, or null when there is none.</summary>
        public VisualElement DockFront => _dock.Front;

        // ── Run panel ─────────────────────────────────────────────────────────

        private RunPanel _runPanel;

        /// <summary>
        /// The Run panel (below the canvas): created on first use, hidden until <see cref="ShowRunPanel"/>. A lib with
        /// a Run session feeds it and handles its events.
        /// </summary>
        public RunPanel RunPanel => _runPanel ??= new RunPanel();

        /// <summary>True while the Run panel is open, even behind another tab (see <see cref="DockFront"/>).</summary>
        public bool IsRunPanelShown => _runPanel != null && _dock.Holds(_runPanel);

        /// <summary>Shows (in front) or hides the Run panel.</summary>
        protected void ShowRunPanel(bool show)
        {
            if (show) ShowInDock(RunPanel, "Run");
            else if (_runPanel != null) HideFromDock(_runPanel);
        }

        // ── Status line and notifications ───────────────────────────────────────

        private Label _statusLabel;
        private string _statusText;
        private bool _statusIsWarning;

        /// <summary>The text of the toolbar's status line (empty when none).</summary>
        public string StatusText => _statusText ?? string.Empty;

        /// <summary>True when the status line shows a problem (amber).</summary>
        public bool StatusIsWarning => _statusIsWarning;

        /// <summary>
        /// Shows <paramref name="text"/> in the toolbar's status line — what a Run session is doing ("▶ Line …",
        /// "⏸ Choice …", "■ Ended"), or why a button did nothing — instead of a console line.
        /// <paramref name="warning"/> draws it amber. Kept until the next call; empty clears it.
        /// </summary>
        protected void SetStatus(string text, bool warning = false)
        {
            _statusText = text ?? string.Empty;
            _statusIsWarning = warning && !string.IsNullOrEmpty(text);
            if (_statusLabel == null) return;
            _statusLabel.text = _statusText;
            _statusLabel.tooltip = _statusText;
            ApplyStatusStyle();
        }

        private void ApplyStatusStyle()
        {
            if (_statusLabel == null) return;
            _statusLabel.style.color = _statusIsWarning ? new Color(1f, 0.75f, 0.3f) : new StyleColor(StyleKeyword.Null);
            _statusLabel.style.opacity = _statusIsWarning ? 1f : 0.8f;
        }

        /// <summary>A short notification over the window hosting this panel (an action refused, a hint).</summary>
        protected void Notify(string message) => EditorFeedback.Notify(_root, message);

        /// <summary>A thin vertical divider for grouping toolbar items by usage.</summary>
        protected static VisualElement ToolbarSeparator()
        {
            var sep = new VisualElement();
            sep.style.width = 1f;
            sep.style.marginLeft = 12f;
            sep.style.marginRight = 12f;
            sep.style.marginTop = 3f;
            sep.style.marginBottom = 3f;
            sep.style.backgroundColor = new Color(1f, 1f, 1f, 0.2f);
            return sep;
        }

        private void OnLinkedGraphRequested(BaseGraph graph)
        {
            if (LinkedGraphRequested != null) LinkedGraphRequested(graph);
            else GraphEditorWindowRegistry.Open(graph);
        }

        private void SaveAndRefresh()
        {
            SaveToDisk();
            Refresh();
        }

        // EditorPrefs key for the opt-in "colour edges by endpoints" toggle (shared across all graph editors).
        private const string ColorEdgesPrefKey = "Faolline.GraphCore.Editor.ColorEdgesByEndpoints";

        private UnityEditor.UIElements.Toolbar BuildToolbar()
        {
            var toolbar = new UnityEditor.UIElements.Toolbar();

            toolbar.Add(new UnityEditor.UIElements.ToolbarButton(SaveAndRefresh) { text = "Save" });
            toolbar.Add(new UnityEditor.UIElements.ToolbarButton(() => _graphView?.ArrangeGraph())
            {
                text = "Arrange",
                tooltip = "Auto-arrange the graph into a tidy left-to-right layered layout (clears manual edge bends)."
            });
            toolbar.Add(new UnityEditor.UIElements.ToolbarButton(Refresh)
            {
                text = "↻ Refresh",
                tooltip = "Rebuild the canvas (re-render nodes + re-route edges) and reload window data that is "
                        + "read once when the window opens (e.g. the language list from your localization "
                        + "settings), without closing the window. Also runs on Save."
            });

            // Divider: the shared document tools (above) form their own group; a lib's buttons follow as the next.
            toolbar.Add(ToolbarSeparator());
            PopulateToolbar(toolbar);

            // Status line (SetStatus): where a lib shows what its Run session is doing, instead of the console.
            _statusLabel = new Label(_statusText ?? string.Empty) { name = "graph-editor-status" };
            _statusLabel.style.flexShrink = 1f;
            _statusLabel.style.marginLeft = 10f;
            _statusLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            _statusLabel.style.overflow = Overflow.Hidden;
            _statusLabel.style.textOverflow = TextOverflow.Ellipsis;
            _statusLabel.style.whiteSpace = WhiteSpace.NoWrap;
            ApplyStatusStyle();
            toolbar.Add(_statusLabel);

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1f;
            toolbar.Add(spacer);

            PopulateToolbarRight(toolbar);

            // Opt-in, persisted: colour each edge as a source→target gradient so dense graphs stay readable.
            BaseEdgeView.ColorByEndpoints = EditorPrefs.GetBool(ColorEdgesPrefKey, false);
            var colorEdgesToggle = new UnityEditor.UIElements.ToolbarToggle
            {
                text = "🎨 edge colors",
                value = BaseEdgeView.ColorByEndpoints,
                tooltip = "Colour each edge from its source node's colour to its target node's colour, so you can "
                        + "tell at a glance which nodes an edge links in a dense graph. Off by default."
            };
            colorEdgesToggle.RegisterValueChangedCallback(evt =>
            {
                BaseEdgeView.ColorByEndpoints = evt.newValue;
                EditorPrefs.SetBool(ColorEdgesPrefKey, evt.newValue);
                _graphView?.RefreshAllEdgeColors();
            });
            toolbar.Add(colorEdgesToggle);

            // Node header look, shared by every graph editor: a coloured band (default) or a grey header with a
            // coloured top line. Open canvases repaint through GraphEditorPrefs.NodeHeaderStyleChanged.
            var bandHeadersToggle = new UnityEditor.UIElements.ToolbarToggle
            {
                text = "▀ band headers",
                value = GraphEditorPrefs.NodeHeaderStyle == NodeHeaderStyle.Band,
                tooltip = "Node headers filled with their type's colour. Off: grey headers with a coloured top line."
            };
            bandHeadersToggle.RegisterValueChangedCallback(evt =>
                GraphEditorPrefs.NodeHeaderStyle = evt.newValue ? NodeHeaderStyle.Band : NodeHeaderStyle.Line);
            toolbar.Add(bandHeadersToggle);

            var miniMapToggle = new UnityEditor.UIElements.ToolbarToggle
            {
                text = "▣ minimap",
                value = GraphEditorPrefs.ShowMiniMap,
                tooltip = "Overview of the whole graph in the canvas corner. Space or Ctrl+F: find a node."
            };
            miniMapToggle.RegisterValueChangedCallback(evt => GraphEditorPrefs.ShowMiniMap = evt.newValue);
            toolbar.Add(miniMapToggle);

            var edgeHint = new Label("ⓘ edges")
            {
                tooltip = "Malleable edges — double-click an edge to add a bend point, drag the dots to shape it, "
                        + "right-click a dot to remove it. Live preview can lag; the routing fully refreshes on "
                        + "Save (Ctrl+S) or ↻ Refresh."
            };
            edgeHint.style.unityTextAlign = TextAnchor.MiddleRight;
            edgeHint.style.opacity = 0.6f;
            edgeHint.style.marginRight = 6f;
            toolbar.Add(edgeHint);

            // In a narrow window the status line gives way, then the display settings at the right end are cut off:
            // shrinking every item made the buttons overlap.
            toolbar.style.overflow = Overflow.Hidden;
            foreach (var item in toolbar.Children())
                if (item != _statusLabel) item.style.flexShrink = 0f;

            return toolbar;
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.S && evt.ctrlKey)
            {
                SaveAndRefresh();
                evt.StopPropagation();
            }
        }
    }
}
