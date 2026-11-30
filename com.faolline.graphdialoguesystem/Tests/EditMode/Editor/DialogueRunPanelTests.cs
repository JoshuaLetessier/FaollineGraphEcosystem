using NUnit.Framework;
using UnityEngine;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.GraphDialogue.Editor;

namespace Faolline.GraphDialogue.Tests
{
    /// <summary>The dialogue editor's Run outside Play: the Run panel shows the line, then the choices as buttons.</summary>
    public class DialogueRunPanelTests
    {
        private DialogueGraphEditorPanel _panel;
        private DialogueGraph _graph;

        [SetUp]
        public void SetUp()
        {
            _graph = ScriptableObject.CreateInstance<DialogueGraph>();
            var c = new ChoiceNodeData { Id = "c", NodeType = ChoiceNodeData.NodeTypeId };
            c.Choices.Add(new DialogueChoice { Id = "a" });
            c.Choices.Add(new DialogueChoice { Id = "b" });
            _graph.AddNode(new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId });
            _graph.AddNode(new DialogueLineNodeData { Id = "l", NodeType = DialogueLineNodeData.NodeTypeId, SpeakerKey = "innkeeper" });
            _graph.AddNode(c);
            _graph.AddNode(new EndNodeData { Id = "e", NodeType = EndNodeData.NodeTypeId });
            _graph.AddEdge(new BaseEdgeData { Id = "1", FromNodeId = "s", ToNodeId = "l", PortName = "out" });
            _graph.AddEdge(new BaseEdgeData { Id = "2", FromNodeId = "l", ToNodeId = "c", PortName = "out" });
            _graph.AddEdge(new BaseEdgeData { Id = "3", FromNodeId = "c", ToNodeId = "e", PortName = "a" });
            _graph.AddEdge(new BaseEdgeData { Id = "4", FromNodeId = "c", ToNodeId = "e", PortName = "b" });
            _graph.EntryNodeId = "s";
            _panel = new DialogueGraphEditorPanel();
            _panel.LoadGraph(_graph);
        }

        [TearDown]
        public void TearDown()
        {
            _panel?.StopRun();
            _panel?.Teardown();
            Object.DestroyImmediate(_graph);
            GraphRunMonitor.Clear();
        }

        [Test]
        public void Run_ShowsTheLine_ThenTheChoicesAsButtons_ThenTheEnd()
        {
            _panel.RunGraph();
            Assert.IsTrue(_panel.IsRunPanelShown);
            var line = _panel.RunPanel.CurrentStep;
            Assert.AreEqual(RunStepKind.Line, line.Kind);
            Assert.IsTrue(line.CanContinue);
            Assert.IsFalse(string.IsNullOrEmpty(line.Speaker), "the speaker is shown");

            _panel.RunPanel.PressContinue();
            Assert.AreEqual(RunStepKind.Choice, _panel.RunPanel.CurrentStep.Kind);
            Assert.AreEqual(2, _panel.RunPanel.ChoiceButtons.Count);

            _panel.RunPanel.PressChoice("b");
            Assert.AreEqual(RunStepKind.Ended, _panel.RunPanel.CurrentStep.Kind);
            Assert.AreEqual(2, _panel.RunPanel.HistoryRows.Count, "the line and the choice");
        }

        [Test]
        public void Back_FromTheChoice_ShowsTheLineAgain_WithoutDuplicatingIt()
        {
            _panel.RunGraph();
            _panel.RunPanel.PressContinue();   // at the choice
            _panel.Back();

            Assert.AreEqual(RunStepKind.Line, _panel.RunPanel.CurrentStep.Kind);
            Assert.AreEqual(1, _panel.RunPanel.HistoryRows.Count);
        }

        private sealed class DoorOpen : BaseCondition
        {
            public override bool Evaluate(BaseContext context) => context.TryGet<bool>("door", out var open) && open;
        }

        [Test]
        public void EditingAValue_ReChecksTheChoice()
        {
            var door = ScriptableObject.CreateInstance<DoorOpen>();
            try
            {
                ((ChoiceNodeData)_graph.Nodes[2]).Choices[0].Condition = door;
                _panel.RunGraph();
                _panel.RunPanel.PressContinue();   // at the choice
                Assert.IsFalse(_panel.RunPanel.CurrentStep.Choices[0].Available);

                _panel.RunPanel.Context.Write("door", true);
                Assert.IsTrue(_panel.RunPanel.CurrentStep.Choices[0].Available, "the player re-resolved the choice");
                _panel.RunPanel.PressChoice("a");
                Assert.AreEqual(RunStepKind.Ended, _panel.RunPanel.CurrentStep.Kind, "and accepts the newly available option");
            }
            finally { Object.DestroyImmediate(door); }
        }

        [Test]
        public void Stop_ClosesThePanel()
        {
            _panel.RunGraph();
            _panel.StopRun();
            Assert.IsFalse(_panel.IsRunPanelShown);
            Assert.AreEqual(0, GraphRunMonitor.Probes.Count);
        }
    }
}
