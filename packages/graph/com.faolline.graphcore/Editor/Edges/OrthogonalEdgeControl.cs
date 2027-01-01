using System.Collections.Generic;
using System.Reflection;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// An <see cref="EdgeControl"/> that draws the edge as a right-angle (orthogonal) polyline through its
    /// data's waypoints instead of the default bezier. It reuses the base control's own endpoint coordinates
    /// (<see cref="EdgeControl.from"/> / <see cref="EdgeControl.to"/>) and merely replaces the tessellated
    /// render points, so coordinate handling, hit-testing, selection, and the connection preview all keep
    /// working. The render-point list has no public accessor, so it is reached by reflection with a graceful
    /// fallback (if Unity renames the internal field, the default bezier is kept — no crash).
    /// </summary>
    public sealed class OrthogonalEdgeControl : EdgeControl
    {
        private static readonly FieldInfo RenderPointsField = FindRenderPointsField();

        private static FieldInfo FindRenderPointsField()
        {
            var t = typeof(EdgeControl);
            var byName = t.GetField("m_RenderPoints", BindingFlags.NonPublic | BindingFlags.Instance);
            if (byName != null && byName.FieldType == typeof(List<Vector2>)) return byName;
            // Fallback: the (single) List<Vector2> instance field on EdgeControl, whatever its name.
            foreach (var f in t.GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
                if (f.FieldType == typeof(List<Vector2>)) return f;
            return null;
        }

        private static readonly FieldInfo RenderPointsDirtyField =
            typeof(EdgeControl).GetField("m_RenderPointsDirty", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ControlPointsDirtyField =
            typeof(EdgeControl).GetField("m_ControlPointsDirty", BindingFlags.NonPublic | BindingFlags.Instance);

        // VisualElement.layout has no public setter from this assembly (it is set internally), but EdgeControl
        // assigns it for its manual layout — reach that non-public setter by reflection to extend the pick bbox.
        private static readonly MethodInfo LayoutSetter =
            typeof(VisualElement).GetProperty("layout", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                ?.GetSetMethod(true);

        /// <summary>The edge data carrying optional waypoints (set by the owning view). May be null (preview).</summary>
        public BaseEdgeData EdgeData { get; set; }

        // ── Dashed / dotted overlay (conditional, loop, run path) ───────────────

        /// <summary>When true the line is drawn as dashes of <see cref="DashColor"/> over the (hidden) solid line.</summary>
        public bool Dashed { get; private set; }

        public Color DashColor { get; private set; }
        public float DashLength { get; private set; } = 6f;
        public float GapLength { get; private set; } = 4f;

        /// <summary>Shifts the pattern along the line; advancing it makes the dashes move (the live run path).</summary>
        public float DashOffset { get; set; }

        /// <summary>
        /// The routed line in this control's local space (recomputed first when stale: the control is hidden
        /// while its edge shows dashes, so its own draw may not refresh them). Null when unavailable.
        /// </summary>
        public IReadOnlyList<Vector2> RenderPoints
        {
            get
            {
                if (RenderPointsField == null) return null;
                if (RenderPointsDirtyField != null && RenderPointsDirtyField.GetValue(this) is bool dirty && dirty)
                    UpdateRenderPoints();
                return RenderPointsField.GetValue(this) as List<Vector2>;
            }
        }

        /// <summary>Sets the dash state read by the edge's dash layer (the solid line is hidden while dashed).</summary>
        public void SetDashes(bool dashed, Color color, float dash = 6f, float gap = 4f)
        {
            if (Dashed == dashed && DashColor == color && Mathf.Approximately(DashLength, dash) && Mathf.Approximately(GapLength, gap))
                return;
            Dashed = dashed;
            DashColor = color;
            DashLength = Mathf.Max(0.5f, dash);
            GapLength = Mathf.Max(0.5f, gap);
            MarkDirtyRepaint();
        }

        /// <summary>
        /// The dashes along the polyline <paramref name="points"/>: <paramref name="dash"/> drawn, then
        /// <paramref name="gap"/> skipped, repeated across corners; <paramref name="offset"/> moves the pattern
        /// forward along the line.
        /// </summary>
        public static List<(Vector2 from, Vector2 to)> DashSegments(IReadOnlyList<Vector2> points, float dash, float gap, float offset = 0f)
        {
            var result = new List<(Vector2, Vector2)>();
            if (points == null || points.Count < 2 || dash <= 0f || gap < 0f) return result;
            float period = dash + gap;
            // Position inside the period at the start of the line: moving the pattern forward by `offset`
            // means starting `offset` earlier in it.
            float cycle = ((-offset % period) + period) % period;
            for (int i = 0; i < points.Count - 1; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                float len = Vector2.Distance(a, b);
                if (len < 1e-4f) continue;
                var dir = (b - a) / len;
                float t = 0f;
                while (t < len - 1e-4f)
                {
                    bool inDash = cycle < dash;
                    float step = Mathf.Min((inDash ? dash : period) - cycle, len - t);
                    if (inDash) result.Add((a + dir * t, a + dir * (t + step)));
                    t += step;
                    cycle += step;
                    if (cycle >= period - 1e-4f) cycle = 0f;
                }
            }
            return result;
        }

        /// <summary>
        /// Recomputes the render points AND the pickable bbox after a waypoint change (the endpoints are
        /// unchanged, so the base would otherwise keep the cached points and the old, too-small bbox — leaving
        /// the bent edge invisible-to-clicks).
        /// </summary>
        public void ForceRerender()
        {
            ControlPointsDirtyField?.SetValue(this, true);   // so UpdateLayout actually recomputes (it guards on this)
            RenderPointsDirtyField?.SetValue(this, true);     // so the next draw re-runs UpdateRenderPoints
            UpdateLayout();                                   // recompute control points + layout + pick bbox now
            MarkDirtyRepaint();
        }

        public override void UpdateLayout()
        {
            base.UpdateLayout();   // refreshes the default layout, but ONLY when the endpoints changed

            // Recompute the pickable bbox FRESH from the endpoints + waypoints (not from the current layout,
            // which would only ever grow). base.UpdateLayout doesn't run on a waypoint edit, so ForceRerender
            // calls this directly to keep a bent edge selectable. ContainsPoint first gates on this bbox.
            if (LayoutSetter == null) return;
            var parentEl = parent;
            if (parentEl == null) return;

            // From the routed line itself (waypoints and detours around nodes included), so every part of it
            // is clickable and the edge's dash layer covers it.
            var min = Vector2.Min(from, to);
            var max = Vector2.Max(from, to);
            foreach (var p in ComputeRoute(parentEl, GetFirstAncestorOfType<GraphView>()))
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            float pad = edgeWidth + 6f;
            LayoutSetter.Invoke(this, new object[]
            {
                new Rect(min.x - pad, min.y - pad, (max.x - min.x) + 2f * pad, (max.y - min.y) + 2f * pad)
            });
        }

        // Every node box (in the control's parent space) except this edge's source/target nodes — the obstacles
        // the router weaves around. Returns null when there is nothing to avoid (fast path keeps simple elbows).
        // The source/target node boxes come out separately (endpointNodes): the router avoids them only between
        // the port stubs, so a line going back to a node behind it goes around that node instead of through it.
        private List<Rect> CollectObstacles(GraphView graphView, VisualElement parentEl, out List<Rect> endpointNodes)
        {
            endpointNodes = null;
            if (graphView == null) return null;

            var edge = GetFirstAncestorOfType<Edge>();
            var srcNode = edge?.output?.node;
            var dstNode = edge?.input?.node;

            List<Rect> obstacles = null;
            List<Rect> endpoints = null;
            graphView.nodes.ForEach(node =>
            {
                var size = node.layout.size;
                if (float.IsNaN(size.x) || float.IsNaN(size.y) || size.x <= 0f || size.y <= 0f) return;
                if (node.resolvedStyle.display == DisplayStyle.None) return;   // hidden in a collapsed group

                var tl = node.ChangeCoordinatesTo(parentEl, Vector2.zero);
                var br = node.ChangeCoordinatesTo(parentEl, size);
                var rect = Rect.MinMaxRect(Mathf.Min(tl.x, br.x), Mathf.Min(tl.y, br.y),
                                           Mathf.Max(tl.x, br.x), Mathf.Max(tl.y, br.y));
                if (node == srcNode || node == dstNode) (endpoints ??= new List<Rect>()).Add(rect);
                else (obstacles ??= new List<Rect>()).Add(rect);
            });
            endpointNodes = endpoints;
            return obstacles;
        }

        protected override void UpdateRenderPoints()
        {
            base.UpdateRenderPoints();   // computes the default render points + clears the dirty flag

            if (RenderPointsField == null) return;                       // internal field renamed → keep default
            if (!(RenderPointsField.GetValue(this) is List<Vector2> points)) return;
            var parentEl = parent;
            if (parentEl == null) return;

            var routed = ComputeRoute(parentEl, GetFirstAncestorOfType<GraphView>());

            // Render points live in the EdgeControl's LOCAL space — convert parent → this, exactly as the base
            // does for its control points (EdgeControl.UpdateRenderPoints: parent.ChangeCoordinatesTo(this, cp)).
            points.Clear();
            foreach (var p in routed)
                points.Add(parentEl.ChangeCoordinatesTo(this, p));
        }

        /// <summary>The routed line in the control's PARENT space (where EdgeControl.from/to live).</summary>
        private List<Vector2> ComputeRoute(VisualElement parentEl, GraphView graphView)
        {
            // Waypoints are stored in graph/content space → convert into that same parent space.
            List<Vector2> waypointsInParent = null;
            var wps = EdgeData?.Waypoints;
            if (wps != null && wps.Count > 0 && graphView?.contentViewContainer != null)
            {
                var content = graphView.contentViewContainer;
                waypointsInParent = new List<Vector2>(wps.Count);
                foreach (var wp in wps)
                    waypointsInParent.Add(content.ChangeCoordinatesTo(parentEl, wp));
            }

            // Obstacles: every other node's box in parent space, EXCLUDING this edge's own endpoint nodes (the
            // line legitimately touches them). The router routes around these instead of passing under them.
            var obstacles = CollectObstacles(graphView, parentEl, out var endpointNodes);

            // Leave/enter the ports head-on per their orientation (right for horizontal, down for vertical).
            Vector2 fromDir = outputOrientation == Orientation.Horizontal ? Vector2.right : Vector2.up;
            Vector2 toDir   = inputOrientation  == Orientation.Horizontal ? Vector2.right : Vector2.up;
            return OrthogonalEdgeRouter.RouteAvoiding(from, to, waypointsInParent, fromDir, toDir, obstacles,
                endpointNodes: endpointNodes);
        }
    }
}
