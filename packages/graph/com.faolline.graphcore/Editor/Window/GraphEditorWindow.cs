using Faolline.GraphLogging.Editor;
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
    /// The graph editor window (<c>Window ▸ Faolline ▸ Graph Editor</c>): every graph type with a registered
    /// <see cref="GraphEditorPanel"/> opens here, one <b>tab</b> per graph, instead of one window per asset.
    /// <list type="bullet">
    /// <item>Double-clicking a graph asset, or <see cref="Open"/>, activates its tab (in whichever Graph Editor
    /// window and zone has it) or adds one to the zone last clicked.</item>
    /// <item>Double-clicking a SubGraph / GraphLink node descends into the target in the same tab; the
    /// <b>breadcrumb</b> above the toolbar walks back up.</item>
    /// <item>The window splits into <b>two zones</b> (side by side or stacked), each with its own tabs: right-click a
    /// tab › Split Right / Split Down / Move to Other Side. Move to New Window sends it to another Graph Editor
    /// window — open as many as needed, like any Unity window (<c>New Graph Editor Window</c>).</item>
    /// <item>With no tab open, the window shows <b>Open graph…</b> (a searchable list of the project's graphs) and
    /// the recently opened graphs.</item>
    /// </list>
    /// Tabs, breadcrumbs and the split survive a domain reload (Play, recompile, reopening Unity). Every action below
    /// works on the <b>focused</b> zone (the one last clicked).
    /// </summary>
    public sealed class GraphEditorWindow : EditorWindow, IHasCustomMenu
    {
        [Serializable]
        private sealed class TabState
        {
            public List<BaseGraph> Stack = new List<BaseGraph>();   // [0] = the opened graph, last = shown
        }

        [Serializable]
        private sealed class GroupState
        {
            public List<TabState> Tabs = new List<TabState>();
            public int Active = -1;
        }

        // The live UI of one zone; its panels are parallel to the zone's tabs and their breadcrumb levels
        // (null = not built yet — rebuilt lazily, e.g. after a domain reload).
        private sealed class GroupUi
        {
            public VisualElement Root, TabBar, Breadcrumb, Content, Empty, Recent;
            public readonly List<List<GraphEditorPanel>> Panels = new List<List<GraphEditorPanel>>();
        }

        private static string Title => Tr.T("Graph Editor");

        [SerializeField] private List<GroupState> _groups = new List<GroupState> { new GroupState() };
        [SerializeField] private int _focused;
        [SerializeField] private bool _vertical;

        private readonly List<GroupUi> _ui = new List<GroupUi>();
        private bool _uiBuilt;
        private static GraphEditorWindow s_lastFocused;

        // ── Public surface (the focused zone) ────────────────────────────────

        /// <summary>Number of open tabs in the focused zone.</summary>
        public int TabCount => G.Tabs.Count;

        /// <summary>Index of the shown tab in the focused zone, or -1 when it has none.</summary>
        public int ActiveTabIndex => G.Active;

        /// <summary>The graph shown in the focused zone (the deepest breadcrumb level), or null.</summary>
        public BaseGraph ActiveGraph => G.Active >= 0 ? Top(G.Tabs[G.Active]) : null;

        /// <summary>The panel editing <see cref="ActiveGraph"/>, or null.</summary>
        public GraphEditorPanel ActivePanel =>
            G.Active >= 0 ? PanelAt(_focused, G.Active, G.Tabs[G.Active].Stack.Count - 1) : null;

        /// <summary>The focused zone's breadcrumb, opened graph first. Empty when it has no tab.</summary>
        public IReadOnlyList<BaseGraph> Breadcrumb =>
            G.Active >= 0 ? G.Tabs[G.Active].Stack : (IReadOnlyList<BaseGraph>)Array.Empty<BaseGraph>();

        /// <summary>True while no tab is open at all and the "Open graph…" screen is shown.</summary>
        public bool IsShowingEmptyState => _groups.Count == 1 && _groups[0].Tabs.Count == 0;

        /// <summary>The graph shown in tab <paramref name="index"/> of the focused zone.</summary>
        public BaseGraph GraphInTab(int index) => Top(G.Tabs[index]);

        /// <summary>1, or 2 when the window is split.</summary>
        public int GroupCount => _groups.Count;

        /// <summary>The zone the actions apply to (the one last clicked).</summary>
        public int FocusedGroupIndex => _focused;

        /// <summary>True when the two zones are stacked (Split Down), false when side by side.</summary>
        public bool IsSplitVertical => _vertical;

        /// <summary>The graphs shown by the tabs of zone <paramref name="group"/>, in tab order.</summary>
        public List<BaseGraph> GraphsInGroup(int group)
        {
            var list = new List<BaseGraph>();
            foreach (var t in _groups[group].Tabs) list.Add(Top(t));
            return list;
        }

        /// <summary>True if a tab of this window (any zone) shows <paramref name="graph"/>.</summary>
        public bool ContainsGraph(BaseGraph graph) => FindTab(graph, out _, out _);

        // ── Opening ──────────────────────────────────────────────────────────

        [MenuItem("Window/Faolline/Graph Editor", priority = 0)]
        [MenuItem("Faolline/Graph Editor", priority = 0)]
        private static void ShowWindowMenu() => ShowWindow();

        [MenuItem("Window/Faolline/New Graph Editor Window", priority = 1)]
        [MenuItem("Faolline/New Graph Editor Window", priority = 1)]
        private static void NewWindowMenu() => NewWindow();

        /// <summary>Shows the Graph Editor window (an open one is focused; one is created when none is open).</summary>
        public static GraphEditorWindow ShowWindow()
        {
            var window = GetWindow<GraphEditorWindow>();
            window.titleContent = new GUIContent(Title);
            return window;
        }

        /// <summary>Opens one more Graph Editor window (docked beside the existing ones; drag it anywhere).</summary>
        public static GraphEditorWindow NewWindow()
        {
            var window = CreateWindow<GraphEditorWindow>(Title, typeof(GraphEditorWindow));
            window.titleContent = new GUIContent(Title);
            return window;
        }

        /// <summary>
        /// Opens <paramref name="graph"/>: brings back the Graph Editor window and zone already showing it, otherwise
        /// adds a tab to the last Graph Editor window used (one is created when none is open).
        /// </summary>
        public static void Open(BaseGraph graph)
        {
            if (graph == null) return;
            foreach (var existing in Resources.FindObjectsOfTypeAll<GraphEditorWindow>())
            {
                if (!existing.ContainsGraph(graph)) continue;
                existing.Show();
                existing.Focus();
                existing.OpenGraph(graph);
                return;
            }
            var target = s_lastFocused != null ? s_lastFocused : ShowWindow();
            target.Show();
            target.Focus();
            target.OpenGraph(graph);
        }

        [OnOpenAsset]
        private static bool OnOpenAsset(EntityId entityId, int line)
        {
            var graph = EditorUtility.EntityIdToObject(entityId) as BaseGraph;
            if (graph == null || !GraphEditorWindowRegistry.HasPanel(graph.GetType())) return false;
            Open(graph);
            return true;
        }

        /// <summary>
        /// Activates the tab showing <paramref name="graph"/> (any zone of this window — that zone gets the focus),
        /// or opens it in a new tab of the focused zone.
        /// </summary>
        public void OpenGraph(BaseGraph graph)
        {
            if (graph == null) return;
            if (!GraphEditorWindowRegistry.HasPanel(graph.GetType()))
            {
                Logging.Warning("GraphCore.Editor", $"Graph Editor: no panel registered for '{graph.GetType().Name}'.");
                return;
            }
            EnsureUi();
            GraphBrowser.NoteOpened(graph);

            if (FindTab(graph, out var g, out var t))
            {
                _focused = g;
                ActivateTab(t);
                return;
            }
            AddTab(_focused, new List<BaseGraph> { graph }, null);
        }

        /// <summary>Gives the focus to zone <paramref name="group"/> (the actions then apply to it).</summary>
        public void FocusGroup(int group)
        {
            if (group < 0 || group >= _groups.Count || group == _focused) return;
            _focused = group;
            RefreshChrome();
        }

        /// <summary>Shows tab <paramref name="index"/> of the focused zone.</summary>
        public void ActivateTab(int index)
        {
            if (index < 0 || index >= G.Tabs.Count) return;
            EnsureUi();
            G.Active = index;
            ShowGroup(_focused);
            RefreshChrome();
        }

        // ── Breadcrumb ───────────────────────────────────────────────────────

        /// <summary>
        /// Descends into <paramref name="target"/> in the focused zone's tab (what a SubGraph / GraphLink double-click
        /// does); the breadcrumb gains a level. A graph type with no panel is handed to
        /// <see cref="GraphEditorWindowRegistry.Open"/> instead.
        /// </summary>
        public void NavigateInto(BaseGraph target)
        {
            if (target == null) { EditorFeedback.Notify(rootVisualElement, Tr.T("The linked graph is missing.")); return; }
            if (G.Active < 0) { OpenGraph(target); return; }
            if (!GraphEditorWindowRegistry.HasPanel(target.GetType())) { GraphEditorWindowRegistry.Open(target); return; }
            if (target == ActiveGraph) return;

            var tab = G.Tabs[G.Active];
            int existing = tab.Stack.IndexOf(target);   // a crumb already in this tab: walk back instead of a cycle
            if (existing >= 0) { NavigateTo(existing); return; }

            tab.Stack.Add(target);
            U.Panels[G.Active].Add(null);
            ShowGroup(_focused);
            RefreshChrome();
        }

        /// <summary>Walks the focused zone's breadcrumb back to <paramref name="level"/> (0 = the opened graph).</summary>
        public void NavigateTo(int level)
        {
            if (G.Active < 0) return;
            var tab = G.Tabs[G.Active];
            var panels = U.Panels[G.Active];
            if (level < 0 || level >= tab.Stack.Count - 1) return;
            for (int i = tab.Stack.Count - 1; i > level; i--)
            {
                DisposePanel(panels[i]);
                panels.RemoveAt(i);
                tab.Stack.RemoveAt(i);
            }
            AssetDatabase.SaveAssets();
            ShowGroup(_focused);
            RefreshChrome();
        }

        // ── Tabs: close / split / move ───────────────────────────────────────

        /// <summary>Closes tab <paramref name="index"/> of the focused zone (its graphs are saved first).</summary>
        public void CloseTab(int index)
        {
            if (index < 0 || index >= G.Tabs.Count) return;
            RemoveTab(_focused, index, dispose: true);
            AssetDatabase.SaveAssets();
            AfterTabsChanged();
        }

        /// <summary>Closes every tab of the focused zone but <paramref name="index"/>.</summary>
        public void CloseOtherTabs(int index)
        {
            if (index < 0 || index >= G.Tabs.Count) return;
            for (int i = G.Tabs.Count - 1; i >= 0; i--)
                if (i != index) RemoveTab(_focused, i, dispose: true);
            AssetDatabase.SaveAssets();
            AfterTabsChanged();
        }

        /// <summary>Closes every tab of the focused zone.</summary>
        public void CloseAllTabs()
        {
            for (int i = G.Tabs.Count - 1; i >= 0; i--) RemoveTab(_focused, i, dispose: true);
            AssetDatabase.SaveAssets();
            AfterTabsChanged();
        }

        /// <summary>
        /// Moves tab <paramref name="index"/> of the focused zone into a second zone — beside it, or below it when
        /// <paramref name="vertical"/>. Already split: the zones take that orientation, and the tab moves to the other
        /// zone only if it shares its zone (moving a zone's only tab would empty it and undo the split). A zone keeps
        /// at least one tab, so the last tab of an unsplit window cannot be split off.
        /// </summary>
        public void SplitTab(int index, bool vertical)
        {
            if (index < 0 || index >= G.Tabs.Count) return;
            if (_groups.Count == 1 && G.Tabs.Count < 2)
            {
                EditorFeedback.Notify(rootVisualElement, Tr.T("Open a second graph to split the window."));
                return;
            }
            _vertical = vertical;
            if (_groups.Count == 2 && G.Tabs.Count < 2)
            {
                RebuildLayout();   // re-orient only
                return;
            }
            if (_groups.Count == 1)
            {
                _groups.Add(new GroupState());
                _ui.Add(BuildGroupUi());
            }
            MoveTab(_focused, index, 1 - _focused);
        }

        /// <summary>Moves tab <paramref name="index"/> of the focused zone to the other zone (when split).</summary>
        public void MoveTabToOtherGroup(int index)
        {
            if (_groups.Count < 2 || index < 0 || index >= G.Tabs.Count) return;
            MoveTab(_focused, index, 1 - _focused);
        }

        /// <summary>Gathers both zones' tabs into one zone again.</summary>
        public void Unsplit()
        {
            if (_groups.Count < 2) return;
            while (_groups[1].Tabs.Count > 0) MoveTab(1, 0, 0, layout: false);
            CollapseEmptyGroups();
            RebuildLayout();
        }

        /// <summary>Sends tab <paramref name="index"/> of the focused zone (with its breadcrumb) to a new Graph Editor window.</summary>
        public GraphEditorWindow MoveTabToNewWindow(int index)
        {
            if (index < 0 || index >= G.Tabs.Count) return null;
            var stack = new List<BaseGraph>(G.Tabs[index].Stack);
            RemoveTab(_focused, index, dispose: true);
            AssetDatabase.SaveAssets();
            AfterTabsChanged();

            var window = NewWindow();
            window.EnsureUi();
            window.AddTab(window._focused, stack, null);
            window.Focus();
            return window;
        }

        // ── IHasCustomMenu (the window's ⋮ menu) ─────────────────────────────

        public void AddItemsToMenu(GenericMenu menu)
        {
            menu.AddItem(new GUIContent(Tr.T("New Graph Editor Window")), false, () => NewWindow());
            bool canSplit = G.Active >= 0 && (_groups.Count == 2 || G.Tabs.Count > 1);
            AddMenuItem(menu, Tr.T("Split Right"), canSplit, () => SplitTab(G.Active, false));
            AddMenuItem(menu, Tr.T("Split Down"), canSplit, () => SplitTab(G.Active, true));
            AddMenuItem(menu, Tr.T("Unsplit"), _groups.Count == 2, Unsplit);
        }

        private static void AddMenuItem(GenericMenu menu, string label, bool enabled, GenericMenu.MenuFunction action)
        {
            if (enabled) menu.AddItem(new GUIContent(label), false, action);
            else menu.AddDisabledItem(new GUIContent(label));
        }

        // ── Lifecycle ────────────────────────────────────────────────────────

        private void OnEnable()
        {
            titleContent = new GUIContent(Title);
            EditorApplication.quitting += OnEditorQuitting;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EnsureUi();
        }

        private void CreateGUI() => EnsureUi();

        private void OnFocus() => s_lastFocused = this;

        private void OnDisable()
        {
            EditorApplication.quitting -= OnEditorQuitting;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            // Domain reload / close: sync every canvas into its data, then drop the live UI (rebuilt in OnEnable).
            foreach (var ui in _ui)
                foreach (var tabPanels in ui.Panels)
                    foreach (var p in tabPanels) DisposePanel(p);
            _ui.Clear();
            _uiBuilt = false;
            rootVisualElement.Clear();
        }

        private void OnDestroy()
        {
            if (s_lastFocused == this) s_lastFocused = null;
            foreach (var g in _groups)
                if (g.Tabs.Count > 0) { AssetDatabase.SaveAssets(); break; }
        }

        private void OnEditorQuitting()
        {
            foreach (var p in AllPanels()) p.SaveToDisk();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            // Safety net for "Enter Play Mode Options" without a domain reload (no OnDisable fires).
            if (change == PlayModeStateChange.ExitingEditMode)
                foreach (var p in AllPanels()) p.PersistToData();
        }

        // ── Internals: model ─────────────────────────────────────────────────

        private GroupState G => _groups[_focused];
        private GroupUi U => _ui[_focused];

        private bool FindTab(BaseGraph graph, out int group, out int tab)
        {
            for (group = 0; group < _groups.Count; group++)
                for (tab = 0; tab < _groups[group].Tabs.Count; tab++)
                    if (Top(_groups[group].Tabs[tab]) == graph) return true;
            group = -1;
            tab = -1;
            return false;
        }

        private void AddTab(int group, List<BaseGraph> stack, List<GraphEditorPanel> panels)
        {
            EnsureUi();
            var tab = new TabState();
            tab.Stack.AddRange(stack);
            _groups[group].Tabs.Add(tab);
            if (panels == null)
            {
                panels = new List<GraphEditorPanel>();
                for (int i = 0; i < stack.Count; i++) panels.Add(null);
            }
            _ui[group].Panels.Add(panels);
            _focused = group;
            G.Active = G.Tabs.Count - 1;
            ShowGroup(group);
            RefreshChrome();
        }

        // Removes tab [group][index] (disposing its panels, or detaching them for a move) and fixes the active index.
        private List<GraphEditorPanel> RemoveTab(int group, int index, bool dispose)
        {
            var state = _groups[group];
            var panels = _ui[group].Panels[index];
            if (dispose) foreach (var p in panels) DisposePanel(p);
            else foreach (var p in panels) p?.Root?.RemoveFromHierarchy();
            _ui[group].Panels.RemoveAt(index);
            state.Tabs.RemoveAt(index);

            if (state.Tabs.Count == 0) state.Active = -1;
            else if (state.Active >= index)
                state.Active = Mathf.Clamp(state.Active - (state.Active > index ? 1 : 0), 0, state.Tabs.Count - 1);
            return panels;
        }

        private void MoveTab(int from, int index, int to, bool layout = true)
        {
            var stack = new List<BaseGraph>(_groups[from].Tabs[index].Stack);
            var panels = RemoveTab(from, index, dispose: false);   // live panels move along (Run sessions kept)

            var tab = new TabState();
            tab.Stack.AddRange(stack);
            _groups[to].Tabs.Add(tab);
            _ui[to].Panels.Add(panels);
            foreach (var p in panels)
                if (p?.Root != null) _ui[to].Content.Add(p.Root);
            _groups[to].Active = _groups[to].Tabs.Count - 1;
            _focused = to;

            if (!layout) return;
            CollapseEmptyGroups();
            RebuildLayout();
        }

        private void AfterTabsChanged()
        {
            bool collapsed = CollapseEmptyGroups();
            if (collapsed) RebuildLayout();
            else
            {
                ShowGroup(_focused);
                RefreshChrome();
            }
        }

        // A split zone left without tabs goes away; the window keeps at least one zone.
        private bool CollapseEmptyGroups()
        {
            if (_groups.Count < 2) return false;
            for (int g = _groups.Count - 1; g >= 0 && _groups.Count > 1; g--)
            {
                if (_groups[g].Tabs.Count > 0) continue;
                _groups.RemoveAt(g);
                _ui[g].Root.RemoveFromHierarchy();
                _ui.RemoveAt(g);
                if (_focused >= _groups.Count || _focused == g) _focused = 0;
                return true;
            }
            return false;
        }

        private IEnumerable<GraphEditorPanel> AllPanels()
        {
            foreach (var ui in _ui)
                foreach (var tabPanels in ui.Panels)
                    foreach (var p in tabPanels)
                        if (p != null) yield return p;
        }

        private GraphEditorPanel PanelAt(int group, int tab, int level) =>
            group >= 0 && group < _ui.Count && tab >= 0 && tab < _ui[group].Panels.Count
            && level >= 0 && level < _ui[group].Panels[tab].Count
                ? _ui[group].Panels[tab][level]
                : null;

        private GraphEditorPanel EnsurePanel(int group, int tab, int level)
        {
            var existing = _ui[group].Panels[tab][level];
            if (existing != null) return existing;

            var graph = _groups[group].Tabs[tab].Stack[level];
            if (!GraphEditorWindowRegistry.TryCreatePanel(graph.GetType(), out var panel)) return null;
            var ui = _ui[group];
            panel.LinkedGraphRequested = target =>
            {
                _focused = _ui.IndexOf(ui);   // the click came from this zone
                NavigateInto(target);
            };
            var root = panel.Build();
            root.style.flexGrow = 1f;
            ui.Content.Add(root);
            panel.LoadGraph(graph);
            ui.Panels[tab][level] = panel;
            return panel;
        }

        private static void DisposePanel(GraphEditorPanel panel)
        {
            if (panel == null) return;
            panel.LinkedGraphRequested = null;
            panel.Teardown();
        }

        // ── Internals: UI ────────────────────────────────────────────────────

        private void EnsureUi()
        {
            if (_uiBuilt) return;
            _uiBuilt = true;

            // After a domain reload: forget graphs whose asset was deleted (or lost its panel), drop empty tabs/zones.
            if (_groups == null || _groups.Count == 0) _groups = new List<GroupState> { new GroupState() };
            foreach (var g in _groups)
            {
                for (int i = g.Tabs.Count - 1; i >= 0; i--)
                {
                    var stack = g.Tabs[i].Stack;
                    int firstMissing = stack.FindIndex(x => x == null || !GraphEditorWindowRegistry.HasPanel(x.GetType()));
                    if (firstMissing >= 0) stack.RemoveRange(firstMissing, stack.Count - firstMissing);
                    if (stack.Count == 0) g.Tabs.RemoveAt(i);
                }
                g.Active = g.Tabs.Count == 0 ? -1 : Mathf.Clamp(g.Active, 0, g.Tabs.Count - 1);
            }
            for (int i = _groups.Count - 1; i >= 0 && _groups.Count > 1; i--)
                if (_groups[i].Tabs.Count == 0) _groups.RemoveAt(i);
            if (_groups.Count > 2) _groups.RemoveRange(2, _groups.Count - 2);
            _focused = Mathf.Clamp(_focused, 0, _groups.Count - 1);

            _ui.Clear();
            foreach (var g in _groups)
            {
                var ui = BuildGroupUi();
                foreach (var t in g.Tabs)
                {
                    var list = new List<GraphEditorPanel>();
                    for (int i = 0; i < t.Stack.Count; i++) list.Add(null);
                    ui.Panels.Add(list);
                }
                _ui.Add(ui);
            }
            RebuildLayout();
        }

        private GroupUi BuildGroupUi()
        {
            var ui = new GroupUi();
            ui.Root = new VisualElement { name = "graph-editor-group" };
            ui.Root.style.flexGrow = 1f;
            ui.Root.style.flexDirection = FlexDirection.Column;
            ui.Root.style.minWidth = 160f;
            ui.Root.style.minHeight = 120f;
            // A click anywhere in a zone makes it the focused one (where new tabs and actions go).
            ui.Root.RegisterCallback<PointerDownEvent>(_ =>
            {
                int index = _ui.IndexOf(ui);
                if (index >= 0 && index != _focused) { _focused = index; RefreshChrome(); }
            }, TrickleDown.TrickleDown);

            ui.TabBar = new VisualElement { name = "graph-editor-tabs" };
            ui.TabBar.style.flexDirection = FlexDirection.Row;
            ui.TabBar.style.flexShrink = 0f;
            ui.TabBar.style.minHeight = 24f;
            ui.TabBar.style.backgroundColor = new Color(0f, 0f, 0f, 0.25f);
            ui.TabBar.style.borderTopWidth = 2f;
            ui.Root.Add(ui.TabBar);

            ui.Breadcrumb = new VisualElement { name = "graph-editor-breadcrumb" };
            ui.Breadcrumb.style.flexDirection = FlexDirection.Row;
            ui.Breadcrumb.style.flexShrink = 0f;
            ui.Breadcrumb.style.alignItems = Align.Center;
            ui.Breadcrumb.style.paddingLeft = 6f;
            ui.Breadcrumb.style.minHeight = 20f;
            ui.Breadcrumb.style.backgroundColor = new Color(0f, 0f, 0f, 0.12f);
            ui.Root.Add(ui.Breadcrumb);

            ui.Content = new VisualElement { name = "graph-editor-content" };
            ui.Content.style.flexGrow = 1f;
            ui.Root.Add(ui.Content);

            ui.Empty = BuildEmptyState(ui);
            ui.Root.Add(ui.Empty);
            return ui;
        }

        private VisualElement BuildEmptyState(GroupUi ui)
        {
            var empty = new VisualElement { name = "graph-editor-empty" };
            empty.style.flexGrow = 1f;
            empty.style.alignItems = Align.Center;
            empty.style.justifyContent = Justify.Center;

            var title = new Label(Tr.T("No graph open"));
            title.style.fontSize = 16f;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginBottom = 10f;
            empty.Add(title);

            var open = new Button { text = Tr.T("Open graph…"), name = "open-graph" };
            open.style.minWidth = 180f;
            open.style.height = 30f;
            open.style.fontSize = 13f;
            open.clicked += () => ShowPicker(open, ui);
            empty.Add(open);

            var hint = new Label(Tr.T("…or double-click a graph asset in the Project window."));
            hint.style.opacity = 0.6f;
            hint.style.marginTop = 6f;
            empty.Add(hint);

            ui.Recent = new VisualElement { name = "graph-editor-recent" };
            ui.Recent.style.marginTop = 18f;
            ui.Recent.style.alignItems = Align.Center;
            empty.Add(ui.Recent);
            return empty;
        }

        // Places the zone roots: alone, or in a resizable split (side by side / stacked).
        private void RebuildLayout()
        {
            var root = rootVisualElement;
            foreach (var ui in _ui)
            {
                ui.Root.RemoveFromHierarchy();
                ResetPaneSizing(ui.Root);
            }
            root.Clear();
            root.style.flexDirection = FlexDirection.Column;

            if (_ui.Count == 1)
            {
                root.Add(_ui[0].Root);
            }
            else
            {
                float size = _vertical ? position.height : position.width;
                float half = Mathf.Max(200f, size > 1f ? size * 0.5f : 400f);
                var split = new TwoPaneSplitView(0, half,
                    _vertical ? TwoPaneSplitViewOrientation.Vertical : TwoPaneSplitViewOrientation.Horizontal)
                {
                    name = "graph-editor-split"
                };
                split.style.flexGrow = 1f;
                split.Add(_ui[0].Root);
                split.Add(_ui[1].Root);
                root.Add(split);
            }
            for (int g = 0; g < _ui.Count; g++) ShowGroup(g);
            RefreshChrome();
        }

        // A TwoPaneSplitView pins its fixed pane with inline sizes (width or height, no grow/shrink). Out of the split
        // (Unsplit, a collapsed zone, a re-split the other way) the zone must fill the window again.
        private static void ResetPaneSizing(VisualElement zone)
        {
            zone.style.width = StyleKeyword.Null;
            zone.style.height = StyleKeyword.Null;
            zone.style.flexBasis = StyleKeyword.Null;
            zone.style.left = StyleKeyword.Null;
            zone.style.top = StyleKeyword.Null;
            zone.style.flexGrow = 1f;
            zone.style.flexShrink = 1f;
        }

        // Shows zone [group]'s active top panel (building it on first show) and hides its other panels.
        private void ShowGroup(int group)
        {
            if (!_uiBuilt || group < 0 || group >= _ui.Count) return;
            var state = _groups[group];
            var ui = _ui[group];
            bool empty = state.Tabs.Count == 0;
            ui.Empty.style.display = empty ? DisplayStyle.Flex : DisplayStyle.None;
            ui.Content.style.display = empty ? DisplayStyle.None : DisplayStyle.Flex;
            if (empty) RefreshRecent(ui);

            GraphEditorPanel shown = empty ? null : EnsurePanel(group, state.Active, state.Tabs[state.Active].Stack.Count - 1);
            foreach (var tabPanels in ui.Panels)
                foreach (var p in tabPanels)
                    if (p?.Root != null) p.Root.style.display = p == shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Tab bars + breadcrumbs of every zone (the focused zone is outlined when split).
        private void RefreshChrome()
        {
            if (!_uiBuilt) return;
            for (int g = 0; g < _ui.Count; g++)
            {
                bool focused = g == _focused && _ui.Count > 1;
                _ui[g].TabBar.style.borderTopColor = focused ? new Color(0.35f, 0.6f, 1f) : Color.clear;
                RebuildTabBar(g);
                RebuildBreadcrumb(g);
            }
        }

        private void RefreshRecent(GroupUi ui)
        {
            ui.Recent.Clear();
            var recent = GraphBrowser.RecentGraphs(8);
            if (recent.Count == 0) return;
            var header = new Label(Tr.T("Recent"));
            header.style.opacity = 0.7f;
            header.style.marginBottom = 4f;
            ui.Recent.Add(header);
            foreach (var g in recent)
            {
                var graph = g;
                var link = new Button(() => { _focused = Mathf.Max(0, _ui.IndexOf(ui)); OpenGraph(graph); })
                {
                    text = $"{graph.name}   ·   {GraphBrowser.DisplayType(graph.GetType())}",
                    tooltip = AssetDatabase.GetAssetPath(graph)
                };
                link.style.minWidth = 260f;
                ui.Recent.Add(link);
            }
        }

        private void ShowPicker(VisualElement anchor, GroupUi ui) =>
            GraphPickerWindow.Show(anchor.worldBound, this, graph =>
            {
                _focused = Mathf.Max(0, _ui.IndexOf(ui));
                OpenGraph(graph);
            });

        private void RebuildTabBar(int group)
        {
            var ui = _ui[group];
            var state = _groups[group];
            ui.TabBar.Clear();
            for (int i = 0; i < state.Tabs.Count; i++)
            {
                int index = i;
                bool active = i == state.Active;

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
                var first = state.Tabs[i].Stack.Count > 0 ? state.Tabs[i].Stack[0] : null;
                tab.tooltip = first != null ? AssetDatabase.GetAssetPath(first) : string.Empty;

                var label = new Label(TabLabel(state.Tabs[i]));
                label.style.unityFontStyleAndWeight = active ? FontStyle.Bold : FontStyle.Normal;
                tab.Add(label);

                var close = new Button(() => { _focused = group; CloseTab(index); }) { text = "×", tooltip = Tr.T("Close (saves the graph)") };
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
                    _focused = group;
                    if (evt.button == 2) { CloseTab(index); evt.StopPropagation(); }          // middle-click closes
                    else if (evt.button == 0) { ActivateTab(index); evt.StopPropagation(); }
                });
                tab.AddManipulator(new ContextualMenuManipulator(evt => BuildTabMenu(evt, group, index)));
                ui.TabBar.Add(tab);
            }

            var add = new Button { text = "+", tooltip = Tr.T("Open a graph in a new tab") };
            add.style.width = 24f;
            add.clicked += () => ShowPicker(add, ui);
            ui.TabBar.Add(add);
        }

        private void BuildTabMenu(ContextualMenuPopulateEvent evt, int group, int index)
        {
            var count = _groups[group].Tabs.Count;
            bool split = _groups.Count == 2;
            DropdownMenuAction.Status On(bool ok) => ok ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled;
            Action<DropdownMenuAction> In(Action a) => _ => { _focused = group; a(); };

            evt.menu.AppendAction(Tr.T("Close"), In(() => CloseTab(index)));
            evt.menu.AppendAction(Tr.T("Close Others"), In(() => CloseOtherTabs(index)), On(count > 1));
            evt.menu.AppendAction(Tr.T("Close All"), In(CloseAllTabs));
            evt.menu.AppendSeparator();
            evt.menu.AppendAction(Tr.T("Split Right"), In(() => SplitTab(index, false)), On(split || count > 1));
            evt.menu.AppendAction(Tr.T("Split Down"), In(() => SplitTab(index, true)), On(split || count > 1));
            evt.menu.AppendAction(Tr.T("Move to Other Side"), In(() => MoveTabToOtherGroup(index)), On(split));
            evt.menu.AppendAction(Tr.T("Unsplit"), _ => Unsplit(), On(split));
            evt.menu.AppendSeparator();
            evt.menu.AppendAction(Tr.T("Move to New Window"), In(() => MoveTabToNewWindow(index)));
            evt.StopPropagation();
        }

        private void RebuildBreadcrumb(int group)
        {
            var ui = _ui[group];
            var state = _groups[group];
            ui.Breadcrumb.Clear();
            bool show = state.Active >= 0 && state.Tabs[state.Active].Stack.Count > 1;
            ui.Breadcrumb.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;

            var stack = state.Tabs[state.Active].Stack;
            for (int i = 0; i < stack.Count; i++)
            {
                int level = i;
                if (i > 0)
                {
                    var sep = new Label("›");
                    sep.style.opacity = 0.6f;
                    sep.style.marginLeft = 4f;
                    sep.style.marginRight = 4f;
                    ui.Breadcrumb.Add(sep);
                }

                var name = stack[i] != null ? stack[i].name : "(missing)";
                if (i == stack.Count - 1)
                {
                    var current = new Label(name);
                    current.style.unityFontStyleAndWeight = FontStyle.Bold;
                    ui.Breadcrumb.Add(current);
                }
                else
                {
                    var crumb = new Button(() => { _focused = group; NavigateTo(level); }) { text = name, tooltip = Tr.T("Back to this graph") };
                    crumb.style.backgroundColor = Color.clear;
                    crumb.style.borderLeftWidth = crumb.style.borderRightWidth = 0f;
                    crumb.style.borderTopWidth = crumb.style.borderBottomWidth = 0f;
                    crumb.style.color = new Color(0.55f, 0.75f, 1f);
                    ui.Breadcrumb.Add(crumb);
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
