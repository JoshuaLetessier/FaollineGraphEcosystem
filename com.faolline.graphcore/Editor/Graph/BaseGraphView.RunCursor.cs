using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Live-run state map: while the game is playing, paints every node of the displayed graph with the status a
    /// registered <see cref="IGraphRunProbe"/> reports — the live cursor (pulsing), the visited trail, sub-graph
    /// parents, and reactive Locked/Available/Completed — the in-game equivalent of the Animator window's running
    /// highlight. Engine-agnostic: it only reads <see cref="GraphRunMonitor"/>, so any host that registers a
    /// probe (BaseRunner, ReactiveEvaluator, FlowRunner) lights this canvas up for free.
    /// </summary>
    public abstract partial class BaseGraphView
    {
        private BaseNodeView _pulseNodeView;            // the live-cursor node currently being pulsed
        private IVisualElementScheduledItem _pulser;

        // Wired from the constructor. Subscribe only while attached to a panel so a closed/reloaded window does
        // not leak a handler on the static monitor, and run the pulse ticker only then.
        private void InitRunCursor()
        {
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                GraphRunMonitor.Changed += RefreshRunCursor;
                _pulser = schedule.Execute(TickPulse).Every(33);   // ~30 fps border pulse on the active node
                RefreshRunCursor();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                GraphRunMonitor.Changed -= RefreshRunCursor;
                _pulser?.Pause();
                _pulser = null;
            });
        }

        private BaseNodeView _lastFollowed;

        /// <summary>When true (default), the canvas scrolls to the live node of a run whenever it moves off screen.</summary>
        public bool FollowRun { get; set; } = true;

        /// <summary>
        /// Scrolls the canvas (zoom unchanged) so <paramref name="view"/> is centred, when it is not already fully
        /// visible. Returns true when it moved.
        /// </summary>
        public bool RevealNode(BaseNodeView view)
        {
            if (view == null || panel == null || !CanvasGeometry.TryGetRect(view, out var rect)) return false;
            var size = layout.size;
            if (float.IsNaN(size.x) || size.x <= 1f || size.y <= 1f) return false;
            float scale = contentViewContainer.resolvedStyle.scale.value.x;
            if (scale <= 0f) scale = 1f;
            var translate = contentViewContainer.resolvedStyle.translate;
            float w = float.IsNaN(rect.width) ? 200f : rect.width, h = float.IsNaN(rect.height) ? 80f : rect.height;
            // The node's box in canvas pixels.
            var min = new Vector2(rect.x * scale + translate.x, rect.y * scale + translate.y);
            var max = min + new Vector2(w, h) * scale;
            const float margin = 40f;
            if (min.x >= margin && min.y >= margin && max.x <= size.x - margin && max.y <= size.y - margin) return false;
            var centre = new Vector2(rect.x + w * 0.5f, rect.y + h * 0.5f);
            var newTranslate = new Vector3(size.x * 0.5f - centre.x * scale, size.y * 0.5f - centre.y * scale, 0f);
            UpdateViewTransform(newTranslate, new Vector3(scale, scale, 1f));
            return true;
        }

        private void TickPulse()
        {
            foreach (var edge in _liveEdges) edge.AdvanceRunDashes(0.6f);   // the path into the live node moves
            if (_pulseNodeView == null) return;
            float k = Mathf.Sin(Time.realtimeSinceStartup * 5f) * 0.5f + 0.5f;
            _pulseNodeView.PulseRunCursor(k);
        }

        private readonly System.Collections.Generic.List<BaseEdgeView> _liveEdges = new System.Collections.Generic.List<BaseEdgeView>();

        /// <summary>
        /// Paints the run's path from the nodes' current run statuses: when any node of this canvas is part of
        /// the run, the others are dimmed; each edge whose source is done shows the path (dotted turquoise), moving
        /// when it leads into the running / waiting node. With no status anywhere, everything is restored.
        /// </summary>
        public void RefreshRunDecorations()
        {
            bool runShown = false;
            foreach (var view in _nodeViews.Values)
                if (view.RunStatus != GraphRunNodeStatus.None) { runShown = true; break; }

            foreach (var view in _nodeViews.Values)
                view.SetRunDimmed(runShown && (view.RunStatus == GraphRunNodeStatus.None || view.RunStatus == GraphRunNodeStatus.Locked));

            _liveEdges.Clear();
            foreach (var el in edges.ToList())
            {
                if (!(el is BaseEdgeView edge)) continue;
                var state = EdgeRunState.None;
                if (runShown && edge.output?.node is BaseNodeView from && edge.input?.node is BaseNodeView to)
                    state = GraphEdgeRoles.RunStateFor(from.RunStatus, to.RunStatus);
                edge.SetRunState(state);
                if (state == EdgeRunState.Live) _liveEdges.Add(edge);
            }
        }

        /// <summary>
        /// Repaints every node from the probes (status of None clears it), then points the pulse at the live
        /// cursor. No-op visuals outside Play. Cheap (node count is small; fired on user-paced moves).
        /// </summary>
        private void RefreshRunCursor()
        {
            _pulseNodeView = null;

            // A run in Play, or an editor Run that asked to be shown (BaseRunner.ShowInEditor): any probe counts.
            bool playing = _graph != null && GraphRunMonitor.Probes.Count > 0;
            var probes = playing ? GraphRunMonitor.Probes : null;

            foreach (var kv in _nodeViews)
            {
                var status = GraphRunNodeStatus.None;
                if (playing)
                {
                    for (int i = 0; i < probes.Count; i++)
                    {
                        var s = probes[i]?.StatusOf(_graph, kv.Key) ?? GraphRunNodeStatus.None;
                        if (s != GraphRunNodeStatus.None) { status = s; break; }   // first probe running this graph wins
                    }
                }

                if (kv.Value.RunStatus != status)
                    kv.Value.SetRunCursor(status);
            }

            RefreshRunDecorations();
            if (!playing) { _lastFollowed = null; return; }

            // Focus the pulse on the live cursor (top-of-stack) node, if the active graph is the one shown.
            for (int i = 0; i < probes.Count; i++)
            {
                var id = probes[i]?.ActiveNodeId(_graph);
                if (!string.IsNullOrEmpty(id) && _nodeViews.TryGetValue(id, out var view))
                {
                    _pulseNodeView = view;
                    break;
                }
            }

            // Keep the live node in sight as the run moves (only when it changes: the user can pan freely).
            if (FollowRun && _pulseNodeView != null && _pulseNodeView != _lastFollowed)
            {
                _lastFollowed = _pulseNodeView;
                RevealNode(_pulseNodeView);
            }
        }
    }
}
