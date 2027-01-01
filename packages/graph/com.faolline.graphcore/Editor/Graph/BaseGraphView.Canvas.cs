using Faolline.GraphLogging.Editor;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Canvas tools: sticky notes, the minimap, the node search (Space / Ctrl+F) and the zoomed-out view
    /// (headers only, larger titles).
    /// </summary>
    public abstract partial class BaseGraphView
    {
        // ── Sticky notes ─────────────────────────────────────────────────────

        private readonly Dictionary<string, BaseNoteView> _noteViews = new Dictionary<string, BaseNoteView>();

        /// <summary>The note views on the canvas.</summary>
        public IReadOnlyCollection<BaseNoteView> NoteViews => _noteViews.Values;

        private void LoadNotes()
        {
            _noteViews.Clear();
            if (_graph == null) return;
            foreach (var note in _graph.Notes)
                if (note != null) AddNoteView(note);
        }

        private BaseNoteView AddNoteView(GraphNoteData note)
        {
            if (string.IsNullOrEmpty(note.Id)) note.Id = System.Guid.NewGuid().ToString("D");
            var view = new BaseNoteView(note);
            view.DataChanged = () => { _isDirty = true; EditorUtility.SetDirty(_graph); };
            AddElement(view);
            _noteViews[note.Id] = view;
            return view;
        }

        /// <summary>Adds a sticky note at <paramref name="graphPosition"/> (canvas space) to the graph and the canvas.</summary>
        public BaseNoteView AddNote(Vector2 graphPosition)
        {
            if (_graph == null) return null;
            var note = new GraphNoteData { Id = System.Guid.NewGuid().ToString("D"), Position = graphPosition };
            _graph.AddNote(note);
            var view = AddNoteView(note);
            _isDirty = true;
            EditorUtility.SetDirty(_graph);
            return view;
        }

        private void SyncNotesToData()
        {
            foreach (var view in _noteViews.Values) view.SyncToData();
        }

        // ── Minimap ──────────────────────────────────────────────────────────

        private MiniMap _miniMap;
        private const float MiniMapWidth = 200f, MiniMapHeight = 140f, MiniMapMargin = 10f;

        /// <summary>The minimap, or null until it is first shown.</summary>
        public MiniMap MiniMap => _miniMap;

        /// <summary>True while the minimap is shown.</summary>
        public bool IsMiniMapVisible => _miniMap != null && _miniMap.style.display.value != DisplayStyle.None;

        /// <summary>Shows or hides the minimap (bottom-right corner of the canvas).</summary>
        public void SetMiniMapVisible(bool visible)
        {
            if (visible && _miniMap == null)
            {
                _miniMap = new MiniMap { anchored = true, name = "fg-minimap" };
                _miniMap.AddToClassList("fg-minimap");
                Add(_miniMap);
                RegisterCallback<GeometryChangedEvent>(_ => PlaceMiniMap());
            }
            if (_miniMap == null) return;
            _miniMap.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            PlaceMiniMap();
        }

        private void PlaceMiniMap()
        {
            if (_miniMap == null) return;
            var size = layout.size;
            float x = float.IsNaN(size.x) || size.x <= 0f ? MiniMapMargin : size.x - MiniMapWidth - MiniMapMargin;
            float y = float.IsNaN(size.y) || size.y <= 0f ? MiniMapMargin : size.y - MiniMapHeight - MiniMapMargin;
            _miniMap.SetPosition(new Rect(Mathf.Max(MiniMapMargin, x), Mathf.Max(MiniMapMargin, y), MiniMapWidth, MiniMapHeight));
        }

        // ── Node search (Space / Ctrl+F) ─────────────────────────────────────

        private Vector2 _lastPointerPosition;

        private void InitCanvasTools()
        {
            RegisterCallback<PointerMoveEvent>(e => _lastPointerPosition = e.position, TrickleDown.TrickleDown);
            RegisterCallback<KeyDownEvent>(OnCanvasKeyDown);
            viewTransformChanged += _ => UpdateZoomLevel();
            SetMiniMapVisible(GraphEditorPrefs.ShowMiniMap);
            RegisterCallback<AttachToPanelEvent>(_ => GraphEditorPrefs.ShowMiniMapChanged += OnMiniMapPrefChanged);
            RegisterCallback<DetachFromPanelEvent>(_ => GraphEditorPrefs.ShowMiniMapChanged -= OnMiniMapPrefChanged);
        }

        private void OnMiniMapPrefChanged() => SetMiniMapVisible(GraphEditorPrefs.ShowMiniMap);

        private void OnCanvasKeyDown(KeyDownEvent evt)
        {
            // Typing in a field (a title being renamed, a note) keeps its keys.
            if (evt.target is VisualElement target && (target is TextField || target.GetFirstAncestorOfType<TextField>() != null))
                return;
            bool space = evt.keyCode == KeyCode.Space && !evt.ctrlKey && !evt.altKey && !evt.commandKey;
            bool find = evt.keyCode == KeyCode.F && (evt.ctrlKey || evt.commandKey);
            if (!space && !find) return;
            OpenNodeSearch();
            evt.StopPropagation();
        }

        /// <summary>Opens the node search at the mouse: type to filter, Enter or click to select and frame the node.</summary>
        public void OpenNodeSearch()
        {
            if (_graph == null) return;
            var window = EditorWindow.focusedWindow;
            var screen = window != null
                ? window.position.position + _lastPointerPosition
                : GUIUtility.GUIToScreenPoint(_lastPointerPosition);
            var provider = ScriptableObject.CreateInstance<NodeSearchProvider>();
            provider.Canvas = this;
            SearchWindow.Open(new SearchWindowContext(screen), provider);
        }

        /// <summary>The search list: one entry per node, "title · TAG", by title.</summary>
        public List<(string nodeId, string label)> NodeSearchEntries()
        {
            var list = new List<(string, string)>();
            foreach (var kv in _nodeViews)
            {
                var view = kv.Value;
                var label = string.IsNullOrEmpty(view.title) ? kv.Key : view.title;
                var tag = view.TypeStyle?.Tag;
                if (!string.IsNullOrEmpty(tag)) label += "  ·  " + tag;
                list.Add((kv.Key, label));
            }
            list.Sort((a, b) => string.Compare(a.Item2, b.Item2, System.StringComparison.OrdinalIgnoreCase));
            return list;
        }

        /// <summary>Selects the node <paramref name="nodeId"/> and frames it. False when it is not on the canvas.</summary>
        public bool FocusNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId) || !_nodeViews.TryGetValue(nodeId, out var view)) return false;
            ClearSelection();
            AddToSelection(view);
            if (panel != null) FrameSelection();
            return true;
        }

        // ── Zoomed-out view ──────────────────────────────────────────────────

        /// <summary>Below this zoom the canvas shows headers only, with larger titles.</summary>
        public const float ZoomedOutScale = 0.55f;

        /// <summary>True while the canvas is zoomed out past <see cref="ZoomedOutScale"/>.</summary>
        public bool IsZoomedOut => ClassListContains("fg-zoomed-out");

        private void UpdateZoomLevel() => ApplyZoomLevel(contentViewContainer.resolvedStyle.scale.value.x);

        /// <summary>Switches the zoomed-out view on or off for a zoom of <paramref name="scale"/>.</summary>
        public void ApplyZoomLevel(float scale) => EnableInClassList("fg-zoomed-out", scale > 0f && scale < ZoomedOutScale);
    }

    /// <summary>The Space / Ctrl+F node search: a SearchWindow over the canvas's nodes.</summary>
    public sealed class NodeSearchProvider : ScriptableObject, ISearchWindowProvider
    {
        /// <summary>The canvas searched.</summary>
        public BaseGraphView Canvas { get; set; }

        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            var tree = new List<SearchTreeEntry> { new SearchTreeGroupEntry(new GUIContent(Tr.T("Find node")), 0) };
            if (Canvas == null) return tree;
            foreach (var (id, label) in Canvas.NodeSearchEntries())
                tree.Add(new SearchTreeEntry(new GUIContent(label)) { level = 1, userData = id });
            return tree;
        }

        public bool OnSelectEntry(SearchTreeEntry entry, SearchWindowContext context)
            => Canvas != null && Canvas.FocusNode(entry.userData as string);
    }
}
