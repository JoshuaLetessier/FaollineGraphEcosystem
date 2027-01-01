using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.Graph;
using Faolline.Graph.Editor;
using Faolline.Graph.Sandbox.Editor;
using Faolline.Graph.Starter;
using Faolline.Graph.Starter.Editor;
using StarterGraphAsset = Faolline.Graph.Starter.StarterGraph;

namespace Faolline.Graph.Sandbox.Tests
{
    /// <summary>
    /// Verifies the node-color override applies to the canvas: setting a node's color override and
    /// calling RefreshNodeColors updates the node view's header (the body stays neutral). This is the apply path
    /// the inspector triggers live on a color-field change (OnNodeVisualsChanged → RefreshNodeColors).
    /// </summary>
    [TestFixture]
    public class NodeColorTests
    {
        private NodeHeaderStyle _savedHeaderStyle;

        [SetUp]
        public void SetUp()
        {
            _savedHeaderStyle = GraphEditorPrefs.NodeHeaderStyle;
            GraphEditorPrefs.NodeHeaderStyle = NodeHeaderStyle.Band;
        }

        [TearDown]
        public void TearDown() => GraphEditorPrefs.NodeHeaderStyle = _savedHeaderStyle;

        private static BaseNodeView LoadStatement(StarterGraphAsset graph, StarterGraphView view, out StarterStatementNodeData node)
        {
            node = new StarterStatementNodeData { Id = "n", NodeType = StarterStatementNodeData.NodeTypeId };
            graph.AddNode(node);
            view.LoadGraph(graph);
            return view.nodes.ToList().OfType<BaseNodeView>().First(v => v.NodeData?.Id == "n");
        }

        [Test]
        public void RefreshNodeColors_AppliesColorOverrideToNodeHeader()
        {
            var graph = ScriptableObject.CreateInstance<StarterGraphAsset>();
            var view = new StarterGraphView();
            try
            {
                var nodeView = LoadStatement(graph, view, out var node);

                node.HasColorOverride = true;
                node.NodeColor = Color.red;
                view.RefreshNodeColors();

                Assert.AreEqual(Color.red, nodeView.titleContainer.style.backgroundColor.value,
                    "After a color override + RefreshNodeColors, the node header must show the chosen color");
                var body = nodeView.Q("contents");
                Assert.AreNotEqual(Color.red, body.style.backgroundColor.value, "the body stays neutral");
            }
            finally { Object.DestroyImmediate(graph); }
        }

        [Test]
        public void RefreshNodeColors_NoOverride_ShowsTheTypeStyle()
        {
            var graph = ScriptableObject.CreateInstance<StarterGraphAsset>();
            var view = new StarterGraphView();
            try
            {
                var nodeView = LoadStatement(graph, view, out var node);

                node.HasColorOverride = false;
                node.NodeColor = Color.red;
                view.RefreshNodeColors();

                Assert.IsTrue(NodeTypeStyleRegistry.TryGet(StarterStatementNodeData.NodeTypeId, out var style),
                    "starterGraph registers its statement style");
                Assert.AreEqual(style.ResolvedBand, nodeView.titleContainer.style.backgroundColor.value,
                    "With HasColorOverride off, the header shows the type's band, not NodeColor");
                Assert.AreEqual("STATEMENT", nodeView.HeaderTag?.text);
            }
            finally { Object.DestroyImmediate(graph); }
        }

        [Test]
        public void RefreshNodeColors_TransparentOverride_IsMadeOpaque()
        {
            var graph = ScriptableObject.CreateInstance<StarterGraphAsset>();
            var view = new StarterGraphView();
            try
            {
                var nodeView = LoadStatement(graph, view, out var node);

                node.HasColorOverride = true;
                node.NodeColor = new Color(1f, 0f, 0f, 0f); // red, but fully transparent (the field's default alpha)
                view.RefreshNodeColors();

                Assert.AreEqual(new Color(1f, 0f, 0f, 1f), nodeView.titleContainer.style.backgroundColor.value,
                    "A transparent override color (alpha 0) must be made opaque so the header is visible");
            }
            finally { Object.DestroyImmediate(graph); }
        }
    }
}
