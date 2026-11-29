using System.Collections.Generic;

namespace Faolline.GraphCore.Editor
{
    /// <summary>How an edge reads on the canvas, from the graph's structure.</summary>
    public enum EdgeRole
    {
        /// <summary>A plain link.</summary>
        Plain,
        /// <summary>Taken only when its condition passes (dashed amber, "if …" chip).</summary>
        Conditional,
        /// <summary>
        /// Leaves a Choice branch that has a condition (dashed amber; no chip — the port already reads "if …").
        /// </summary>
        GuardedChoice,
        /// <summary>The unconditional sibling of conditional edges: taken when none of them passes ("else" chip).</summary>
        Default,
        /// <summary>Goes back to a node that leads to its source: a loop (dashed).</summary>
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
        /// The role of every edge of <paramref name="graph"/>, by edge id. Conditional wins over Loop (a guarded
        /// loop reads as its condition); Default = no condition while a sibling (same source node and port) has one.
        /// </summary>
        public static Dictionary<string, EdgeRole> Compute(BaseGraph graph)
        {
            var roles = new Dictionary<string, EdgeRole>();
            if (graph == null || graph.Edges == null) return roles;

            var successors = new Dictionary<string, List<string>>();
            var guardedOutlets = new HashSet<string>();
            foreach (var e in graph.Edges)
            {
                if (e == null || string.IsNullOrEmpty(e.FromNodeId)) continue;
                if (!successors.TryGetValue(e.FromNodeId, out var list)) successors[e.FromNodeId] = list = new List<string>();
                if (!string.IsNullOrEmpty(e.ToNodeId)) list.Add(e.ToNodeId);
                if (e.Condition != null) guardedOutlets.Add(Outlet(e));
            }

            // Choice branches with a condition, as outlets (choice node id + choice id = the port name).
            var guardedChoices = new HashSet<string>();
            if (graph.Nodes != null)
                foreach (var node in graph.Nodes)
                    if (node is ChoiceNodeData choiceNode && choiceNode.Choices != null)
                        foreach (var choice in choiceNode.Choices)
                            if (choice != null && choice.Condition != null && !string.IsNullOrEmpty(choice.Id))
                                guardedChoices.Add(choiceNode.Id + "\n" + choice.Id);

            foreach (var e in graph.Edges)
            {
                if (e == null || string.IsNullOrEmpty(e.Id)) continue;
                if (e.Condition != null) roles[e.Id] = EdgeRole.Conditional;
                else if (guardedChoices.Contains(Outlet(e))) roles[e.Id] = EdgeRole.GuardedChoice;
                else if (guardedOutlets.Contains(Outlet(e))) roles[e.Id] = EdgeRole.Default;
                else if (Reaches(successors, e.ToNodeId, e.FromNodeId)) roles[e.Id] = EdgeRole.Loop;
                else roles[e.Id] = EdgeRole.Plain;
            }
            return roles;
        }

        private static string Outlet(BaseEdgeData e) => e.FromNodeId + "\n" + (e.PortName ?? string.Empty);

        /// <summary>True when <paramref name="to"/> can be reached from <paramref name="from"/> (or is it).</summary>
        private static bool Reaches(Dictionary<string, List<string>> successors, string from, string to)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to)) return false;
            if (from == to) return true;
            var seen = new HashSet<string> { from };
            var stack = new Stack<string>();
            stack.Push(from);
            while (stack.Count > 0)
            {
                if (!successors.TryGetValue(stack.Pop(), out var next)) continue;
                foreach (var n in next)
                {
                    if (n == to) return true;
                    if (seen.Add(n)) stack.Push(n);
                }
            }
            return false;
        }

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
