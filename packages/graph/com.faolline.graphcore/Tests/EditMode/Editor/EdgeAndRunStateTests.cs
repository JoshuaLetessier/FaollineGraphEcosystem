using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphCore.Tests
{
    /// <summary>
    /// Graph editor art direction, phase 3: edge roles (conditional dashed amber + "if" chip, "else" default
    /// branch, dashed loop), the dash pattern, and the live-run marks (status badge, wait reason, dimmed
    /// unreached nodes, dotted run path moving into the live node).
    /// </summary>
    [TestFixture]
    public class EdgeAndRunStateTests
    {
        private sealed class GoldCondition : BaseCondition
        {
            public override bool Evaluate(BaseContext context) => true;
            public override string ToString() => "gold ≥ 10";
        }

        private sealed class TestNodeData : BaseNodeData { }

        private sealed class PortNodeView : BaseNodeView
        {
            public PortNodeView(BaseNodeData data) { title = "N"; Initialize(data); }

            protected override void OnBuildView()
            {
                var inPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
                inPort.portName = "in";
                inputContainer.Add(inPort);
                var names = new List<string>();
                if (NodeData is ChoiceNodeData choice) foreach (var c in choice.Choices) names.Add(c.Id);
                else names.Add("");   // FindPort matches the first port for an empty PortName
                foreach (var name in names)
                {
                    var outPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
                    outPort.portName = name;
                    outputContainer.Add(outPort);
                }
            }
        }

        private sealed class TestEdgeView : BaseEdgeView
        {
            public TestEdgeView(BaseEdgeData data) { Initialize(data); }
        }

        private sealed class TestGraphView : BaseGraphView
        {
            protected override BaseNodeView CreateNodeView(BaseNodeData node) => new PortNodeView(node);
            protected override BaseEdgeView CreateEdgeView(BaseEdgeData edge) => new TestEdgeView(edge);
            public BaseNodeView Node(string id) => nodes.ToList().OfType<BaseNodeView>().First(n => n.NodeData.Id == id);
            public BaseEdgeView Edge(string id) => edges.ToList().OfType<BaseEdgeView>().First(e => e.EdgeData.Id == id);
        }

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private BaseCondition Gold()
        {
            var c = ScriptableObject.CreateInstance<GoldCondition>();
            _created.Add(c);
            return c;
        }

        private BaseGraph Graph(params string[] nodeIds)
        {
            var g = ScriptableObject.CreateInstance<BaseGraph>();
            _created.Add(g);
            foreach (var id in nodeIds) g.AddNode(new TestNodeData { Id = id, NodeType = "test/run" });
            return g;
        }

        private static BaseEdgeData Link(BaseGraph g, string id, string from, string to, string port = "")
        {
            var e = new BaseEdgeData { Id = id, FromNodeId = from, ToNodeId = to, PortName = port };
            g.AddEdge(e);
            return e;
        }

        // A router "r" with a gated branch "gold" first and the default "else" last.
        private ChoiceNodeData Router(BaseGraph g, string id = "r")
        {
            var r = new ChoiceNodeData { Id = id, NodeType = ChoiceNodeData.NodeTypeId, IsRouter = true };
            r.Choices.Add(new BaseChoice { Id = "gold", Title = "Rich", Condition = Gold() });
            r.Choices.Add(new BaseChoice { Id = "else", Title = "Poor" });
            g.AddNode(r);
            return r;
        }

        // ── Roles from the structure ─────────────────────────────────────────

        [Test]
        public void Roles_RouterBranchesDefaultLoopPlain()
        {
            var g = Graph("b", "c", "d");
            Router(g);
            Link(g, "r-b", "r", "b", "gold");  // gated branch
            Link(g, "r-c", "r", "c", "else");  // the router's unconditional branch ⇒ else
            Link(g, "c-d", "c", "d");
            Link(g, "d-c", "d", "c");          // back to c ⇒ loop
            Link(g, "b-b", "b", "b");          // self loop

            var roles = GraphEdgeRoles.Compute(g);
            Assert.AreEqual(EdgeRole.GuardedChoice, roles["r-b"]);
            Assert.AreEqual(EdgeRole.Default, roles["r-c"]);
            Assert.AreEqual(EdgeRole.Plain, roles["c-d"], "the forward edge of the cycle stays plain");
            Assert.AreEqual(EdgeRole.Loop, roles["d-c"], "only the edge going back closes the loop");
            Assert.AreEqual(EdgeRole.Loop, roles["b-b"]);
        }

        [Test]
        public void BackEdges_FromTheEntryNode_OnlyTheEdgeGoingBack()
        {
            // Listed out of flow order on purpose: the walk starts at the entry node, not at the first node.
            var g = Graph("c", "b", "a");
            g.EntryNodeId = "a";
            Link(g, "a-b", "a", "b");
            Link(g, "b-c", "b", "c");
            Link(g, "c-a", "c", "a");
            Link(g, "c-b", "c", "b");
            CollectionAssert.AreEquivalent(new[] { "c-a", "c-b" }, GraphEdgeRoles.BackEdges(g));
        }

        [Test]
        public void Router_BackEdge_GoesAroundItsTargetNode_NotThroughIt()
        {
            // SampleCompleteGraph: a Choice's last branch going back to the Statement before it.
            var choice = new Rect(930, 0, 220, 126);
            var target = new Rect(620, 0, 202, 145);
            var from = new Vector2(1134, 102);
            var to = new Vector2(636, 54);

            var old = OrthogonalEdgeRouter.RouteAvoiding(from, to, null, Vector2.right, Vector2.right, new List<Rect>());
            Assert.IsTrue(CrossesInterior(old, target), "without the endpoint boxes the line cuts through its target");

            var routed = OrthogonalEdgeRouter.RouteAvoiding(from, to, null, Vector2.right, Vector2.right, new List<Rect>(),
                endpointNodes: new[] { choice, target });
            Assert.IsFalse(CrossesInterior(routed.Skip(1).Take(routed.Count - 2).ToList(), target),
                "between the port stubs the line keeps out of its own target node");
            Assert.IsFalse(CrossesInterior(routed.Skip(1).Take(routed.Count - 2).ToList(), choice), "and out of its source node");
            Assert.AreEqual(from, routed[0]);
            Assert.AreEqual(to, routed[routed.Count - 1]);
        }

        // True when a segment of the polyline passes through the inside of the rect (shrunk by 2 px).
        private static bool CrossesInterior(IReadOnlyList<Vector2> pts, Rect r)
        {
            var inner = Rect.MinMaxRect(r.xMin + 2, r.yMin + 2, r.xMax - 2, r.yMax - 2);
            for (int i = 0; i < pts.Count - 1; i++)
                for (int k = 0; k <= 20; k++)
                    if (inner.Contains(Vector2.Lerp(pts[i], pts[i + 1], k / 20f))) return true;
            return false;
        }

        [Test]
        public void Roles_EdgeFromAConditionalChoiceBranch_IsGuarded_OthersPlain()
        {
            var g = Graph("x", "y");
            var choice = new ChoiceNodeData { Id = "c", NodeType = ChoiceNodeData.NodeTypeId };
            choice.Choices.Add(new BaseChoice { Id = "left", Title = "Left", Condition = Gold() });
            choice.Choices.Add(new BaseChoice { Id = "right", Title = "Right" });
            g.AddNode(choice);
            g.AddEdge(new BaseEdgeData { Id = "c-x", FromNodeId = "c", ToNodeId = "x", PortName = "left" });
            g.AddEdge(new BaseEdgeData { Id = "c-y", FromNodeId = "c", ToNodeId = "y", PortName = "right" });

            var roles = GraphEdgeRoles.Compute(g);
            Assert.AreEqual(EdgeRole.GuardedChoice, roles["c-x"]);
            Assert.AreEqual(EdgeRole.Plain, roles["c-y"], "an unconditional choice is always offered: not an else");
        }

        [Test]
        public void GuardedChoiceEdge_DashedAmber_WithoutChip()
        {
            var g = Graph("a", "b");
            Link(g, "a-b", "a", "b");
            var view = new TestGraphView();
            view.LoadGraph(g);
            var edge = view.Edge("a-b");

            edge.SetRole(EdgeRole.GuardedChoice);
            Assert.IsTrue(edge.ShowsDashes);
            Assert.AreEqual(new Color32(0xe0, 0xa4, 0x3c, 0xff), (Color32)edge.Control.DashColor);
            Assert.IsNull(edge.Chip, "the choice's port already reads \"if …\"");
        }

        [Test]
        public void Roles_AcyclicUnguarded_ArePlain_AndNullGraphIsEmpty()
        {
            var g = Graph("a", "b", "c");
            Link(g, "a-b", "a", "b");
            Link(g, "a-c", "a", "c");
            Link(g, "b-c", "b", "c");
            var roles = GraphEdgeRoles.Compute(g);
            Assert.IsTrue(roles.Values.All(r => r == EdgeRole.Plain));
            Assert.IsEmpty(GraphEdgeRoles.Compute(null));
        }

        [TestCase(GraphRunNodeStatus.Visited, GraphRunNodeStatus.Running, EdgeRunState.Live)]
        [TestCase(GraphRunNodeStatus.Visited, GraphRunNodeStatus.Waiting, EdgeRunState.Live)]
        [TestCase(GraphRunNodeStatus.Visited, GraphRunNodeStatus.Visited, EdgeRunState.Traversed)]
        [TestCase(GraphRunNodeStatus.Visited, GraphRunNodeStatus.Ended, EdgeRunState.Traversed)]
        [TestCase(GraphRunNodeStatus.Completed, GraphRunNodeStatus.Available, EdgeRunState.Traversed)]
        [TestCase(GraphRunNodeStatus.Visited, GraphRunNodeStatus.None, EdgeRunState.None)]
        [TestCase(GraphRunNodeStatus.Running, GraphRunNodeStatus.None, EdgeRunState.None)]
        [TestCase(GraphRunNodeStatus.Available, GraphRunNodeStatus.Locked, EdgeRunState.None)]
        [TestCase(GraphRunNodeStatus.None, GraphRunNodeStatus.None, EdgeRunState.None)]
        public void RunStateFor_FollowsThePath(GraphRunNodeStatus from, GraphRunNodeStatus to, EdgeRunState expected)
            => Assert.AreEqual(expected, GraphEdgeRoles.RunStateFor(from, to));

        // ── Dash pattern ─────────────────────────────────────────────────────

        [Test]
        public void DashSegments_RepeatAlongTheLine_AndAcrossCorners()
        {
            var straight = OrthogonalEdgeControl.DashSegments(new[] { Vector2.zero, new Vector2(20, 0) }, 6f, 4f);
            Assert.AreEqual(2, straight.Count);   // [0,6] [10,16]
            Assert.AreEqual(new Vector2(10, 0), straight[1].from);
            Assert.AreEqual(new Vector2(16, 0), straight[1].to);

            // A dash that reaches a corner continues on the next segment: [0,4] then [4,6] turned down.
            var corner = OrthogonalEdgeControl.DashSegments(new[] { Vector2.zero, new Vector2(4, 0), new Vector2(4, 10) }, 6f, 4f);
            Assert.AreEqual(new Vector2(4, 0), corner[1].from);
            Assert.AreEqual(new Vector2(4, 2), corner[1].to);

            var shifted = OrthogonalEdgeControl.DashSegments(new[] { Vector2.zero, new Vector2(20, 0) }, 6f, 4f, offset: 2f);
            Assert.AreEqual(new Vector2(2, 0), shifted[0].from, "an offset of 2 moves the pattern forward: [0,6] becomes [2,8]");
            Assert.AreEqual(new Vector2(8, 0), shifted[0].to);
        }

        // ── Edge views ───────────────────────────────────────────────────────

        [Test]
        public void RouterBranch_DashedAmber_ElseChipOnTheDefault_LoopDashed_PlainSolid()
        {
            var g = Graph("b", "c", "d");
            Router(g);
            Link(g, "r-b", "r", "b", "gold");
            Link(g, "r-c", "r", "c", "else");
            Link(g, "c-d", "c", "d");
            Link(g, "d-c", "d", "c");
            var g2 = Graph("x", "y");
            Link(g2, "x-y", "x", "y");
            var view = new TestGraphView();
            view.LoadGraph(g);

            var gated = view.Edge("r-b");
            Assert.AreEqual(EdgeRole.GuardedChoice, gated.Role);
            Assert.IsTrue(gated.Control.Dashed);
            Assert.IsNull(gated.Chip, "the branch's port already reads \"if …\"");
            Assert.IsTrue(gated.ShowsDashes, "the dash layer draws the line");
            Assert.AreEqual(0f, gated.edgeControl.style.opacity.value, "the solid line is hidden under the dashes");

            Assert.AreEqual("else", view.Edge("r-c").Chip?.text);
            Assert.IsFalse(view.Edge("r-c").Control.Dashed);

            Assert.IsTrue(view.Edge("d-c").Control.Dashed, "the edge going back is dashed");
            Assert.IsTrue(view.Edge("d-c").ShowsDashes);
            Assert.IsFalse(view.Edge("c-d").ShowsDashes, "the forward edge of the loop stays solid");
            Assert.IsNull(view.Edge("d-c").Chip);

            view.LoadGraph(g2);
            var plain = view.Edge("x-y");
            Assert.AreEqual(EdgeRole.Plain, plain.Role);
            Assert.IsFalse(plain.Control.Dashed);
            Assert.IsNull(plain.Chip);
            Assert.IsFalse(plain.ShowsDashes);
            Assert.AreEqual(StyleKeyword.Null, plain.edgeControl.style.opacity.keyword, "a plain edge keeps its solid line");
        }

        [Test]
        public void RemovingTheBranchCondition_TurnsTheRouterEdgesBackToPlain()
        {
            var g = Graph("b", "c");
            var router = Router(g);
            Link(g, "r-b", "r", "b", "gold");
            Link(g, "r-c", "r", "c", "else");
            var view = new TestGraphView();
            view.LoadGraph(g);
            Assert.IsTrue(view.Edge("r-b").ShowsDashes);
            Assert.IsNotNull(view.Edge("r-c").Chip);

            router.Choices[0].Condition = null;
            view.RefreshNodeColors();   // what an inspector edit runs
            Assert.AreEqual(EdgeRole.Plain, view.Edge("r-b").Role);
            Assert.IsFalse(view.Edge("r-b").ShowsDashes);
            Assert.AreEqual(StyleKeyword.Null, view.Edge("r-b").edgeControl.style.opacity.keyword, "the solid line comes back");
            Assert.IsNull(view.Edge("r-c").Chip, "no conditional branch left: no else");
        }

        [Test]
        public void SelectedDashedEdge_ShowsItsSolidSelectionLine()
        {
            var g = Graph("b", "c");
            Router(g);
            Link(g, "r-b", "r", "b", "gold");
            Link(g, "r-c", "r", "c", "else");
            var view = new TestGraphView();
            view.LoadGraph(g);
            var edge = view.Edge("r-b");

            edge.OnSelected();
            Assert.IsFalse(edge.ShowsDashes);
            Assert.AreEqual(StyleKeyword.Null, edge.edgeControl.style.opacity.keyword);

            edge.OnUnselected();
            Assert.IsTrue(edge.ShowsDashes);
        }

        // ── Live run marks ───────────────────────────────────────────────────

        [Test]
        public void RunPath_DimsUnreached_DotsTheTraversedPath_LiveEdgeMoves()
        {
            var g = Graph("a", "b", "c", "d");
            Link(g, "a-b", "a", "b");
            Link(g, "b-c", "b", "c");
            Link(g, "b-d", "b", "d");
            var view = new TestGraphView();
            view.LoadGraph(g);

            view.Node("a").SetRunCursor(GraphRunNodeStatus.Visited);
            view.Node("b").SetRunCursor(GraphRunNodeStatus.Visited);
            view.Node("c").SetRunCursor(GraphRunNodeStatus.Running);
            view.RefreshRunDecorations();

            Assert.AreEqual(EdgeRunState.Traversed, view.Edge("a-b").RunState);
            Assert.AreEqual(EdgeRunState.Live, view.Edge("b-c").RunState);
            Assert.AreEqual(EdgeRunState.None, view.Edge("b-d").RunState);
            Assert.IsTrue(view.Edge("a-b").Control.Dashed);
            Assert.IsFalse(view.Edge("b-d").Control.Dashed);
            Assert.IsTrue(view.Node("d").IsRunDimmed, "the run never reached d");
            Assert.IsFalse(view.Node("c").IsRunDimmed);

            float before = view.Edge("b-c").Control.DashOffset;
            view.Edge("b-c").AdvanceRunDashes(0.6f);
            Assert.Greater(view.Edge("b-c").Control.DashOffset, before, "the live edge's dashes move");
            float still = view.Edge("a-b").Control.DashOffset;
            view.Edge("a-b").AdvanceRunDashes(0.6f);
            Assert.AreEqual(still, view.Edge("a-b").Control.DashOffset, "a traversed edge stays still");

            foreach (var id in new[] { "a", "b", "c" }) view.Node(id).SetRunCursor(GraphRunNodeStatus.None);
            view.RefreshRunDecorations();
            Assert.IsFalse(view.Node("d").IsRunDimmed, "no run shown: nothing dimmed");
            Assert.AreEqual(EdgeRunState.None, view.Edge("a-b").RunState);
            Assert.IsFalse(view.Edge("a-b").Control.Dashed);
        }

        [Test]
        public void StatusBadge_IconPerStatus_WaitReason_HiddenWhenCleared()
        {
            var data = new TestNodeData { Id = "n", NodeType = "test/run", AwaitSignalName = "DoorOpened" };
            var view = new PortNodeView(data);
            Assert.IsNull(view.RunBadge, "no badge before a run marks the node");

            view.SetRunCursor(GraphRunNodeStatus.Waiting);
            Assert.AreEqual(DisplayStyle.Flex, view.RunBadge.style.display.value);
            Assert.AreEqual(GraphIcon.Pause, view.RunBadge.Q<GraphIconElement>().Icon);
            Assert.AreEqual("awaits DoorOpened", view.RunReason.text);

            view.SetRunCursor(GraphRunNodeStatus.Visited);
            Assert.AreEqual(GraphIcon.Check, view.RunBadge.Q<GraphIconElement>().Icon);
            Assert.AreEqual(DisplayStyle.None, view.RunReason.style.display.value, "only a waiting node says why");

            view.SetRunCursor(GraphRunNodeStatus.None);
            Assert.AreEqual(DisplayStyle.None, view.RunBadge.style.display.value);
        }

        [TestCase(GraphRunNodeStatus.Running, GraphIcon.Play)]
        [TestCase(GraphRunNodeStatus.Ended, GraphIcon.Flag)]
        [TestCase(GraphRunNodeStatus.Completed, GraphIcon.Check)]
        [TestCase(GraphRunNodeStatus.Active, GraphIcon.Layers)]
        [TestCase(GraphRunNodeStatus.Locked, GraphIcon.None)]
        [TestCase(GraphRunNodeStatus.None, GraphIcon.None)]
        public void RunBadgeIcon_PerStatus(GraphRunNodeStatus status, GraphIcon expected)
            => Assert.AreEqual(expected, BaseNodeView.RunBadgeIcon(status));

        [Test]
        public void WaitReason_SignalsThenDuration()
        {
            Assert.AreEqual("waits 2 s", BaseNodeView.WaitReason(new TestNodeData { WaitDuration = 2f }));
            var multi = new TestNodeData { AwaitSignalName = "A" };
            multi.AwaitSignalNamesExtra.Add("B");
            Assert.AreEqual("awaits A or B", BaseNodeView.WaitReason(multi));
            Assert.IsNull(BaseNodeView.WaitReason(new TestNodeData()));
        }
    }
}
