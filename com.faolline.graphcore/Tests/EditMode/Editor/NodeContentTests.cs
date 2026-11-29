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
    /// The node body (graph editor art direction, phase 2): rows, chips and preview built from the data by
    /// BaseNodeView — universal fields, SubGraph target, conditional Choice branches, End reason — and the text
    /// helpers behind them.
    /// </summary>
    [TestFixture]
    public class NodeContentTests
    {
        private sealed class HasKeyCondition : BaseCondition
        {
            public override bool Evaluate(BaseContext context) => true;
        }

        private sealed class DescribedCondition : BaseCondition
        {
            public override bool Evaluate(BaseContext context) => true;
            public override string ToString() => "gold ≥ 10";
        }

        private sealed class OpenDoorAction : BaseAction
        {
            public override void Execute(BaseContext context) { }
        }

        private sealed class TestNodeData : BaseNodeData { }

        private sealed class FakeGraph : BaseGraph { }

        private sealed class TestNodeView : BaseNodeView
        {
            private readonly string[] _outputs;

            public TestNodeView(BaseNodeData data, params string[] outputs)
            {
                _outputs = outputs.Length > 0 ? outputs : new[] { "out" };
                title = "Test";
                Initialize(data);
            }

            protected override void OnBuildView()
            {
                var input = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
                input.portName = "in";
                inputContainer.Add(input);
                foreach (var name in _outputs)
                {
                    var p = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
                    p.portName = name;
                    outputContainer.Add(p);
                }
            }
        }

        private readonly List<Object> _created = new List<Object>();

        private T Make<T>(string name = null) where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            if (name != null) so.name = name;
            _created.Add(so);
            return so;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            NodeTypeStyleRegistry.RegisterGraphCoreDefaults();
        }

        private static List<string> Texts(VisualElement root, string className = null)
            => root.Query<Label>(className: className).ToList().Select(l => l.text).ToList();

        private static VisualElement Body(BaseNodeView view) => view.Q("fg-node-content");

        // ── Text helpers ─────────────────────────────────────────────────────

        [TestCase("HasItemCondition", "Has item")]
        [TestCase("OpenDoorAction", "Open door")]
        [TestCase("HPAboveCondition", "HP above")]
        [TestCase("is_ready", "Is ready")]
        [TestCase("Condition", "Condition")]
        public void Humanize_MakesTypeNamesReadable(string typeName, string expected)
            => Assert.AreEqual(expected, NodeContentText.Humanize(typeName));

        [Test]
        public void Describe_PrefersToString_ThenName_ThenTypeName()
        {
            Assert.AreEqual("gold ≥ 10", NodeContentText.Describe(Make<DescribedCondition>("ignored")));
            Assert.AreEqual("Has the key", NodeContentText.Describe(Make<HasKeyCondition>("Has the key")));
            Assert.AreEqual("Has key", NodeContentText.Describe(Make<HasKeyCondition>()));
            Assert.AreEqual(string.Empty, NodeContentText.Describe(null));
        }

        [Test]
        public void Truncate_AndSeconds()
        {
            Assert.AreEqual("abc", NodeContentText.Truncate("abc", 5));
            Assert.AreEqual("abcd…", NodeContentText.Truncate("abcdefgh", 5));
            Assert.AreEqual("2 s", NodeContentText.Seconds(2f));
            Assert.AreEqual("1.5 s", NodeContentText.Seconds(1.5f));
            Assert.AreEqual("2 min 30 s", NodeContentText.Seconds(150f));
            Assert.AreEqual("1 min", NodeContentText.Seconds(60f));
        }

        // ── Universal rows ───────────────────────────────────────────────────

        [Test]
        public void EmptyNode_HasNoVisibleBody()
        {
            var view = new TestNodeView(new TestNodeData { Id = "n", NodeType = "test/content" });
            Assert.IsNotNull(Body(view));
            Assert.AreEqual(0, Body(view).childCount);
            Assert.AreEqual(DisplayStyle.None, Body(view).style.display.value);
        }

        [Test]
        public void UniversalFields_ShowAsRows_AndCheckpointAsAChip()
        {
            var data = new TestNodeData { Id = "n", NodeType = "test/content", AwaitSignalName = "DoorOpened", IsCheckpoint = true };
            data.EntryConditions.Add(Make<HasKeyCondition>());
            data.EntryConditions.Add(null);   // a null entry is skipped
            data.OnEnterActions.Add(Make<OpenDoorAction>());
            data.ResumeConditions.Add(Make<DescribedCondition>());
            data.ResumeIfSignalAlreadyRaised = true;
            var view = new TestNodeView(data);

            var labels = Texts(Body(view), "fg-row-label");
            var values = Texts(Body(view), "fg-row-value");
            CollectionAssert.AreEqual(new[] { "if", "await", "when", "enter" }, labels);
            CollectionAssert.AreEqual(new[] { "Has key", "DoorOpened", "gold ≥ 10", "Open door" }, values);
            CollectionAssert.AreEquivalent(new[] { "already raised ok", "CHECKPOINT" }, Texts(Body(view), "fg-chip"));
            Assert.AreEqual(DisplayStyle.Flex, Body(view).style.display.value);
        }

        [Test]
        public void WaitDuration_ShowsWhenNoSignalIsAwaited()
        {
            var view = new TestNodeView(new TestNodeData { Id = "n", NodeType = "test/content", WaitDuration = 2f });
            CollectionAssert.AreEqual(new[] { "wait" }, Texts(Body(view), "fg-row-label"));
            CollectionAssert.AreEqual(new[] { "2 s" }, Texts(Body(view), "fg-row-value"));
        }

        [Test]
        public void PortsAddedAfterInitialize_StayInsideTheNode()
        {
            // Regression: building the body ran RefreshExpandedState → RefreshPorts, which takes EMPTY port
            // containers out of the node; ports a view adds after Initialize then had no node (edges lost colour).
            var view = new LatePortsView(new TestNodeData { Id = "n", NodeType = "test/content" });
            Assert.AreSame(view, view.Late.node);
        }

        private sealed class LatePortsView : BaseNodeView
        {
            public readonly Port Late;
            public LatePortsView(BaseNodeData data)
            {
                Initialize(data);
                Late = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
                outputContainer.Add(Late);
            }
            protected override void OnBuildView() { }
        }

        [Test]
        public void RefreshVisuals_RebuildsTheBodyFromTheData()
        {
            var data = new TestNodeData { Id = "n", NodeType = "test/content" };
            var view = new TestNodeView(data);
            Assert.AreEqual(0, Body(view).childCount);

            data.AwaitSignalName = "Go";
            view.RefreshVisuals();
            CollectionAssert.AreEqual(new[] { "Go" }, Texts(Body(view), "fg-row-value"));

            data.AwaitSignalName = string.Empty;
            view.RefreshVisuals();
            Assert.AreEqual(0, Body(view).childCount, "rebuilt, not appended");
        }

        // ── graphcore node types ─────────────────────────────────────────────

        [Test]
        public void SubGraph_ShowsTargetKindSize_AndSharedContext()
        {
            var target = Make<FakeGraph>("Cellar");
            target.AddNode(new TestNodeData { Id = "a" });
            target.AddNode(new TestNodeData { Id = "b" });
            var data = new SubGraphNodeData { Id = "s", NodeType = SubGraphNodeData.NodeTypeId, TargetGraph = target, InheritParentContext = true };
            var view = new TestNodeView(data);

            var values = Texts(Body(view), "fg-row-value");
            Assert.AreEqual("Cellar  ↗", values[0]);
            Assert.AreEqual("fake graph · 2 nodes", values[1]);
            CollectionAssert.Contains(Texts(Body(view), "fg-chip"), "shares context");
        }

        [Test]
        public void SubGraph_WithoutTarget_SaysSo()
        {
            var view = new TestNodeView(new SubGraphNodeData { Id = "s", NodeType = SubGraphNodeData.NodeTypeId });
            CollectionAssert.AreEqual(new[] { "(no target graph)" }, Texts(Body(view), "fg-row-value"));
        }

        [Test]
        public void Choice_ConditionalBranchIsAnnotatedAndGreyed_Once()
        {
            var data = new ChoiceNodeData { Id = "c", NodeType = ChoiceNodeData.NodeTypeId };
            data.Choices.Add(new BaseChoice { Id = "free", Title = "Leave" });
            data.Choices.Add(new BaseChoice { Id = "gated", Title = "Pay", Condition = Make<DescribedCondition>() });
            var view = new TestNodeView(data, "free", "gated");
            view.RefreshVisuals();   // twice: no duplicate annotation

            var ports = view.outputContainer.Query<Port>().ToList();
            var gated = ports.Single(p => p.portName == "gated");
            var free = ports.Single(p => p.portName == "free");
            CollectionAssert.AreEqual(new[] { "if gold ≥ 10" }, Texts(gated, "fg-port-condition"));
            Assert.IsTrue(gated.ClassListContains("fg-port--conditional"));
            Assert.IsEmpty(Texts(free, "fg-port-condition"));
            Assert.IsFalse(free.ClassListContains("fg-port--conditional"));
        }

        [Test]
        public void End_ReasonAndOutcome_AreChipsInThePillHeader()
        {
            var data = new EndNodeData { Id = "e", NodeType = EndNodeData.NodeTypeId, EndReason = EndReason.Cancelled, OutcomeLabel = "fled" };
            var view = new TestNodeView(data);

            Assert.IsNull(Body(view), "a pill has no body");
            CollectionAssert.AreEqual(new[] { "cancelled", "fled" }, Texts(view.titleContainer, "fg-header-chip"));

            data.EndReason = EndReason.Completed;
            data.OutcomeLabel = string.Empty;
            view.RefreshVisuals();
            Assert.IsEmpty(Texts(view.titleContainer, "fg-header-chip"), "a plain completed End shows nothing");
        }
    }
}
