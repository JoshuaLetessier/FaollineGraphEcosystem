using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Faolline.Graph.Quest.Tests
{
    /// <summary>US1 — the builder produces a QuestGraph of ObjectiveNodeData carrying the declared data.</summary>
    public sealed class QuestBuilderFlatTests : QuestTestBase
    {
        [Test]
        public void Build_ProducesObjectiveNodes_WithDeclaredData()
        {
            var done = Flag("x");
            var quest = TrackGraph(QuestBuilder.Create("q")
                .AddObjective("a").CompleteWhen(done).Optional().Build());

            Assert.AreEqual("q", quest.QuestId);
            Assert.AreEqual(1, quest.Nodes.Count);

            var node = quest.Nodes[0] as ObjectiveNodeData;
            Assert.IsNotNull(node, "objective must be an ObjectiveNodeData");
            Assert.AreEqual("a", node.Id);
            Assert.AreEqual(ObjectiveNodeData.NodeTypeId, node.NodeType);
            Assert.AreSame(done, node.CompletionCondition);
            Assert.IsFalse(node.Required, "Optional() ⇒ not required");
        }

        [Test]
        public void Build_EmptyQuest_IsRejected()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => QuestBuilder.Create("empty").Build());
            StringAssert.Contains("[GraphQuest]", ex.Message);
        }

        [Test]
        public void Build_DuplicateObjectiveId_IsRejected()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => QuestBuilder.Create("q")
                .AddObjective("a").CompleteWhen(Flag("a"))
                .AddObjective("a").CompleteWhen(Flag("a2"))
                .Build());
            StringAssert.Contains("[GraphQuest]", ex.Message);
        }

        [Test]
        public void Build_LaysObjectivesOutByPrerequisiteDepth()
        {
            var quest = TrackGraph(QuestBuilder.Create("q")
                .AddObjective("a").CompleteWhen(Flag("a"))
                .AddObjective("b").CompleteWhen(Flag("b")).Requires("a")
                .AddObjective("c").CompleteWhen(Flag("c"))
                .AddObjective("d").CompleteWhen(Flag("d")).Requires("b", "c")
                .Build());

            Vector2 P(string id) => quest.Nodes.First(n => n.Id == id).Position;
            Assert.AreEqual(P("a").x, P("c").x, "objectives without prerequisites share the first column");
            Assert.Less(P("a").x, P("b").x, "an objective sits right of its prerequisite");
            Assert.Less(P("b").x, P("d").x, "column = longest prerequisite chain");
            Assert.AreEqual(4, quest.Nodes.Select(n => n.Position).Distinct().Count(),
                "no two objectives are stacked on the same spot in the editor");
        }
    }
}
