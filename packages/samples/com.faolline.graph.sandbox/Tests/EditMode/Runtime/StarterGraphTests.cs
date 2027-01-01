using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Faolline.Graph;
using Faolline.Graph.Starter;
using StarterGraphAsset = Faolline.Graph.Starter.StarterGraph;

namespace Faolline.Graph.Sandbox.Tests
{
    [TestFixture]
    public class StarterGraphTests
    {
        [Test]
        public void StarterGraph_IsBaseGraphSubclass()
        {
            Assert.IsTrue(
                typeof(BaseGraph).IsAssignableFrom(typeof(StarterGraphAsset)),
                "StarterGraph must be a subclass of BaseGraph");
        }

        [Test]
        public void StarterGraph_HasCreateAssetMenuAttribute()
        {
            var attrs = typeof(StarterGraphAsset).GetCustomAttributes(typeof(CreateAssetMenuAttribute), inherit: false);
            Assert.IsNotEmpty(attrs, "StarterGraph must have a [CreateAssetMenu] attribute");
        }

        [Test]
        public void StarterGraph_CreateInstance_Succeeds()
        {
            var graph = ScriptableObject.CreateInstance<StarterGraphAsset>();
            try
            {
                Assert.IsNotNull(graph);
                Assert.IsNotNull(graph.Nodes);
                Assert.IsNotNull(graph.Edges);
            }
            finally { UnityEngine.Object.DestroyImmediate(graph); }
        }

        [Test]
        public void EndNode_EndReason_SurvivesSerializationRoundTrip()
        {
            var graph = ScriptableObject.CreateInstance<StarterGraphAsset>();
            StarterGraphAsset clone = null;
            try
            {
                graph.AddNode(new EndNodeData { Id = "e", NodeType = EndNodeData.NodeTypeId, EndReason = EndReason.Cancelled });

                clone = UnityEngine.Object.Instantiate(graph);

                var clonedEnd = clone.Nodes.OfType<EndNodeData>().FirstOrDefault();
                Assert.IsNotNull(clonedEnd, "Cloned graph must still contain the End node");
                Assert.AreEqual(EndReason.Cancelled, clonedEnd.EndReason,
                    "End reason must be preserved across serialization");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(graph);
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
            }
        }

        [Test]
        public void SubGraphNode_TargetAndInheritFlag_SurviveSerializationRoundTrip()
        {
            var child = ScriptableObject.CreateInstance<StarterGraphAsset>();
            var graph = ScriptableObject.CreateInstance<StarterGraphAsset>();
            StarterGraphAsset clone = null;
            try
            {
                graph.AddNode(new SubGraphNodeData
                {
                    Id = "sg",
                    NodeType = SubGraphNodeData.NodeTypeId,
                    TargetGraph = child,
                    InheritParentContext = true
                });

                clone = UnityEngine.Object.Instantiate(graph);

                var sub = clone.Nodes.OfType<SubGraphNodeData>().FirstOrDefault();
                Assert.IsNotNull(sub, "Cloned graph must still contain the SubGraph node");
                Assert.IsTrue(sub.InheritParentContext, "InheritParentContext must persist across serialization");
                Assert.AreSame(child, sub.TargetGraph, "TargetGraph reference must persist across serialization");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(child);
                UnityEngine.Object.DestroyImmediate(graph);
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
            }
        }

        [Test]
        public void ChoiceNode_WithTwoChoicesAndEdges_SurvivesSerializationRoundTrip()
        {
            var graph = ScriptableObject.CreateInstance<StarterGraphAsset>();
            StarterGraphAsset clone = null;
            try
            {
                var choiceNode = new ChoiceNodeData { Id = "choice", NodeType = ChoiceNodeData.NodeTypeId };
                choiceNode.Choices.Add(new StarterChoice { Id = "id-left",  Label = "Go left" });
                choiceNode.Choices.Add(new StarterChoice { Id = "id-right", Label = "Go right" });
                var nodeA = new StarterStatementNodeData { Id = "a", NodeType = StarterStatementNodeData.NodeTypeId };
                var nodeB = new StarterStatementNodeData { Id = "b", NodeType = StarterStatementNodeData.NodeTypeId };

                graph.AddNode(choiceNode);
                graph.AddNode(nodeA);
                graph.AddNode(nodeB);
                graph.AddEdge(new BaseEdgeData { Id = "eL", FromNodeId = "choice", ToNodeId = "a", PortName = "id-left" });
                graph.AddEdge(new BaseEdgeData { Id = "eR", FromNodeId = "choice", ToNodeId = "b", PortName = "id-right" });

                // Object.Instantiate performs a Unity serialized deep copy — exercises [SerializeReference].
                clone = UnityEngine.Object.Instantiate(graph);

                var clonedChoice = clone.Nodes.OfType<ChoiceNodeData>().FirstOrDefault();
                Assert.IsNotNull(clonedChoice, "Cloned graph must still contain the ChoiceNodeData");
                Assert.AreEqual(2, clonedChoice.Choices.Count, "Both choices must survive serialization");

                var labels = clonedChoice.Choices.OfType<StarterChoice>().Select(c => c.Label).ToList();
                CollectionAssert.AreEquivalent(new[] { "Go left", "Go right" }, labels,
                    "Choice labels must be preserved across serialization");

                var ids = clonedChoice.Choices.Select(c => c.Id).ToList();
                CollectionAssert.AreEquivalent(new[] { "id-left", "id-right" }, ids,
                    "Choice Ids must be preserved across serialization");

                Assert.AreEqual(2, clone.Edges.Count, "Both edges must survive serialization");
                var edgePortNames = clone.Edges.Select(e => e.PortName).ToList();
                CollectionAssert.AreEquivalent(new[] { "id-left", "id-right" }, edgePortNames,
                    "Edge PortNames (== choice Ids) must be preserved, keeping routing intact");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(graph);
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
            }
        }
    }
}
