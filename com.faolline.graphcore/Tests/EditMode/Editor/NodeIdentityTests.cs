using System.Linq;
using NUnit.Framework;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphCore.Tests
{
    /// <summary>
    /// The node type identity on the canvas (graph editor art direction, phase 1): per-type style registry, header
    /// colours in band and line modes, icon and tag, Start/End pills, hidden "in"/"out" labels, the GraphLink
    /// dashed border and the two-level grid.
    /// </summary>
    [TestFixture]
    public class NodeIdentityTests
    {
        private const string TestType = "test/identity";

        private sealed class TestNodeData : BaseNodeData { }

        private sealed class TestNodeView : BaseNodeView
        {
            private readonly string[] _inputs;
            private readonly string[] _outputs;

            public TestNodeView(BaseNodeData data, string[] inputs = null, string[] outputs = null)
            {
                _inputs = inputs ?? new[] { "in" };
                _outputs = outputs ?? new[] { "out" };
                title = "Test";
                Initialize(data);
            }

            protected override void OnBuildView()
            {
                foreach (var name in _inputs)
                {
                    var p = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
                    p.portName = name;
                    inputContainer.Add(p);
                }
                foreach (var name in _outputs)
                {
                    var p = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
                    p.portName = name;
                    outputContainer.Add(p);
                }
            }
        }

        private sealed class StubGraphView : BaseGraphView
        {
            protected override BaseNodeView CreateNodeView(BaseNodeData node) => null;
            protected override BaseEdgeView CreateEdgeView(BaseEdgeData edge) => null;
        }

        private NodeHeaderStyle _savedHeaderStyle;

        [SetUp]
        public void SetUp()
        {
            _savedHeaderStyle = GraphEditorPrefs.NodeHeaderStyle;
            GraphEditorPrefs.NodeHeaderStyle = NodeHeaderStyle.Band;
        }

        [TearDown]
        public void TearDown()
        {
            GraphEditorPrefs.NodeHeaderStyle = _savedHeaderStyle;
            NodeTypeStyleRegistry.Unregister(TestType);
            NodeTypeColorRegistry.Clear();
            NodeTypeStyleRegistry.RegisterGraphCoreDefaults();
        }

        private static NodeTypeStyle TestStyle(NodeShape shape = NodeShape.Card) => new NodeTypeStyle
        {
            Accent = new Color(0.2f, 0.8f, 0.6f, 1f),
            Band = new Color(0.1f, 0.3f, 0.25f, 1f),
            Icon = GraphIcon.Bolt,
            Tag = "TEST",
            Shape = shape
        };

        private static TestNodeView Make(string type = TestType, string[] inputs = null, string[] outputs = null)
            => new TestNodeView(new TestNodeData { Id = "n", NodeType = type }, inputs, outputs);

        // ── Registry ─────────────────────────────────────────────────────────

        [Test]
        public void Registry_GraphCoreDefaults_StartAndEndArePills_GraphLinkIsDashed()
        {
            Assert.IsTrue(NodeTypeStyleRegistry.TryGet(StartNodeData.NodeTypeId, out var start));
            Assert.AreEqual(NodeShape.Pill, start.Shape);
            Assert.AreEqual(GraphIcon.Play, start.Icon);
            Assert.IsTrue(NodeTypeStyleRegistry.TryGet(EndNodeData.NodeTypeId, out var end));
            Assert.AreEqual(NodeShape.Pill, end.Shape);
            Assert.IsTrue(NodeTypeStyleRegistry.TryGet(GraphLinkNodeData.NodeTypeId, out var link));
            Assert.IsTrue(link.Dashed);
            foreach (var type in new[] { StatementNodeData.NodeTypeId, ChoiceNodeData.NodeTypeId, SubGraphNodeData.NodeTypeId })
            {
                Assert.IsTrue(NodeTypeStyleRegistry.TryGet(type, out var s), type);
                Assert.AreEqual(NodeShape.Card, s.Shape, type);
                Assert.IsFalse(string.IsNullOrEmpty(s.Tag), type);
                Assert.AreNotEqual(GraphIcon.None, s.Icon, type);
            }
        }

        [Test]
        public void Registry_RegisterLastWins_UnregisterRemoves()
        {
            NodeTypeStyleRegistry.Register(TestType, TestStyle());
            var second = TestStyle();
            second.Tag = "SECOND";
            NodeTypeStyleRegistry.Register(TestType, second);
            Assert.IsTrue(NodeTypeStyleRegistry.TryGet(TestType, out var got));
            Assert.AreEqual("SECOND", got.Tag);

            NodeTypeStyleRegistry.Unregister(TestType);
            Assert.IsFalse(NodeTypeStyleRegistry.TryGet(TestType, out _));
        }

        [Test]
        public void Style_WithoutBand_DerivesADarkerFillFromTheAccent()
        {
            var style = new NodeTypeStyle { Accent = new Color(1f, 0.5f, 0f, 1f) };
            var band = style.ResolvedBand;
            Assert.Less(band.r, 1f);
            Assert.AreEqual(1f, band.a);
            Assert.AreEqual(band.r * 0.5f, band.g, 1e-4f, "same hue, darker");
        }

        // ── Header colours, icon, tag ────────────────────────────────────────

        [Test]
        public void BandMode_HeaderFilledWithBand_TopLineIconInAccent_TagShown()
        {
            var style = TestStyle();
            NodeTypeStyleRegistry.Register(TestType, style);
            var view = Make();

            Assert.AreEqual(style.Band.Value, view.titleContainer.style.backgroundColor.value);
            Assert.AreEqual(style.Accent, view.titleContainer.style.borderTopColor.value);
            Assert.IsNotNull(view.HeaderIcon);
            Assert.AreEqual(GraphIcon.Bolt, view.HeaderIcon.Icon);
            Assert.AreEqual(style.Accent, view.HeaderIcon.Tint);
            Assert.AreEqual("TEST", view.HeaderTag?.text);
            Assert.IsTrue(view.ClassListContains("fg-node--card"));
        }

        [Test]
        public void LineMode_HeaderNeutral_TopLineStillInAccent_RepaintsOnPreferenceChange()
        {
            var style = TestStyle();
            NodeTypeStyleRegistry.Register(TestType, style);
            var view = Make();

            GraphEditorPrefs.NodeHeaderStyle = NodeHeaderStyle.Line;
            view.RefreshColor();   // a node on screen repaints through NodeHeaderStyleChanged; off-panel, by hand

            Assert.AreEqual(BaseNodeView.NeutralHeader, view.titleContainer.style.backgroundColor.value);
            Assert.AreEqual(style.Accent, view.titleContainer.style.borderTopColor.value);
        }

        [Test]
        public void HeaderStylePreference_RaisesChangedOnlyOnChange()
        {
            int raised = 0;
            void OnChanged() => raised++;
            GraphEditorPrefs.NodeHeaderStyleChanged += OnChanged;
            try
            {
                GraphEditorPrefs.NodeHeaderStyle = NodeHeaderStyle.Band;   // already Band (SetUp)
                Assert.AreEqual(0, raised);
                GraphEditorPrefs.NodeHeaderStyle = NodeHeaderStyle.Line;
                Assert.AreEqual(1, raised);
                Assert.AreEqual(NodeHeaderStyle.Line, GraphEditorPrefs.NodeHeaderStyle);
            }
            finally { GraphEditorPrefs.NodeHeaderStyleChanged -= OnChanged; }
        }

        [Test]
        public void InstanceColorOverride_WinsOverTheTypeStyle_InTheHeader()
        {
            NodeTypeStyleRegistry.Register(TestType, TestStyle());
            var data = new TestNodeData { Id = "n", NodeType = TestType, HasColorOverride = true, NodeColor = Color.red };
            var view = new TestNodeView(data);

            Assert.AreEqual(Color.red, view.titleContainer.style.backgroundColor.value);
            Assert.AreEqual(NodeTypeStyleRegistry.Lighten(Color.red), view.titleContainer.style.borderTopColor.value);
        }

        [Test]
        public void OverrideLeftOnWithTheEmptyDefaultColour_KeepsTheTypeStyle()
        {
            // What selecting a node used to store through the inspector: override on, colour never chosen.
            var style = TestStyle();
            NodeTypeStyleRegistry.Register(TestType, style);
            var data = new TestNodeData { Id = "n", NodeType = TestType, HasColorOverride = true, NodeColor = default };
            var view = new TestNodeView(data);

            Assert.IsFalse(BaseNodeView.HasChosenInstanceColor(data));
            Assert.AreEqual(style.Band.Value, view.titleContainer.style.backgroundColor.value, "not black");
            Assert.AreEqual(style.Accent, view.ResolveColor(), "edges coloured by endpoints use the type colour too");
        }

        [Test]
        public void ChosenColourWithZeroAlpha_StillCounts()
        {
            var data = new TestNodeData { Id = "n", NodeType = TestType, HasColorOverride = true, NodeColor = new Color(0f, 0f, 1f, 0f) };
            Assert.IsTrue(BaseNodeView.HasChosenInstanceColor(data));
        }

        [Test]
        public void ColorRegistryColour_IsUsedAsTheHeaderFill()
        {
            NodeTypeColorRegistry.Register("test/colour-only", Color.blue);
            var view = Make("test/colour-only");

            Assert.AreEqual(Color.blue, view.titleContainer.style.backgroundColor.value);
        }

        [Test]
        public void UnstyledType_NeutralHeader_NoIconNoTag()
        {
            var view = Make("test/unstyled");

            Assert.AreEqual(BaseNodeView.NeutralHeader, view.titleContainer.style.backgroundColor.value);
            Assert.AreEqual(DisplayStyle.None, view.HeaderIcon.style.display.value);
            Assert.IsNull(view.HeaderTag);
        }

        // ── Ports, pills, dashed border ──────────────────────────────────────

        [Test]
        public void InOutPortLabelsHidden_NamedPortKeepsItsLabel()
        {
            var view = Make(inputs: new[] { "in" }, outputs: new[] { "out", "choice-a" });
            var ports = view.Query<Port>().ToList();

            var inPort = ports.Single(p => p.portName == "in");
            var outPort = ports.Single(p => p.portName == "out");
            var named = ports.Single(p => p.portName == "choice-a");
            Assert.AreEqual(DisplayStyle.None, inPort.Q<Label>("type").style.display.value);
            Assert.AreEqual(DisplayStyle.None, outPort.Q<Label>("type").style.display.value);
            Assert.AreNotEqual(DisplayStyle.None, named.Q<Label>("type").style.display.value);
            Assert.AreEqual("in", inPort.portName, "the port keeps its name: edges find ports by portName");
        }

        [Test]
        public void Pill_PortsMovedIntoTheHeader_BodyHidden_NoTag_FilledBorder()
        {
            var style = TestStyle(NodeShape.Pill);
            NodeTypeStyleRegistry.Register(TestType, style);
            var view = Make();

            var header = view.titleContainer;
            var headerPorts = header.Query<Port>().ToList();
            Assert.AreEqual(2, headerPorts.Count, "input and output sit in the header");
            Assert.AreSame(view.inputContainer, header[0], "the inputs come first");
            Assert.AreSame(view.outputContainer, header[header.childCount - 1], "the outputs come last");
            Assert.AreEqual(1, view.inputContainer.Query<Port>().ToList().Count, "ports stay in their container");
            Assert.AreEqual(1, view.outputContainer.Query<Port>().ToList().Count, "ports stay in their container");
            Assert.AreEqual(DisplayStyle.None, view.Q("contents").style.display.value);
            Assert.IsNull(view.HeaderTag, "a pill shows no tag");
            Assert.IsTrue(view.ClassListContains("fg-node--pill"));

            var border = view.Q("node-border");
            Assert.AreEqual(style.Band.Value, border.style.backgroundColor.value);
            Assert.AreEqual(style.Accent, border.style.borderLeftColor.value);
        }

        [Test]
        public void Pill_RunCursorBorderIsNotOverwritten_AndComesBackWhenCleared()
        {
            var style = TestStyle(NodeShape.Pill);
            NodeTypeStyleRegistry.Register(TestType, style);
            var view = Make();
            var border = view.Q("node-border");

            view.SetRunCursor(GraphRunNodeStatus.Running);
            view.RefreshColor();
            Assert.AreNotEqual(style.Accent, border.style.borderLeftColor.value,
                "the live-run border stays while the node repaints its identity");

            view.SetRunCursor(GraphRunNodeStatus.None);
            Assert.AreEqual(style.Accent, border.style.borderLeftColor.value);
        }

        [Test]
        public void GraphLink_HasADashedBorderOverlay()
        {
            var graph = ScriptableObject.CreateInstance<BaseGraph>();
            graph.AddNode(new GraphLinkNodeData { Id = "link", NodeType = GraphLinkNodeData.NodeTypeId });
            var canvas = new StubGraphView();
            try
            {
                canvas.LoadGraph(graph);
                GraphLinkNodeView link = null;
                canvas.nodes.ForEach(n => { if (n is GraphLinkNodeView gl) link = gl; });
                Assert.IsNotNull(link);
                Assert.IsNotNull(link.Q("fg-node-dash"), "a dashed type gets the dash overlay");
                Assert.AreEqual(GraphIcon.Link, link.HeaderIcon.Icon);
            }
            finally { Object.DestroyImmediate(graph); }
        }

        [Test]
        public void Canvas_HasAGridBehindTheNodes()
        {
            var canvas = new StubGraphView();
            var grid = canvas.Q<GridBackground>("fg-grid");
            Assert.IsNotNull(grid);
            Assert.AreEqual(0, canvas.IndexOf(grid), "the grid is the first child, behind everything");
        }
    }
}
