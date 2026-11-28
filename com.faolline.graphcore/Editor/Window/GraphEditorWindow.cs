using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphLogging;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// The single graph editor window (<c>Faolline ▸ Graph Editor</c>): every graph type with a registered
    /// <see cref="GraphEditorPanel"/> opens here, one <b>tab</b> per graph, instead of one window per asset.
    /// <list type="bullet">
    /// <item>Double-clicking a graph asset, or <see cref="Open"/>, activates its tab or adds one.</item>
    /// <item>Double-clicking a SubGraph / GraphLink node descends into the target in the same tab; the
    /// <b>breadcrumb</b> above the toolbar walks back up.</item>
    /// <item>With no tab open, the window shows <b>Open graph…</b> (a searchable list of the project's graphs) and
    /// the recently opened graphs.</item>
    /// </list>
    /// Open tabs and their breadcrumbs survive a domain reload (Play, recompile, reopening Unity).
    /// </summary>
    public sealed class GraphEditorWindow : EditorWindow
    {
        [Serializable]
        private sealed class TabState
        {
            public List<BaseGraph> Stack = new List<BaseGraph>();   // [0] = the opened graph, last = shown
        }

        [SerializeField] private List<TabState> _tabs = new List<TabState>();
        [SerializeField] private int _active = -1;

        // Live panels, parallel to _tabs[i].Stack (null = not built yet). Rebuilt lazily after a domain reload.
        private readonly List<List<GraphEditorPanel>> _panels = new List<List<GraphEditorPanel>>();

        private VisualElement _tabBar;
        private VisualElement _breadcrumb;
        private VisualElement _content;
        private VisualElement _emptyState;
        private VisualElement _recentList;
        private bool _uiBuilt;

        // ── Public surface ───────────────────────────────────────────────────

        /// <summary>Number of open tabs.</summary>
        public int TabCount => _tabs.Count;

        /// <summary>Index of the shown tab, or -1 when none is open.</summary>
        public int ActiveTabIndex => _active;

        /// <summary>The graph shown in the active tab (the deepest breadcrumb level), or null.</summary>
        public BaseGraph ActiveGraph => _active >= 0 ? Top(_tabs[_active]) : null;

        /// <summary>The panel editing <see cref="ActiveGraph"/>, or null.</summary>
        public GraphEditorPanel ActivePanel => _active >= 0 ? PanelAt(_active, _tabs[_active].Stack.Count - 1) : null;

        /// <summary>The active tab's breadcrumb, opened graph first. Empty when no tab is open.</summary>
        public IReadOnlyList<BaseGraph> Breadcrumb =>
            _active >= 0 ? _tabs[_active].Stack : (IReadOnlyList<BaseGraph>)Array.Empty<BaseGraph>();

        /// <summary>True while no tab is open and the "Open graph…" screen is shown.</summary>
        public bool IsShowingEmptyState => _tabs.Count == 0;

        /// <summary>The graph shown in tab <paramref name="index"/>.</summary>
        public BaseGraph GraphInTab(int index) => Top(_tabs[index]);

        [MenuItem("Faolline/Graph Editor", priority = 0)]
        public static GraphEditorWindow ShowWindow()
        {
            var window = GetWindow<GraphEditorWindow>();
            window.titleContent = new GUIContent("Graph Editor");
            return window;
        }

        /// <summary>Opens <paramref name="graph"/> in the Graph Editor window: activates its tab, or adds one.</summary>
        public static void Open(BaseGraph graph)
        {
            if (graph == null) return;
            ShowWindow().OpenGraph(graph);
        }

        [OnOpenAsset]
        private static bool OnOpenAsset(EntityId entityId, int line)
        {
            var graph = EditorUtility.EntityIdToObject(entityId) as BaseGraph;
            if (graph == null || !GraphEditorWindowRegistry.HasPanel(graph.GetType())) return false;
            Open(graph);
            return true;
        }

        /// <summary>Activates the tab showing <paramref name="graph"/>, or opens it in a new tab.</summary>
        public void OpenGraph(BaseGraph graph)
        {
            if (graph == null) return;
            if (!GraphEditorWindowRegistry.HasPanel(graph.GetType()))
            {
                Logging.Warning("GraphCore", $"[GraphCore] Graph Editor: no panel registered for '{graph.GetType().Name}'.");
                return;
            }
            EnsureUi();
            GraphBrowser.NoteOpened(graph);

            for (int i = 0; i < _tabs.Count; i++)
                if (Top(_tabs[i]) == graph) { ActivateTab(i); return; }

            var tab = new TabState();
            tab.Stack.Add(graph);
            _tabs.Add(tab);
            _panels.Add(new List<GraphEditorPanel> { null });
            ActivateTab(_tabs.Count - 1);
        }

        /// <summary>Shows tab <paramref name="index"/>.</summary>
        public void ActivateTab(int index)
        {
            if (index < 0 || index >= _tabs.Count) return;
            EnsureUi();
            _active = index;
            ShowActive();
        }

        /// <summary>
        /// Descends into <paramref name="target"/> in the active tab (what a SubGraph / GraphLink double-click
        /// does); the breadcrumb gains a level. Levels below the shown one are dropped first. A graph type with no
        /// panel is handed to <see cref="GraphEditorWindowRegistry.Open"/> instead.
        /// </summary>
        public void NavigateInto(BaseGraph target)
        {
            if (target == null) { Logging.Warning("GraphCore", "[GraphCore] Graph Editor: the linked graph is missing."); return; }
            if (_active < 0) { OpenGraph(target); return; }
            if (!GraphEditorWindowRegistry.HasPanel(target.GetType())) { GraphEditorWindowRegistry.Open(target); return; }
            if (target == ActiveGraph) return;

            var tab = _tabs[_active];
            var panels = _panels[_active];
            // A crumb already in this tab: just walk to it instead of stacking a cycle.
            int existing = tab.Stack.IndexOf(target);
            if (existing >= 0) { NavigateTo(existing); return; }

            tab.Stack.Add(target);
            panels.Add(null);
            ShowActive();
        }

        /// <summary>Walks the active tab's breadcrumb back to <paramref name="level"/> (0 = the opened graph).</summary>
        public void NavigateTo(int level)
        {
            if (_active < 0) return;
            var tab = _tabs[_active];
            var panels = _panels[_active];
            if (level < 0 || level >= tab.Stack.Count - 1) return;
            for (int i = tab.Stack.Count - 1; i > level; i--)
            {
                DisposePanel(panels[i]);
                panels.RemoveAt(i);
                tab.Stack.RemoveAt(i);
            }
            AssetDatabase.SaveAssets();
            ShowActive();
        }

        /// <summary>Closes tab <paramref name="index"/> (its graphs are saved first).</summary>
        public void CloseTab(int index)
        {
            if (index < 0 || index >= _tabs.Count) return;
            foreach (var p in _panels[index]) DisposePanel(p);
            AssetDatabase.SaveAssets();
            _panels.RemoveAt(index);
            _tabs.RemoveAt(index);

            if (_tabs.Count == 0) _active = -1;
            else if (_active >= index) _active = Mathf.Clamp(_active - (_active > index ? 1 : 0), 0, _tabs.Count - 1);
            ShowActive();
        }

        // ── Lifecycle ────────────────────────────────────────────────────────

        private void OnEnable()
        {
            titleContent = new GUIContent("Graph Editor");
            EditorApplication.quitting += OnEditorQuitting;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EnsureUi();
        }

        private void CreateGUI() => EnsureUi();

        private void OnDisable()
        {
            EditorApplication.quitting -= OnEditorQuitting;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            // Domain reload / close: sync every canvas into its data, then drop the live UI (rebuilt in OnEnable).
            foreach (var tabPanels in _panels)
                foreach (var p in tabPanels) DisposePanel(p);
            _panels.Clear();
            _uiBuilt = false;
            rootVisualElement.Clear();
        }

        private void OnDestroy()
        {
            if (_tabs.Count > 0) AssetDatabase.SaveAssets();
        }

        private void OnEditorQuitting()
        {
            foreach (var tabPanels in _panels)
                foreach (var p in tabPanels) p?.SaveToDisk();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            // Safety net for "Enter Play Mode Options" without a domain reload (no OnDisable fires).
            if (change != PlayModeStateChange.ExitingEditMode) return;
            foreach (var tabPanels in _panels)
                foreach (var p in tabPanels) p?.PersistToData();
        }

        // ── UI ───────────────────────────────────────────────────────────────

        private void EnsureUi()
        {
            if (_uiBuilt) return;
            _uiBuilt = true;

            var root = rootVisualElement;
            root.Clear();
            root.style.flexDirection = FlexDirection.Column;

            _tabBar = new VisualElement { name = "graph-editor-tabs" };
            _tabBar.style.flexDirection = FlexDirection.Row;
            _tabBar.style.flexShrink = 0f;
            _tabBar.style.minHeight = 24f;
            _tabBar.style.backgroundColor = new Color(0f, 0f, 0f, 0.25f);
            root.Add(_tabBar);

            _breadcrumb = new VisualElement { name = "graph-editor-breadcrumb" };
            _breadcrumb.style.flexDirection = FlexDirection.Row;
            _breadcrumb.style.flexShrink = 0f;
            _breadcrumb.style.alignItems = Align.Center;
            _breadcrumb.style.paddingLeft = 6f;
            _breadcrumb.style.minHeight = 20f;
            _breadcrumb.style.backgroundColor = new Color(0f, 0f, 0f, 0.12f);
            root.Add(_breadcrumb);

            _content = new VisualElement { name = "graph-editor-content" };
            _content.style.flexGrow = 1f;
            root.Add(_content);

            _emptyState = BuildEmptyState();
            root.Add(_emptyState);

            // After a domain reload: forget graphs whose asset was deleted, then rebuild the live panel lists.
            for (int i = _tabs.Count - 1; i >= 0; i--)
            {
                var stack = _tabs[i].Stack;
                int firstMissing = stack.FindIndex(g => g == null || !GraphEditorWindowRegistry.HasPanel(g.GetType()));
                if (firstMissing >= 0) stack.RemoveRange(firstMissing, stack.Count - firstMissing);
                if (stack.Count == 0) _tabs.RemoveAt(i);
            }
            _panels.Clear();
            foreach (var t in _tabs)
            {
                var list = new List<GraphEditorPanel>();
                for (int i = 0; i < t.Stack.Count; i++) list.Add(null);
                _panels.Add(list);
            }
            if (_tabs.Count == 0) _active = -1;
            else _active = Mathf.Clamp(_active, 0, _tabs.Count - 1);

            ShowActive();
        }

        private VisualElement BuildEmptyState()
        {
            var empty = new VisualElement { name = "graph-editor-empty" };
            empty.style.flexGrow = 1f;
            empty.style.alignItems = Align.Center;
            empty.style.justifyContent = Justify.Center;

            var title = new Label("No graph open");
            title.style.fontSize = 16f;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginBottom = 10f;
            empty.Add(title);

            var open = new Button { text = "Open graph…", name = "open-graph" };
            open.style.minWidth = 180f;
            open.style.height = 30f;
            open.style.fontSize = 13f;
            open.clicked += () => ShowPicker(open);
            empty.Add(open);

            var hint = new Label("…or double-click a graph asset in the Project window.");
            hint.style.opacity = 0.6f;
            hint.style.marginTop = 6f;
            empty.Add(hint);

            _recentList = new VisualElement { name = "graph-editor-recent" };
            _recentList.style.marginTop = 18f;
            _recentList.style.alignItems = Align.Center;
            empty.Add(_recentList);
            return empty;
        }

        private void RefreshRecent()
        {
            _recentList.Clear();
            var recent = GraphBrowser.RecentGraphs(8);
            if (recent.Count == 0) return;
            var header = new Label("Recent");
            header.style.opacity = 0.7f;
            header.style.marginBottom = 4f;
            _recentList.Add(header);
            foreach (var g in recent)
            {
                var graph = g;
                var link = new Button(() => OpenGraph(graph))
                {
                    text = $"{graph.name}   ·   {GraphBrowser.DisplayType(graph.GetType())}",
                    tooltip = AssetDatabase.GetAssetPath(graph)
                };
                link.style.minWidth = 260f;
                _recentList.Add(link);
            }
        }

        private void ShowPicker(VisualElement anchor) =>
            GraphPickerWindow.Show(anchor.worldBound, this, OpenGraph);

        // Shows the active tab's top panel (building it on first show), hides the others, redraws tabs + crumbs.
        private void ShowActive()
        {
            if (!_uiBuilt) return;

            bool empty = _tabs.Count == 0;
            _emptyState.style.display = empty ? DisplayStyle.Flex : DisplayStyle.None;
            _content.style.display = empty ? DisplayStyle.None : DisplayStyle.Flex;
            if (empty) RefreshRecent();

            GraphEditorPanel shown = null;
            if (!empty)
            {
                int level = _tabs[_active].Stack.Count - 1;
                shown = EnsurePanel(_active, level);
            }

            foreach (var tabPanels in _panels)
                foreach (var p in tabPanels)
                    if (p?.Root != null) p.Root.style.display = p == shown ? DisplayStyle.Flex : DisplayStyle.None;

            RebuildTabBar();
            RebuildBreadcrumb();
        }

        private GraphEditorPanel PanelAt(int tab, int level) =>
            tab >= 0 && tab < _panels.Count && level >= 0 && level < _panels[tab].Count ? _panels[tab][level] : null;

        private GraphEditorPanel EnsurePanel(int tab, int level)
        {
            var existing = _panels[tab][level];
            if (existing != null) return existing;

            var graph = _tabs[tab].Stack[level];
            if (!GraphEditorWindowRegistry.TryCreatePanel(graph.GetType(), out var panel)) return null;
            panel.LinkedGraphRequested = NavigateInto;
            var root = panel.Build();
            root.style.flexGrow = 1f;
            _content.Add(root);
            panel.LoadGraph(graph);
            _panels[tab][level] = panel;
            return panel;
        }

        private static void DisposePanel(GraphEditorPanel panel)
        {
            if (panel == null) return;
            panel.LinkedGraphRequested = null;
            panel.Teardown();
        }

        private void RebuildTabBar()
        {
            _tabBar.Clear();
            for (int i = 0; i < _tabs.Count; i++)
            {
                int index = i;
                var graph = Top(_tabs[i]);
                bool active = i == _active;

                var tab = new VisualElement { name = "graph-editor-tab" };
                tab.style.flexDirection = FlexDirection.Row;
                tab.style.alignItems = Align.Center;
                tab.style.paddingLeft = 8f;
                tab.style.paddingRight = 2f;
                tab.style.borderRightWidth = 1f;
                tab.style.borderRightColor = new Color(0f, 0f, 0f, 0.35f);
                tab.style.borderBottomWidth = 2f;
                tab.style.borderBottomColor = active ? new Color(0.35f, 0.6f, 1f) : Color.clear;
                tab.style.backgroundColor = active ? new Color(1f, 1f, 1f, 0.10f) : Color.clear;
                tab.tooltip = graph != null ? $"{AssetDatabase.GetAssetPath(_tabs[i].Stack[0])}" : string.Empty;

                var label = new Label(TabLabel(_tabs[i]));
                label.style.unityFontStyleAndWeight = active ? FontStyle.Bold : FontStyle.Normal;
                tab.Add(label);

                var close = new Button(() => CloseTab(index)) { text = "×", tooltip = "Close (saves the graph)" };
                close.style.marginLeft = 4f;
                close.style.width = 18f;
                close.style.height = 18f;
                close.style.paddingLeft = 0f;
                close.style.paddingRight = 0f;
                close.style.backgroundColor = Color.clear;
                close.style.borderLeftWidth = close.style.borderRightWidth = 0f;
                close.style.borderTopWidth = close.style.borderBottomWidth = 0f;
                tab.Add(close);

                tab.RegisterCallback<MouseDownEvent>(evt =>
                {
                    if (evt.target is Button) return;                                         // the × handles itself
                    if (evt.button == 2) { CloseTab(index); evt.StopPropagation(); }          // middle-click closes
                    else if (evt.button == 0 && index != _active) { ActivateTab(index); evt.StopPropagation(); }
                });
                _tabBar.Add(tab);
            }

            var add = new Button { text = "+", tooltip = "Open a graph in a new tab" };
            add.style.width = 24f;
            add.clicked += () => ShowPicker(add);
            _tabBar.Add(add);
        }

        private void RebuildBreadcrumb()
        {
            _breadcrumb.Clear();
            bool show = _active >= 0 && _tabs[_active].Stack.Count > 1;
            _breadcrumb.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;

            var stack = _tabs[_active].Stack;
            for (int i = 0; i < stack.Count; i++)
            {
                int level = i;
                bool last = i == stack.Count - 1;
                if (i > 0)
                {
                    var sep = new Label("›");
                    sep.style.opacity = 0.6f;
                    sep.style.marginLeft = 4f;
                    sep.style.marginRight = 4f;
                    _breadcrumb.Add(sep);
                }

                var name = stack[i] != null ? stack[i].name : "(missing)";
                if (last)
                {
                    var current = new Label(name);
                    current.style.unityFontStyleAndWeight = FontStyle.Bold;
                    _breadcrumb.Add(current);
                }
                else
                {
                    var crumb = new Button(() => NavigateTo(level)) { text = name, tooltip = "Back to this graph" };
                    crumb.style.backgroundColor = Color.clear;
                    crumb.style.borderLeftWidth = crumb.style.borderRightWidth = 0f;
                    crumb.style.borderTopWidth = crumb.style.borderBottomWidth = 0f;
                    crumb.style.color = new Color(0.55f, 0.75f, 1f);
                    _breadcrumb.Add(crumb);
                }
            }
        }

        private static string TabLabel(TabState tab)
        {
            var top = Top(tab);
            var name = top != null ? top.name : "(missing)";
            return tab.Stack.Count > 1 && tab.Stack[0] != null ? $"{tab.Stack[0].name} › {name}" : name;
        }

        private static BaseGraph Top(TabState tab) => tab.Stack.Count > 0 ? tab.Stack[tab.Stack.Count - 1] : null;
    }
}
