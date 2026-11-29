using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Live-run marks on top of the run border: a status badge at the node's top-right corner (▶ running,
    /// ⏸ waiting with what it waits for, ✓ visited / completed, ⚑ ended, layers for an active sub-graph parent)
    /// and the dimming of nodes the run has not reached.
    /// </summary>
    public abstract partial class BaseNodeView
    {
        private VisualElement _runBadge;
        private GraphIconElement _runBadgeIcon;
        private Label _runReason;

        /// <summary>The status badge (null until a run marks this node).</summary>
        public VisualElement RunBadge => _runBadge;

        /// <summary>The badge's reason text (what a waiting node waits for), or null.</summary>
        public Label RunReason => _runReason;

        /// <summary>True while the node is dimmed as not reached by the shown run.</summary>
        public bool IsRunDimmed => ClassListContains("fg-node--dimmed");

        /// <summary>Dims (or restores) the node: a run is shown on this canvas and has not reached it.</summary>
        public void SetRunDimmed(bool dimmed) => EnableInClassList("fg-node--dimmed", dimmed);

        /// <summary>The badge icon for a status; None when the status shows no badge.</summary>
        public static GraphIcon RunBadgeIcon(GraphRunNodeStatus status)
        {
            switch (status)
            {
                case GraphRunNodeStatus.Running:   return GraphIcon.Play;
                case GraphRunNodeStatus.Waiting:   return GraphIcon.Pause;
                case GraphRunNodeStatus.Active:    return GraphIcon.Layers;
                case GraphRunNodeStatus.Visited:
                case GraphRunNodeStatus.Completed: return GraphIcon.Check;
                case GraphRunNodeStatus.Ended:     return GraphIcon.Flag;
                case GraphRunNodeStatus.Available: return GraphIcon.Target;
                default:                           return GraphIcon.None;   // None, Locked (dimmed instead)
            }
        }

        private void UpdateRunBadge(GraphRunNodeStatus status)
        {
            var icon = RunBadgeIcon(status);
            if (icon == GraphIcon.None)
            {
                if (_runBadge != null) _runBadge.style.display = DisplayStyle.None;
                return;
            }

            if (_runBadge == null)
            {
                _runBadge = new VisualElement { name = "fg-run-badge", pickingMode = PickingMode.Ignore };
                _runBadge.AddToClassList("fg-run-badge");
                _runReason = new Label { name = "fg-run-reason", pickingMode = PickingMode.Ignore };
                _runReason.AddToClassList("fg-run-reason");
                _runBadge.Add(_runReason);
                var dot = new VisualElement { name = "fg-run-dot", pickingMode = PickingMode.Ignore };
                dot.AddToClassList("fg-run-dot");
                _runBadgeIcon = new GraphIconElement(icon, 11f) { Tint = Color.white };
                dot.Add(_runBadgeIcon);
                _runBadge.Add(dot);
                Add(_runBadge);
            }

            _runBadge.style.display = DisplayStyle.Flex;
            _runBadgeIcon.Icon = icon;
            _runBadgeIcon.MarkDirtyRepaint();
            var color = RunCursorColors.For(status);
            _runBadge.Q("fg-run-dot").style.backgroundColor = color;

            var reason = status == GraphRunNodeStatus.Waiting ? WaitReason(NodeData) : null;
            _runReason.text = reason ?? string.Empty;
            _runReason.style.display = string.IsNullOrEmpty(reason) ? DisplayStyle.None : DisplayStyle.Flex;
            _runReason.style.borderTopColor = color;
            _runReason.style.borderRightColor = color;
            _runReason.style.borderBottomColor = color;
            _runReason.style.borderLeftColor = color;
        }

        /// <summary>What a parked node waits for: "awaits X or Y", "waits 2 s", or null.</summary>
        public static string WaitReason(BaseNodeData data)
        {
            if (data == null) return null;
            var signals = AwaitedSignals(data);
            if (signals.Count > 0) return "awaits " + NodeContentText.Truncate(string.Join(" or ", signals), 32);
            if (data.WaitDuration > 0f) return "waits " + NodeContentText.Seconds(data.WaitDuration);
            return null;
        }

        /// <summary>Every signal name the node awaits (single name, SignalDef list, raw names), empty ones skipped.</summary>
        public static List<string> AwaitedSignals(BaseNodeData data)
        {
            var signals = new List<string>();
            if (data == null) return signals;
            if (!string.IsNullOrEmpty(data.AwaitSignalName)) signals.Add(data.AwaitSignalName);
            foreach (var def in data.AwaitSignals)
            {
                if (def == null) continue;
                string name = def;
                if (!string.IsNullOrEmpty(name)) signals.Add(name);
            }
            foreach (var name in data.AwaitSignalNamesExtra)
                if (!string.IsNullOrEmpty(name)) signals.Add(name);
            return signals;
        }
    }
}
