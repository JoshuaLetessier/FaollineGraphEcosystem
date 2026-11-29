using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.GraphQuest.Editor;

namespace Faolline.GraphQuest.Tests
{
    /// <summary>The visual quest editor: node-view dispatch, inspector binding, and the window opening.</summary>
    public sealed class QuestEditorTests : QuestTestBase
    {
        // Exposes the protected CreateNodeView for assertion.
        private sealed class ProbeGraphView : QuestGraphView
        {
            public BaseNodeView Make(BaseNodeData node) => CreateNodeView(node);
        }

        [Test]
        public void Objective_HasItsCanvasIdentity()
        {
            QuestNodeStyles.Register();
            var view = new ProbeGraphView().Make(new ObjectiveNodeData { Id = "o", NodeType = ObjectiveNodeData.NodeTypeId });
            Assert.AreEqual("OBJECTIVE", view.HeaderTag?.text);
            Assert.AreEqual(GraphIcon.Target, view.HeaderIcon.Icon);
        }

        [Test]
        public void Objective_BodySummarisesHowItCompletes()
        {
            var data = new ObjectiveNodeData
            {
                Id = "o", NodeType = ObjectiveNodeData.NodeTypeId, Description = "Find the cellar key.",
                CompletionCondition = Flag("key"), TimeLimitSeconds = 90f, RequiredPrerequisiteCount = 2, Required = false
            };
            var view = new ObjectiveNodeView(data, isEntry: true);

            var labels = view.Query<Label>(className: "fg-row-label").ToList().ConvertAll(l => l.text);
            CollectionAssert.AreEqual(new[] { "done when", "time limit", "needs" }, labels);
            var chips = view.Query<Label>(className: "fg-chip").ToList().ConvertAll(l => l.text);
            CollectionAssert.AreEquivalent(new[] { "optional", "entry" }, chips);
            Assert.AreEqual(1, view.Query<Label>(className: "fg-preview").ToList().Count);
        }

        [TestCase(-1, null)]
        [TestCase(1, "any one prerequisite")]
        [TestCase(3, "3 of its prerequisites")]
        [TestCase(0, "nothing (prerequisites ignored)")]
        public void PrerequisiteRule_ReadsTheKOfNValue(int k, string expected)
            => Assert.AreEqual(expected, ObjectiveNodeView.PrerequisiteRule(k));

        [Test]
        public void GraphView_DispatchesObjective_ToObjectiveNodeView()
        {
            var probe = new ProbeGraphView();
            var view = probe.Make(new ObjectiveNodeData { Id = "a", NodeType = ObjectiveNodeData.NodeTypeId });
            Assert.IsInstanceOf<ObjectiveNodeView>(view);
        }

        [Test]
        public void GraphView_ReturnsNull_ForUnknownNodeType()
        {
            var probe = new ProbeGraphView();
            Assert.IsNull(probe.Make(new ObjectiveNodeData { Id = "x", NodeType = "something.else" }));
        }

        [Test]
        public void Inspector_BindsObjectiveAndQuest_WithoutError()
        {
            var quest = TrackGraph(QuestBuilder.Create("q").Named("My Quest")
                .AddObjective("a").Named("Find it").Describe("Look around").CompleteWhen(Flag("a"))
                .Build());

            var inspector = new QuestNodeInspectorView();
            inspector.SetGraph(quest);

            Assert.DoesNotThrow(() => inspector.ClearInspector(), "no-selection ⇒ quest section + params");
            Assert.DoesNotThrow(() => inspector.BindNode(quest.Nodes[0]), "objective section binds");
            Assert.DoesNotThrow(() => inspector.BindNode(null), "null ⇒ back to no-selection");
        }

        [Test]
        public void EntryAndTerminal_AreDerivedFromTheTopology()
        {
            var quest = TrackGraph(QuestBuilder.Create("q")
                .AddObjective("a").CompleteWhen(Flag("a"))
                .AddObjective("b").Requires("a").CompleteWhen(Flag("b"))
                .AddObjective("c").Requires("b").CompleteWhen(Flag("c"))
                .AddObjective("side").CompleteWhen(Flag("s"))    // standalone ⇒ entry AND terminal
                .Build());

            // a: entry (no prerequisite), not terminal (b depends on it)
            Assert.IsFalse(QuestGraphView.HasPrerequisite(quest, "a"), "a is an entry");
            Assert.IsTrue(QuestGraphView.HasDependent(quest, "a"), "a is not terminal");
            // c: not entry (requires b), terminal (nothing depends on it)
            Assert.IsTrue(QuestGraphView.HasPrerequisite(quest, "c"));
            Assert.IsFalse(QuestGraphView.HasDependent(quest, "c"), "c is terminal");
            // side: both entry and terminal
            Assert.IsFalse(QuestGraphView.HasPrerequisite(quest, "side"));
            Assert.IsFalse(QuestGraphView.HasDependent(quest, "side"));
        }

        [Test]
        public void Window_Opens_AndLoadsAQuest_WithoutError()
        {
            var quest = TrackGraph(QuestBuilder.Create("q")
                .AddObjective("a").CompleteWhen(Flag("a")).Build());

            var window = new QuestGraphEditorPanel();
            window.Build();   // load into a real canvas, as the Graph Editor window does
            try
            {
                Assert.DoesNotThrow(() => window.LoadGraph(quest));
            }
            finally { window?.Teardown(); }
        }
    }
}
