using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.StarterGraph;
using Faolline.StarterGraph.Editor;
using StarterGraphAsset = Faolline.StarterGraph.StarterGraph;

namespace Faolline.GraphTest.Tests
{
    /// <summary>
    /// The starter graph editor's Run outside Play: the Run panel opens with the step, the choices as buttons
    /// (an unavailable one greyed with its condition), the history; the canvas is told about the run; Stop ends it.
    /// </summary>
    [TestFixture]
    public class StarterRunPanelTests
    {
        private sealed class Closed : BaseCondition
        {
            public override bool Evaluate(BaseContext context) => false;
            public override string ToString() => "door open";
        }

        private StarterGraphEditorPanel _panel;
        private StarterGraphAsset _graph;
        private Closed _closed;

        [SetUp]
        public void SetUp()
        {
            _closed = ScriptableObject.CreateInstance<Closed>();
            _graph = ScriptableObject.CreateInstance<StarterGraphAsset>();
            var choice = new ChoiceNodeData { Id = "c", NodeType = ChoiceNodeData.NodeTypeId };
            choice.Choices.Add(new StarterChoice { Id = "left", Label = "Go in", Condition = _closed });
            choice.Choices.Add(new StarterChoice { Id = "right", Label = "Leave" });
            _graph.AddNode(new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId });
            _graph.AddNode(choice);
            _graph.AddNode(new StarterStatementNodeData { Id = "a", NodeType = StarterStatementNodeData.NodeTypeId, Label = "Inside" });
            _graph.AddNode(new StarterStatementNodeData { Id = "b", NodeType = StarterStatementNodeData.NodeTypeId, Label = "Outside" });
            _graph.AddNode(new EndNodeData { Id = "e", NodeType = EndNodeData.NodeTypeId });
            _graph.AddEdge(new BaseEdgeData { Id = "1", FromNodeId = "s", ToNodeId = "c", PortName = "out" });
            _graph.AddEdge(new BaseEdgeData { Id = "2", FromNodeId = "c", ToNodeId = "a", PortName = "left" });
            _graph.AddEdge(new BaseEdgeData { Id = "3", FromNodeId = "c", ToNodeId = "b", PortName = "right" });
            _graph.AddEdge(new BaseEdgeData { Id = "4", FromNodeId = "a", ToNodeId = "e", PortName = "out" });
            _graph.AddEdge(new BaseEdgeData { Id = "5", FromNodeId = "b", ToNodeId = "e", PortName = "out" });
            _graph.EntryNodeId = "s";
            _panel = new StarterGraphEditorPanel();
        }

        [TearDown]
        public void TearDown()
        {
            _panel?.StopRun();
            _panel?.Teardown();
            Object.DestroyImmediate(_graph);
            Object.DestroyImmediate(_closed);
            GraphRunMonitor.Clear();
        }

        [Test]
        public void Run_OpensThePanelAtTheChoice_UnavailableChoiceGreyedWithItsCondition()
        {
            _panel.ExecuteGraph(_graph);

            Assert.IsTrue(_panel.IsRunPanelShown);
            var step = _panel.RunPanel.CurrentStep;
            Assert.AreEqual(RunStepKind.Choice, step.Kind);
            Assert.AreEqual(2, _panel.RunPanel.ChoiceButtons.Count);
            Assert.IsFalse(step.Choices[0].Available);
            Assert.AreEqual("door open", step.Choices[0].Reason);
            Assert.IsTrue(step.Choices[1].Available);
            Assert.AreEqual(1, GraphRunMonitor.Probes.Count, "the canvas is told about the run");
            Assert.AreEqual(GraphRunNodeStatus.Running, GraphRunMonitor.Probes[0].StatusOf(_graph, "c"));
        }

        [Test]
        public void PickingAChoice_RunsOn_HistoryListsTheSteps()
        {
            _panel.ExecuteGraph(_graph);
            _panel.RunPanel.PressChoice("right");

            Assert.AreEqual(RunStepKind.Ended, _panel.RunPanel.CurrentStep.Kind);
            var rows = _panel.RunPanel.HistoryRows.Select(r => r.text).ToList();
            CollectionAssert.Contains(rows, "Outside");
            Assert.AreEqual(4, rows.Count, "start, choice, Outside, end");
        }

        [Test]
        public void HistoryRow_GoesBackToThatStep()
        {
            _panel.ExecuteGraph(_graph);
            _panel.RunPanel.PressChoice("right");   // … → Outside → End

            _panel.RunPanel.PressHistoryRow(1);      // back to the choice
            Assert.AreEqual(RunStepKind.Choice, _panel.RunPanel.CurrentStep.Kind);
            Assert.AreEqual(2, _panel.RunPanel.HistoryRows.Count, "the steps after it are gone");
        }

        [Test]
        public void Stop_ClosesThePanel_AndTheCanvasForgetsTheRun()
        {
            _panel.ExecuteGraph(_graph);
            _panel.StopRun();

            Assert.IsFalse(_panel.IsRunPanelShown);
            Assert.IsFalse(_panel.HasActiveSession);
            Assert.AreEqual(0, GraphRunMonitor.Probes.Count);
        }

        // ── Context tab: live values, signals, start values ─────────────────

        private sealed class DoorOpen : BaseCondition
        {
            public override bool Evaluate(BaseContext context) => context.TryGet<bool>("door", out var open) && open;
        }

        [Test]
        public void EditingAValue_MakesAChoiceAvailable_AndBackRestoresIt()
        {
            var door = ScriptableObject.CreateInstance<DoorOpen>();
            try
            {
                ((ChoiceNodeData)_graph.Nodes[1]).Choices[0].Condition = door;
                _panel.ExecuteGraph(_graph);
                Assert.IsFalse(_panel.RunPanel.CurrentStep.Choices[0].Available);

                _panel.RunPanel.Context.Write("door", true);
                Assert.IsTrue(_panel.RunPanel.CurrentStep.Choices[0].Available, "re-checked at once");

                _panel.RunPanel.PressChoice("left");
                Assert.IsTrue(_panel.EnteredNodes.Any(n => n.Id == "a"), "the newly available branch is taken");
            }
            finally { Object.DestroyImmediate(door); }
        }

        [Test]
        public void RaisingTheAwaitedSignal_ResumesTheRun()
        {
            ((StarterStatementNodeData)_graph.Nodes[3]).AwaitSignalName = "go";   // "Outside" waits for go
            _panel.ExecuteGraph(_graph);
            _panel.RunPanel.PressChoice("right");
            Assert.AreEqual(RunStepKind.Waiting, _panel.RunPanel.CurrentStep.Kind);
            CollectionAssert.Contains(_panel.RunPanel.Context.AwaitedSignals.ToList(), "go");

            _panel.RaiseSignal("go");
            Assert.AreEqual(RunStepKind.Ended, _panel.RunPanel.CurrentStep.Kind);
        }

        [Test]
        public void StartValues_AreAppliedAtTheNextRun()
        {
            var door = ScriptableObject.CreateInstance<DoorOpen>();
            try
            {
                ((ChoiceNodeData)_graph.Nodes[1]).Choices[0].Condition = door;
                _panel.ExecuteGraph(_graph);
                _panel.RunPanel.Context.Write("door", true);
                RunScenarios.SaveFrom(_graph, "door open", _panel.RunPanel.Context.Context);

                _panel.ExecuteGraph(_graph);   // Restart
                Assert.IsTrue(_panel.RunPanel.CurrentStep.Choices[0].Available, "the start values opened the door");
            }
            finally
            {
                RunScenarios.Clear(_graph);
                Object.DestroyImmediate(door);
            }
        }

        [Test]
        public void Restart_ReplacesTheRun_OnlyOneShownOnTheCanvas()
        {
            _panel.ExecuteGraph(_graph);
            _panel.ExecuteGraph(_graph);
            Assert.AreEqual(1, GraphRunMonitor.Probes.Count, "the previous run left the canvas");
        }
    }
}
