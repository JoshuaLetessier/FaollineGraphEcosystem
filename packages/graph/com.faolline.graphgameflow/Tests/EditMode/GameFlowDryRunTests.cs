using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.GraphGameFlow.Editor;

namespace Faolline.GraphGameFlow.Tests
{
    /// <summary>
    /// The game flow editor's Run "à sec" (outside Play): scene loads simulated and recorded, auto-advance until a
    /// signal wait (raised from the Context tab), a choice (buttons) or a timed wait (Continue skips it); the canvas is
    /// told about the run; Stop ends it.
    /// </summary>
    public class GameFlowDryRunTests
    {
        private readonly List<Object> _so = new List<Object>();
        private GameFlowGraphEditorPanel _panel;
        private GameFlowGraph _graph;

        [SetUp]
        public void SetUp()
        {
            GraphRunMonitor.Clear();
            var load = ScriptableObject.CreateInstance<LoadSceneAction>();
            load.SceneName = "Tavern";
            load.Mode = LoadSceneMode.Single;
            _so.Add(load);

            _graph = ScriptableObject.CreateInstance<GameFlowGraph>();
            _so.Add(_graph);
            var enter = new StatementNodeData { Id = "enter", NodeType = StatementNodeData.NodeTypeId, Title = "Enter the tavern" };
            enter.OnEnterActions.Add(load);
            var wait = new StatementNodeData { Id = "wait", NodeType = StatementNodeData.NodeTypeId, Title = "Wait for the tavern", AwaitSignalName = "tavern_ready" };
            var pause = new StatementNodeData { Id = "pause", NodeType = StatementNodeData.NodeTypeId, Title = "Short pause", WaitDuration = 3f };
            var choice = new ChoiceNodeData { Id = "c", NodeType = ChoiceNodeData.NodeTypeId, Title = "Stay?" };
            choice.Choices.Add(new BaseChoice { Id = "stay", Title = "Stay" });
            choice.Choices.Add(new BaseChoice { Id = "leave", Title = "Leave" });
            _graph.AddNode(new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId });
            _graph.AddNode(enter);
            _graph.AddNode(wait);
            _graph.AddNode(pause);
            _graph.AddNode(choice);
            _graph.AddNode(new EndNodeData { Id = "e1", NodeType = EndNodeData.NodeTypeId });
            _graph.AddNode(new EndNodeData { Id = "e2", NodeType = EndNodeData.NodeTypeId, EndReason = EndReason.Cancelled });
            _graph.AddEdge(new BaseEdgeData { Id = "1", FromNodeId = "s", ToNodeId = "enter" });
            _graph.AddEdge(new BaseEdgeData { Id = "2", FromNodeId = "enter", ToNodeId = "wait" });
            _graph.AddEdge(new BaseEdgeData { Id = "3", FromNodeId = "wait", ToNodeId = "pause" });
            _graph.AddEdge(new BaseEdgeData { Id = "4", FromNodeId = "pause", ToNodeId = "c" });
            _graph.AddEdge(new BaseEdgeData { Id = "5", FromNodeId = "c", ToNodeId = "e1", PortName = "stay" });
            _graph.AddEdge(new BaseEdgeData { Id = "6", FromNodeId = "c", ToNodeId = "e2", PortName = "leave" });
            _graph.EntryNodeId = "s";

            _panel = new GameFlowGraphEditorPanel();
            _panel.LoadGraph(_graph);
        }

        [TearDown]
        public void TearDown()
        {
            _panel?.Teardown();   // ends the Run too
            foreach (var o in _so) if (o) Object.DestroyImmediate(o);
            _so.Clear();
            GraphRunMonitor.Clear();
        }

        [Test]
        public void Run_SimulatesTheSceneLoad_AndStopsAtTheSignalWait()
        {
            _panel.RunFlow();

            CollectionAssert.AreEqual(new[] { "Load Tavern" }, _panel.Scenes.Log.ToArray(), "recorded, nothing loaded");
            Assert.IsTrue(_panel.Context.IsSceneLoaded("Tavern"), "the flow sees the scene as loaded");
            Assert.AreEqual(RunStepKind.Waiting, _panel.RunPanel.CurrentStep.Kind);
            CollectionAssert.Contains(_panel.RunPanel.Context.AwaitedSignals.ToList(), "tavern_ready");
            StringAssert.Contains("Tavern", _panel.RunPanel.CurrentStep.Caption, "the loaded scenes are shown");
            Assert.AreEqual(1, GraphRunMonitor.Probes.Count, "the canvas follows the run");
        }

        [Test]
        public void RaisingTheSignal_SkippingTheWait_ThenChoosing_RunsToTheEnd()
        {
            _panel.RunFlow();
            _panel.RaiseSignal("tavern_ready");
            Assert.AreEqual(RunStepKind.Waiting, _panel.RunPanel.CurrentStep.Kind, "now the timed pause");
            Assert.IsTrue(_panel.RunPanel.CurrentStep.CanContinue, "Continue skips a timed wait");

            _panel.RunPanel.PressContinue();
            Assert.AreEqual(RunStepKind.Choice, _panel.RunPanel.CurrentStep.Kind);
            Assert.AreEqual(2, _panel.RunPanel.ChoiceButtons.Count);

            _panel.RunPanel.PressChoice("leave");
            Assert.AreEqual(RunStepKind.Ended, _panel.RunPanel.CurrentStep.Kind);
            StringAssert.Contains("Cancelled", _panel.RunPanel.CurrentStep.Text);
        }

        [Test]
        public void HistoryRow_GoesBackToTheChoice()
        {
            _panel.RunFlow();
            _panel.RaiseSignal("tavern_ready");
            _panel.RunPanel.PressContinue();
            _panel.RunPanel.PressChoice("stay");

            var rows = _panel.RunPanel.HistoryRows.Select(r => r.text).ToList();
            int choiceRow = rows.IndexOf("Stay?");
            Assert.GreaterOrEqual(choiceRow, 0, "the choice is in the history");
            _panel.RunPanel.PressHistoryRow(choiceRow);
            Assert.AreEqual(RunStepKind.Choice, _panel.RunPanel.CurrentStep.Kind);
        }

        [Test]
        public void SimulatedLoad_DoesNotWaitForUnitysSceneEvent()
        {
            var additive = ScriptableObject.CreateInstance<LoadSceneAction>();
            _so.Add(additive);
            additive.SceneName = "Overlay";
            additive.Mode = LoadSceneMode.Additive;
            additive.SetActiveOnLoad = true;
            var context = new GameFlowContext();
            var loader = new DryRunSceneLoader(context);
            context.SceneLoader = loader;

            additive.Execute(context);
            Assert.IsTrue(context.IsSceneLoaded("Overlay"));
            Assert.IsInstanceOf<ISimulatedSceneLoader>(loader);
        }

        [Test]
        public void Stop_ClosesThePanel_AndTheCanvasForgetsTheRun()
        {
            _panel.RunFlow();
            _panel.StopRun();
            Assert.IsFalse(_panel.IsRunPanelShown);
            Assert.IsFalse(_panel.HasActiveSession);
            Assert.AreEqual(0, GraphRunMonitor.Probes.Count);
        }
    }
}
