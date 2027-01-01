using Faolline.GraphLogging.Editor;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// The resizable area below the canvas of a <see cref="GraphEditorPanel"/>: one panel, or several behind tabs.
    /// Takes no room while empty. Its height is kept between graphs and editor sessions.
    /// </summary>
    internal sealed class GraphEditorDock : VisualElement
    {
        private const string HeightPrefKey = "Faolline.GraphCore.Editor.DockHeight";
        private const float DefaultHeight = 240f;
        private const float MinHeight = 120f;
        private const float MinCanvasHeight = 160f;

        private readonly List<(VisualElement content, Button tab)> _panels = new List<(VisualElement, Button)>();
        private readonly VisualElement _handle = new VisualElement { name = "graph-dock-handle" };
        private readonly VisualElement _tabs = new VisualElement { name = "graph-dock-tabs" };
        private VisualElement _resizedWith;
        private float _dragStartY;
        private float _dragStartHeight;

        /// <summary>The panel in front, or null when the dock is empty.</summary>
        public VisualElement Front { get; private set; }

        public GraphEditorDock()
        {
            name = "graph-editor-dock";
            style.flexShrink = 0f;
            style.display = DisplayStyle.None;
            style.height = EditorPrefs.GetFloat(HeightPrefKey, DefaultHeight);
            style.backgroundColor = new Color(0.16f, 0.16f, 0.16f);

            _handle.tooltip = Tr.T("Drag to resize");
            _handle.style.height = 6f;
            _handle.style.flexShrink = 0f;
            _handle.style.borderTopWidth = 1f;
            _handle.style.borderTopColor = new Color(0f, 0f, 0f, 0.6f);
            _handle.RegisterCallback<PointerDownEvent>(OnDragStart);
            _handle.RegisterCallback<PointerMoveEvent>(OnDrag);
            _handle.RegisterCallback<PointerUpEvent>(e => _handle.ReleasePointer(e.pointerId));
            _handle.RegisterCallback<PointerCaptureOutEvent>(_ => EditorPrefs.SetFloat(HeightPrefKey, style.height.value.value));
            _handle.RegisterCallback<PointerEnterEvent>(_ => _handle.style.backgroundColor = new Color(1f, 1f, 1f, 0.15f));
            _handle.RegisterCallback<PointerLeaveEvent>(_ => _handle.style.backgroundColor = StyleKeyword.Null);
            Add(_handle);

            _tabs.style.flexDirection = FlexDirection.Row;
            _tabs.style.flexShrink = 0f;
            _tabs.style.paddingLeft = 8f;
            _tabs.style.borderBottomWidth = 1f;
            _tabs.style.borderBottomColor = new Color(0f, 0f, 0f, 0.4f);
            Add(_tabs);

            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                _resizedWith = parent;
                _resizedWith?.RegisterCallback<GeometryChangedEvent>(OnParentResized);
            });
            RegisterCallback<DetachFromPanelEvent>(_ => _resizedWith?.UnregisterCallback<GeometryChangedEvent>(OnParentResized));
        }

        /// <summary>Whether <paramref name="content"/> is in the dock, in front or behind another tab.</summary>
        public bool Holds(VisualElement content) => IndexOfPanel(content) >= 0;

        /// <summary>Puts <paramref name="content"/> in front, adding it first when the dock doesn't have it.</summary>
        public void Show(VisualElement content, string title)
        {
            if (!Holds(content))
            {
                var tab = new Button(() => BringToFront(content)) { text = title };
                tab.style.backgroundColor = new Color(0f, 0f, 0f, 0f);
                tab.style.borderTopWidth = tab.style.borderLeftWidth = tab.style.borderRightWidth = 0f;
                tab.style.borderBottomWidth = 2f;
                tab.style.marginLeft = 0f;
                tab.style.marginRight = 8f;
                _tabs.Add(tab);
                _panels.Add((content, tab));
                content.style.flexGrow = 1f;
                content.style.flexShrink = 1f;
                content.style.minHeight = 0f;
                Add(content);
            }
            BringToFront(content);
        }

        /// <summary>Removes <paramref name="content"/>; the last of the others comes to the front if it was there.</summary>
        public void Hide(VisualElement content)
        {
            int index = IndexOfPanel(content);
            if (index < 0) return;
            _panels[index].tab.RemoveFromHierarchy();
            content.RemoveFromHierarchy();
            _panels.RemoveAt(index);
            BringToFront(_panels.Count == 0 ? null : Front == content ? _panels[_panels.Count - 1].content : Front);
        }

        private void BringToFront(VisualElement content)
        {
            Front = content;
            style.display = _panels.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _tabs.style.display = _panels.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var (panel, tab) in _panels)
            {
                bool front = panel == content;
                panel.style.display = front ? DisplayStyle.Flex : DisplayStyle.None;
                tab.style.opacity = front ? 1f : 0.6f;
                tab.style.unityFontStyleAndWeight = front ? FontStyle.Bold : FontStyle.Normal;
                tab.style.borderBottomColor = front ? new Color(0.24f, 0.82f, 0.77f) : new Color(0f, 0f, 0f, 0f);
            }
        }

        private int IndexOfPanel(VisualElement content)
        {
            for (int i = 0; i < _panels.Count; i++)
                if (_panels[i].content == content) return i;
            return -1;
        }

        // ── Height ───────────────────────────────────────────────────────────────

        private void OnDragStart(PointerDownEvent e)
        {
            if (e.button != 0) return;
            _dragStartY = e.position.y;
            _dragStartHeight = resolvedStyle.height;
            _handle.CapturePointer(e.pointerId);
            e.StopPropagation();
        }

        private void OnDrag(PointerMoveEvent e)
        {
            if (_handle.HasPointerCapture(e.pointerId)) SetHeight(_dragStartHeight + _dragStartY - e.position.y);
        }

        private void SetHeight(float height)
            => style.height = ClampHeight(height, parent != null ? parent.resolvedStyle.height : float.NaN);

        /// <summary>A small window keeps part of its canvas, whatever height was chosen in a larger one.</summary>
        internal static float ClampHeight(float height, float available)
        {
            if (!float.IsNaN(available) && available > 0f) height = Mathf.Min(height, available - MinCanvasHeight);
            return Mathf.Max(height, MinHeight);
        }

        private void OnParentResized(GeometryChangedEvent e)
        {
            if (!Mathf.Approximately(e.oldRect.height, e.newRect.height)) SetHeight(EditorPrefs.GetFloat(HeightPrefKey, DefaultHeight));
        }
    }
}
