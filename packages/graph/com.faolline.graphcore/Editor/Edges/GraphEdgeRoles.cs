using System.Collections.Generic;

namespace Faolline.GraphCore.Editor
{
    /// <summary>How an edge reads on the canvas, from the graph's structure.</summary>
    public enum EdgeRole
    {
        /// <summary>A plain link.</summary>
        Plain,
        /// <summary>
        /// Leaves a Choice branch that has a condition (dashed amber; no chip — the port already reads "if …").
        /// </summary>
        GuardedChoice,
        /// <summary>
        /// Leaves the branch without condition of a router whose other branches have one: taken when none of them
        /// passes ("else" chip).
        /// </summary>
        Default,
        /// <summary>Goes back in the flow, closing a loop (dashed). Only that edge, not the whole cycle.</summary>
        Loop
    }

    /// <summary>How an edge reads during a live run.</summary>
    public enum EdgeRunState
    {
        /// <summary>No run, or not on the run's path.</summary>
        None,
        /// <summary>The run went through it (dotted turquoise).</summary>
        Traversed,
        /// <summary>It leads into the node running / waiting right now (dotted turquoise, moving).</summary>
        Live
    }

    /// <summary>Structural and live-run roles of a graph's edges, computed from the data alone.</summary>
    public static class GraphEdgeRoles
    {
        /// <summary>
        /// The role of every edge of <paramref name="graph"/>, by edge id: a branch with a condition wins over a loop
        /// (a guarded loop reads as its condition); the unconditional branch of a router with conditional branches
        /// is its default ("else").
        /// </summary>
        public static Dictionary<string, EdgeRole> Compute(BaseGraph graph)
        {
            var roles = new Dictionary<string, EdgeRole>();
            if (graph == null || graph.Edges == null) return roles;

            // Choice branches, as outlets (choice node id + choice id = the port name).
            var guardedChoices = new HashSet<string>();
            var routerDefaults = new HashSet<string>();
            if (graph.Nodes != null)
                foreach (var node in graph.Nodes)
                {
                    if (!(node is ChoiceNodeData choiceNode) || choiceNode.Choices == null) continue;
                    bool anyGuarded = false;
                    foreach (var choice in choiceNode.Choices)
                        if (choice != null && choice.Condition != null && !string.IsNullOrEmpty(choice.Id))
                        {
                            guardedChoices.Add(Outlet(choiceNode.Id, choice.Id));
                            anyGuarded = true;
                        }
                    if (choiceNode.IsRouter && anyGuarded)
                        foreach (var choice in choiceNode.Choices)
                            if (choice != null && choice.Condition == null && !string.IsNullOrEmpty(choice.Id))
                                routerDefaults.Add(Outlet(choiceNode.Id, choice.Id));
                }

            var backEdges = BackEdges(graph);
            foreach (var e in graph.Edges)
            {
                if (e == null || string.IsNullOrEmpty(e.Id)) continue;
                if (guardedChoices.Contains(Outlet(e))) roles[e.Id] = EdgeRole.GuardedChoice;
                else if (routerDefaults.Contains(Outlet(e))) roles[e.Id] = EdgeRole.Default;
                else if (backEdges.Contains(e.Id)) roles[e.Id] = EdgeRole.Loop;
                else roles[e.Id] = EdgeRole.Plain;
            }
            return roles;
        }

        /// <summary>
        /// The edges that go back in the flow: walking the graph depth-first from its entry node (then from any
        /// node not reached yet, in list order), an edge back to a node still being walked closes a loop. Only
        /// that edge is a loop — the forward edges of the cycle stay plain.
        /// </summary>
        public static HashSet<string> BackEdges(BaseGraph graph)
        {
            var back = new HashSet<string>();
            if (graph?.Edges == null || graph.Nodes == null) return back;

            var outgoing = new Dictionary<string, List<BaseEdgeData>>();
            foreach (var e in graph.Edges)
            {
                if (e == null || string.IsNullOrEmpty(e.FromNodeId)) continue;
                if (!outgoing.TryGetValue(e.FromNodeId, out var list)) outgoing[e.FromNodeId] = list = new List<BaseEdgeData>();
                list.Add(e);
            }

            var roots = new List<string>();
            if (!string.IsNullOrEmpty(graph.EntryNodeId)) roots.Add(graph.EntryNodeId);
            foreach (var n in graph.Nodes) if (n != null && !string.IsNullOrEmpty(n.Id)) roots.Add(n.Id);

            var onPath = new HashSet<string>();
            var done = new HashSet<string>();
            foreach (var root in roots)
            {
                if (done.Contains(root) || onPath.Contains(root)) continue;
                // Iterative DFS: (node, index of the next outgoing edge to look at).
                var stack = new Stack<(string node, int next)>();
                stack.Push((root, 0));
                onPath.Add(root);
                while (stack.Count > 0)
                {
                    var (node, next) = stack.Pop();
                    outgoing.TryGetValue(node, out var edges);
                    if (edges == null || next >= edges.Count)
                    {
                        onPath.Remove(node);
                        done.Add(node);
                        continue;
                    }
                    stack.Push((node, next + 1));
                    var edge = edges[next];
                    var to = edge.ToNodeId;
                    if (string.IsNullOrEmpty(to)) continue;
                    if (onPath.Contains(to)) { if (!string.IsNullOrEmpty(edge.Id)) back.Add(edge.Id); continue; }
                    if (done.Contains(to)) continue;
                    onPath.Add(to);
                    stack.Push((to, 0));
                }
            }
            return back;
        }

        private static string Outlet(BaseEdgeData e) => Outlet(e.FromNodeId, e.PortName);

        private static string Outlet(string nodeId, string port) => nodeId + "|" + (port ?? string.Empty);

        /// <summary>
        /// The live-run state of an edge from its endpoints' statuses: Live when the source is done and the target
        /// is the node running or waiting now; Traversed when the source is done and the target was reached.
        /// </summary>
        public static EdgeRunState RunStateFor(GraphRunNodeStatus from, GraphRunNodeStatus to)
        {
            bool sourceDone = from == GraphRunNodeStatus.Visited || from == GraphRunNodeStatus.Active
                           || from == GraphRunNodeStatus.Completed;
            if (!sourceDone) return EdgeRunState.None;
            switch (to)
            {
                case GraphRunNodeStatus.Running:
                case GraphRunNodeStatus.Waiting:
                    return EdgeRunState.Live;
                case GraphRunNodeStatus.Visited:
                case GraphRunNodeStatus.Active:
                case GraphRunNodeStatus.Ended:
                case GraphRunNodeStatus.Completed:
                case GraphRunNodeStatus.Available:
                    return EdgeRunState.Traversed;
                default:
                    return EdgeRunState.None;
            }
        }
    }
}
