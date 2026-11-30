using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphCore.Tests
{
    [TestFixture]
    public class GraphValidatorTests
    {
        private BaseGraph _graph;
        private readonly System.Collections.Generic.List<Object> _tracked = new System.Collections.Generic.List<Object>();

        [TearDown]
        public void TearDown()
        {
            if (_graph != null) Object.DestroyImmediate(_graph);
            foreach (var o in _tracked) if (o != null) Object.DestroyImmediate(o);
            _tracked.Clear();
        }

        private T Track<T>(T o) where T : Object { _tracked.Add(o); return o; }

        private BaseGraph NewGraph() => _graph = ScriptableObject.CreateInstance<BaseGraph>();

        private static StartNodeData Start(string id) => new StartNodeData { Id = id, NodeType = StartNodeData.NodeTypeId };
        private static EndNodeData End(string id) => new EndNodeData { Id = id, NodeType = EndNodeData.NodeTypeId };
        private static ChoiceNodeData Choice(string id) => new ChoiceNodeData { Id = id, NodeType = ChoiceNodeData.NodeTypeId };
        private static BaseEdgeData Edge(string from, string to, string port = "out")
            => new BaseEdgeData { Id = from + "->" + to, FromNodeId = from, ToNodeId = to, PortName = port };

        private static bool HasError(GraphValidationReport r, string contains)
            => r.Issues.Any(i => i.Severity == GraphIssueSeverity.Error && i.Message.Contains(contains));
        private static bool HasWarning(GraphValidationReport r, string contains)
            => r.Issues.Any(i => i.Severity == GraphIssueSeverity.Warning && i.Message.Contains(contains));

        [Test]
        public void ValidGraph_HasNoErrors()
        {
            var g = NewGraph();
            g.AddNode(Start("s")); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "e"));

            var report = GraphValidator.Validate(g);
            Assert.IsFalse(report.HasErrors, "A Start→End graph must be error-free.");
        }

        [Test]
        public void NoStart_IsError()
        {
            var g = NewGraph();
            g.AddNode(End("e"));
            Assert.IsTrue(HasError(GraphValidator.Validate(g), "No Start node"));
        }

        [Test]
        public void MultipleStarts_IsError()
        {
            var g = NewGraph();
            g.AddNode(Start("s1")); g.AddNode(Start("s2")); g.AddNode(End("e"));
            g.EntryNodeId = "s1";
            g.AddEdge(Edge("s1", "e")); g.AddEdge(Edge("s2", "e"));
            Assert.IsTrue(HasError(GraphValidator.Validate(g), "Start nodes"));
        }

        [Test]
        public void EntryNodeIdMismatch_IsError()
        {
            var g = NewGraph();
            g.AddNode(Start("s")); g.AddNode(End("e"));
            g.EntryNodeId = "ghost";
            g.AddEdge(Edge("s", "e"));
            Assert.IsTrue(HasError(GraphValidator.Validate(g), "matches no node"));
        }

        [Test]
        public void DanglingEdge_IsError()
        {
            var g = NewGraph();
            g.AddNode(Start("s")); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "ghost"));
            Assert.IsTrue(HasError(GraphValidator.Validate(g), "non-existent node"));
        }

        [Test]
        public void IsolatedNode_IsWarning()
        {
            var g = NewGraph();
            g.AddNode(Start("s")); g.AddNode(End("e")); g.AddNode(End("lonely"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "e"));
            Assert.IsTrue(HasWarning(GraphValidator.Validate(g), "Isolated node"));
        }

        [Test]
        public void IsolatedGraphLink_IsNotWarning()
        {
            // GraphLink is a non-executing annotation — being unconnected is normal, so it must NOT warn.
            var g = NewGraph();
            g.AddNode(Start("s")); g.AddNode(End("e"));
            g.AddNode(new GraphLinkNodeData { Id = "note", NodeType = GraphLinkNodeData.NodeTypeId });
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "e"));
            Assert.IsFalse(HasWarning(GraphValidator.Validate(g), "Isolated node"),
                "a disconnected GraphLink annotation must not raise the isolated-node warning");
        }

        [Test]
        public void GraphLink_NeverAssigned_IsNotWarning()
        {
            var g = NewGraph();
            g.AddNode(Start("s")); g.AddNode(End("e"));
            g.AddNode(new GraphLinkNodeData { Id = "note", NodeType = GraphLinkNodeData.NodeTypeId });
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "e"));
            Assert.IsFalse(HasWarning(GraphValidator.Validate(g), "resolves to no asset"),
                "a GraphLink that was never assigned a target (empty GUID) is not a broken reference.");
        }

        [Test]
        public void GraphLink_UnresolvedGuid_IsWarning()
        {
            var g = NewGraph();
            g.AddNode(Start("s")); g.AddNode(End("e"));
            var link = new GraphLinkNodeData { Id = "note", NodeType = GraphLinkNodeData.NodeTypeId };
            link.TargetGraphGuid = "00000000000000000000000000000000"; // well-formed but resolves to no asset
            g.AddNode(link);
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "e"));
            Assert.IsTrue(HasWarning(GraphValidator.Validate(g), "resolves to no asset"),
                "a GraphLink whose recorded GUID no longer resolves to any asset must warn — this is the check " +
                "that replaces the compile-time safety net the hard reference used to provide.");
        }

        [Test]
        public void ChoiceWithoutOptions_IsError()
        {
            var g = NewGraph();
            g.AddNode(Start("s")); g.AddNode(Choice("c")); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "c"));
            Assert.IsTrue(HasError(GraphValidator.Validate(g), "has no options"));
        }

        [Test]
        public void ChoiceOptionWithoutEdge_IsError()
        {
            var g = NewGraph();
            var c = Choice("c");
            c.Choices.Add(new BaseChoice { Id = "a", Title = "A" });
            c.Choices.Add(new BaseChoice { Id = "b", Title = "B" });
            g.AddNode(Start("s")); g.AddNode(c); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "c"));
            g.AddEdge(Edge("c", "e", "a")); // option "a" wired, "b" left dangling

            var report = GraphValidator.Validate(g);
            Assert.IsTrue(report.Issues.Any(i => i.Severity == GraphIssueSeverity.Error && i.Message.Contains("no outgoing edge")),
                "An option without an outgoing edge must be an error.");
        }

        [Test]
        public void ChoiceWithAllOptionsWired_HasNoOptionEdgeError()
        {
            var g = NewGraph();
            var c = Choice("c");
            c.Choices.Add(new BaseChoice { Id = "a", Title = "A" });
            g.AddNode(Start("s")); g.AddNode(c); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "c"));
            g.AddEdge(Edge("c", "e", "a"));

            var report = GraphValidator.Validate(g);
            Assert.IsFalse(report.Issues.Any(i => i.Message.Contains("no outgoing edge")));
        }

        [Test]
        public void NullGraph_IsError()
        {
            Assert.IsTrue(HasError(GraphValidator.Validate(null), "null"));
        }

        // ── Sub-graph signal isolation (#5) ───────────────────────────────────

        // A target graph whose single statement node awaits an asset signal (GUID). With selfRaise, it
        // raises the SAME asset on enter (a self-contained loop); otherwise the await is external. Awaits go
        // through the asset (AwaitSignals) — islands: a graph-internal raise is an asset/GUID, so a matching
        // internal await must be an asset too.
        private BaseGraph TargetAwaiting(string awaitDisplay, bool selfRaise = false)
        {
            var g = Track(ScriptableObject.CreateInstance<BaseGraph>());
            var awaitSig = Track(SignalDef.Create(awaitDisplay));
            var node = new StatementNodeData { Id = "await", NodeType = StatementNodeData.NodeTypeId };
            node.AwaitSignals.Add(awaitSig);
            if (selfRaise)
            {
                var raise = Track(ScriptableObject.CreateInstance<RaiseSignalAction>()); raise.Signal = awaitSig;
                node.OnEnterActions.Add(raise);
            }
            g.AddNode(node);
            g.EntryNodeId = "await";
            return g;
        }

        private BaseGraph HostWithSubGraph(BaseGraph target, bool inherit, bool scope)
        {
            var g = NewGraph();
            g.AddNode(Start("s"));
            g.AddNode(new SubGraphNodeData
            {
                Id = "sub", NodeType = SubGraphNodeData.NodeTypeId,
                TargetGraph = target, InheritParentContext = inherit, OpensScope = scope
            });
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "sub"));
            return g;
        }

        [Test]
        public void FreshContextSubgraph_AwaitingExternalSignal_IsWarning()
        {
            var host = HostWithSubGraph(TargetAwaiting("ext"), inherit: false, scope: false);
            Assert.IsTrue(HasWarning(GraphValidator.Validate(host), "can never cross into the fresh context"));
        }

        [Test]
        public void InheritingSubgraph_AwaitingExternalSignal_NoWarning()
        {
            var host = HostWithSubGraph(TargetAwaiting("ext"), inherit: true, scope: false);
            Assert.IsFalse(HasWarning(GraphValidator.Validate(host), "fresh context"),
                "inheriting the parent context lets the signal reach the sub-graph");
        }

        [Test]
        public void ScopedSubgraph_AwaitingExternalSignal_NoWarning()
        {
            var host = HostWithSubGraph(TargetAwaiting("ext"), inherit: false, scope: true);
            Assert.IsFalse(HasWarning(GraphValidator.Validate(host), "fresh context"),
                "a scoped sub-graph reads through to parent values/signals");
        }

        [Test]
        public void FreshContextSubgraph_AwaitingSelfRaisedSignal_NoWarning()
        {
            // The sub-graph raises the very signal it awaits, so a fresh context is self-sufficient.
            var host = HostWithSubGraph(TargetAwaiting("loop", selfRaise: true), inherit: false, scope: false);
            Assert.IsFalse(HasWarning(GraphValidator.Validate(host), "fresh context"),
                "a self-contained signal loop needs no parent context");
        }

        // ── Nested Opens Scope (local-context overlay is flat, not a stack) ────

        private BaseGraph SimpleSubGraphHost(string subId, BaseGraph target, bool inherit, bool scope)
        {
            var g = Track(ScriptableObject.CreateInstance<BaseGraph>());
            g.AddNode(Start("s"));
            g.AddNode(new SubGraphNodeData
            {
                Id = subId, NodeType = SubGraphNodeData.NodeTypeId,
                TargetGraph = target, InheritParentContext = inherit, OpensScope = scope
            });
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", subId));
            return g;
        }

        private BaseGraph LeafGraph()
        {
            var g = Track(ScriptableObject.CreateInstance<BaseGraph>());
            g.AddNode(Start("s"));
            g.EntryNodeId = "s";
            return g;
        }

        [Test]
        public void NestedOpensScope_TwoLevelsDeep_IsWarning()
        {
            var middle = SimpleSubGraphHost("subB", LeafGraph(), inherit: false, scope: true);
            var host   = SimpleSubGraphHost("subA", middle, inherit: false, scope: true);

            Assert.IsTrue(HasWarning(GraphValidator.Validate(host), "silently discards the outer's local values"));
        }

        [Test]
        public void OpensScopeThenFreshContext_NoWarning()
        {
            // The inner sub-graph creates its OWN BaseContext (neither flag set) — breaks the chain.
            var middle = SimpleSubGraphHost("subB", LeafGraph(), inherit: false, scope: false);
            var host   = SimpleSubGraphHost("subA", middle, inherit: false, scope: true);

            Assert.IsFalse(HasWarning(GraphValidator.Validate(host), "local values"));
        }

        [Test]
        public void OpensScopeThenInherit_WithNoDeeperOpensScope_NoWarning()
        {
            var middle = SimpleSubGraphHost("subB", LeafGraph(), inherit: true, scope: false);
            var host   = SimpleSubGraphHost("subA", middle, inherit: false, scope: true);

            Assert.IsFalse(HasWarning(GraphValidator.Validate(host), "local values"),
                "Inherit Parent Context alone doesn't open a second local context.");
        }

        [Test]
        public void NestedOpensScope_ThreeLevelsThroughInherit_IsWarning()
        {
            var innerSub = SimpleSubGraphHost("subC", LeafGraph(), inherit: false, scope: true);
            var middle   = SimpleSubGraphHost("subB", innerSub, inherit: true, scope: false);
            var host     = SimpleSubGraphHost("subA", middle, inherit: false, scope: true);

            Assert.IsTrue(HasWarning(GraphValidator.Validate(host), "silently discards the outer's local values"));
        }

        [Test]
        public void NoOpensScopeAnywhere_NoWarning()
        {
            var host = SimpleSubGraphHost("sub", LeafGraph(), inherit: true, scope: false);
            Assert.IsFalse(HasWarning(GraphValidator.Validate(host), "local values"));
        }

        // ── Routers: default branch placement, several edges on a non-choice node ──

        private static StatementNodeData St(string id) => new StatementNodeData { Id = id, NodeType = StatementNodeData.NodeTypeId };

        private static bool HasIssue(GraphValidationReport r, GraphIssueSeverity severity, string contains)
            => r.Issues.Any(i => i.Severity == severity && i.Message.Contains(contains));

        private GraphValidationReport ValidateRouter(params BaseChoice[] branches)
        {
            var g = NewGraph();
            var router = Choice("r");
            router.IsRouter = true;
            g.AddNode(Start("s")); g.AddNode(router);
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "r"));
            foreach (var b in branches)
            {
                g.AddNode(End("e" + b.Id));
                g.AddEdge(Edge("r", "e" + b.Id, b.Id));
                router.Choices.Add(b);
            }
            return GraphValidator.Validate(g);
        }

        private BaseCondition True() => Track(ScriptableObject.CreateInstance<AlwaysTrueCondition>());

        [Test]
        public void Router_DefaultBranchNotLast_IsWarning()
        {
            var r = ValidateRouter(new BaseChoice { Id = "1" }, new BaseChoice { Id = "2", Condition = True() });
            Assert.IsTrue(HasWarning(r, "never taken"));
        }

        [Test]
        public void Router_DefaultBranchLast_NoWarning()
        {
            var r = ValidateRouter(new BaseChoice { Id = "1", Condition = True() }, new BaseChoice { Id = "2" });
            Assert.IsFalse(HasWarning(r, "never taken"));
            Assert.IsFalse(HasIssue(r, GraphIssueSeverity.Info, "no default branch"));
        }

        [Test]
        public void Router_WithoutDefaultBranch_IsInfo()
        {
            var r = ValidateRouter(new BaseChoice { Id = "1", Condition = True() });
            Assert.IsTrue(HasIssue(r, GraphIssueSeverity.Info, "no default branch"));
        }

        [Test]
        public void PlayerChoice_IsNotJudgedAsARouter()
        {
            // A choice offered to the player routes by ChooseById: the branch order means nothing.
            var g = NewGraph();
            var c = Choice("c");
            c.Choices.Add(new BaseChoice { Id = "a" });
            c.Choices.Add(new BaseChoice { Id = "b", Condition = True() });
            g.AddNode(Start("s")); g.AddNode(c); g.AddNode(End("ea")); g.AddNode(End("eb"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "c"));
            g.AddEdge(Edge("c", "ea", "a"));
            g.AddEdge(Edge("c", "eb", "b"));
            var r = GraphValidator.Validate(g);
            Assert.IsFalse(HasWarning(r, "never taken"));
            Assert.IsFalse(HasIssue(r, GraphIssueSeverity.Info, "outgoing edges"));
        }

        [Test]
        public void NonChoiceNodeWithSeveralEdges_IsInfo()
        {
            var g = NewGraph();
            g.AddNode(Start("s")); g.AddNode(St("r")); g.AddNode(End("a")); g.AddNode(End("b"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "r"));
            g.AddEdge(Edge("r", "a", "1"));
            g.AddEdge(Edge("r", "b", "2"));
            Assert.IsTrue(HasIssue(GraphValidator.Validate(g), GraphIssueSeverity.Info, "follows only the first"));
        }

        // ── Circular await (the "cupboard" deadlock) ─────────────────────

        private static StatementNodeData Stmt(string id)
            => new StatementNodeData { Id = id, NodeType = StatementNodeData.NodeTypeId };

        private SignalDef Sig(string display) => Track(SignalDef.Create(display));

        // The only way a graph node raises a signal is via an asset (RaiseSignalAction) → the GUID.
        private RaiseSignalAction Raise(SignalDef sig)
        {
            var raise = Track(ScriptableObject.CreateInstance<RaiseSignalAction>()); raise.Signal = sig;
            return raise;
        }

        [Test]
        public void CircularAwait_RaiserOnlyDownstream_Warns()
        {
            // s → a(await open) → b(raises open on enter) → e : the only raiser sits BEHIND the await.
            var g = NewGraph();
            var open = Sig("open");
            var a = Stmt("a"); a.AwaitSignals.Add(open);
            var b = Stmt("b"); b.OnEnterActions.Add(Raise(open));
            g.AddNode(Start("s")); g.AddNode(a); g.AddNode(b); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "a")); g.AddEdge(Edge("a", "b")); g.AddEdge(Edge("b", "e"));
            Assert.IsTrue(HasWarning(GraphValidator.Validate(g), "Circular await"),
                "a raiser reachable only through the awaiting node can never fire");
        }

        [Test]
        public void CircularAwait_RaiserOnOwnExit_Warns()
        {
            // The cupboard shape exactly: the awaiting node's own completion raises the awaited signal.
            var g = NewGraph();
            var open = Sig("open");
            var a = Stmt("a"); a.AwaitSignals.Add(open); a.OnExitActions.Add(Raise(open));
            g.AddNode(Start("s")); g.AddNode(a); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "a")); g.AddEdge(Edge("a", "e"));
            Assert.IsTrue(HasWarning(GraphValidator.Validate(g), "Circular await"),
                "exit-actions run AFTER the resume, so they cannot resume their own node");
        }

        [Test]
        public void CircularAwait_RaiserBeforeTheAwait_NoWarning()
        {
            var g = NewGraph();
            var open = Sig("open");
            var s = Start("s"); s.OnExitActions.Add(Raise(open));
            var a = Stmt("a"); a.AwaitSignals.Add(open);
            g.AddNode(s); g.AddNode(a); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "a")); g.AddEdge(Edge("a", "e"));
            Assert.IsFalse(HasWarning(GraphValidator.Validate(g), "Circular await"),
                "a raiser that runs before the await is reachable — not circular");
        }

        [Test]
        public void CircularAwait_SignalNeverRaisedInternally_NoWarning()
        {
            var g = NewGraph();
            var a = Stmt("a"); a.AwaitSignals.Add(Sig("host_signal"));   // awaited, never raised in-graph
            g.AddNode(Start("s")); g.AddNode(a); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "a")); g.AddEdge(Edge("a", "e"));
            Assert.IsFalse(HasWarning(GraphValidator.Validate(g), "Circular await"),
                "an await on a signal the graph never raises is the normal host-raised pattern");
        }

        [Test]
        public void CircularAwait_OrAwait_OneNameResumable_NoWarning()
        {
            // a awaits open OR help; help is raised before the await, open only behind it.
            var g = NewGraph();
            var open = Sig("open");
            var help = Sig("help");
            var a = Stmt("a"); a.AwaitSignals.Add(open); a.AwaitSignals.Add(help);
            var b = Stmt("b"); b.OnEnterActions.Add(Raise(open));
            var s = Start("s"); s.OnExitActions.Add(Raise(help));
            g.AddNode(s); g.AddNode(a); g.AddNode(b); g.AddNode(End("e"));
            g.EntryNodeId = "s";
            g.AddEdge(Edge("s", "a")); g.AddEdge(Edge("a", "b")); g.AddEdge(Edge("b", "e"));
            Assert.IsFalse(HasWarning(GraphValidator.Validate(g), "Circular await"),
                "OR-await resumes on the first name that can fire — one resumable name is enough");
        }
    }
}
