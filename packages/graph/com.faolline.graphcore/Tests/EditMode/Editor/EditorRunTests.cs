using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphCore.Tests
{
    /// <summary>
    /// The editor Run (outside Play): a runner that asks to be shown reports to the graph editor's canvas, and the
    /// Run panel shows the step, the choices as buttons, the history and the navigation.
    /// </summary>
    [TestFixture]
    public class EditorRunTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            GraphRunMonitor.Clear();
        }

        private BaseGraph LinearGraph(bool checkpointOnMiddle = false)
        {
            var g = ScriptableObject.CreateInstance<BaseGraph>();
            _created.Add(g);
            g.AddNode(new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId });
            g.AddNode(new StatementNodeData { Id = "m", NodeType = StatementNodeData.NodeTypeId, IsCheckpoint = checkpointOnMiddle });
            g.AddNode(new EndNodeData { Id = "e", NodeType = EndNodeData.NodeTypeId });
            g.AddEdge(new BaseEdgeData { Id = "1", FromNodeId = "s", ToNodeId = "m" });
            g.AddEdge(new BaseEdgeData { Id = "2", FromNodeId = "m", ToNodeId = "e" });
            g.EntryNodeId = "s";
            return g;
        }

        // ── Runner: shown in the editor outside Play ─────────────────────────

        [Test]
        public void ShowInEditor_RegistersTheRunForTheCanvas_DetachRemovesIt()
        {
            var g = LinearGraph();
            var hidden = new BaseRunner();
            hidden.Start(g, new BaseContext(), new NodeExecutorRegistry());
            Assert.AreEqual(0, GraphRunMonitor.Probes.Count, "outside Play, a runner is not shown unless asked");

            var shown = new BaseRunner { ShowInEditor = true };
            shown.Start(g, new BaseContext(), new NodeExecutorRegistry());
            Assert.AreEqual(1, GraphRunMonitor.Probes.Count);
            var probe = GraphRunMonitor.Probes[0];
            Assert.AreEqual("s", probe.ActiveNodeId(g));
            Assert.AreEqual(GraphRunNodeStatus.Running, probe.StatusOf(g, "s"));

            shown.Proceed();
            Assert.AreEqual(GraphRunNodeStatus.Visited, probe.StatusOf(g, "s"));
            Assert.AreEqual("m", probe.ActiveNodeId(g));

            shown.DetachEditorProbe();
            Assert.AreEqual(0, GraphRunMonitor.Probes.Count, "a stopped Run leaves the canvas");
        }

        [Test]
        public void CanGoBack_AndCanGoBackToCheckpoint_FollowTheHistory()
        {
            var runner = new BaseRunner();
            runner.Start(LinearGraph(checkpointOnMiddle: true), new BaseContext(), new NodeExecutorRegistry());
            Assert.IsFalse(runner.CanGoBack, "nothing left yet");
            Assert.IsFalse(runner.CanGoBackToCheckpoint);

            runner.Proceed();   // s → m
            Assert.IsTrue(runner.CanGoBack);
            Assert.IsFalse(runner.CanGoBackToCheckpoint, "m is current, not in the history yet");

            runner.Proceed();   // m → e
            Assert.IsTrue(runner.CanGoBackToCheckpoint, "the checkpoint m is behind");
        }

        // ── Run panel ────────────────────────────────────────────────────────

        [Test]
        public void Line_ShowsSpeakerAndText_WithContinue()
        {
            var panel = new RunPanel();
            bool continued = false;
            panel.ContinueClicked += () => continued = true;

            panel.ShowStep(new RunStepInfo { Kind = RunStepKind.Line, Speaker = "Innkeeper", Text = "Welcome back.", CanContinue = true });

            Assert.AreEqual("Welcome back.", panel.Q<Label>("run-text").text);
            Assert.AreEqual(DisplayStyle.Flex, panel.ContinueButton.style.display.value);
            Assert.IsEmpty(panel.ChoiceButtons);
            panel.PressContinue();
            Assert.IsTrue(continued);
        }

        [Test]
        public void Choice_OneButtonPerOption_UnavailableGreyedWithItsCondition()
        {
            var panel = new RunPanel();
            string chosen = null;
            panel.ChoiceClicked += id => chosen = id;

            panel.ShowStep(new RunStepInfo
            {
                Kind = RunStepKind.Choice,
                Choices =
                {
                    new RunChoiceItem { Id = "pay", Label = "Pay", Available = false, Reason = "gold ≥ 10" },
                    new RunChoiceItem { Id = "leave", Label = "Leave" }
                }
            });

            Assert.AreEqual(2, panel.ChoiceButtons.Count);
            Assert.IsFalse(panel.ChoiceButtons[0].enabledSelf, "an unavailable choice is greyed");
            StringAssert.Contains("gold ≥ 10", panel.ChoiceButtons[0].text, "with the condition that blocks it");
            Assert.IsTrue(panel.ChoiceButtons[1].enabledSelf);
            Assert.AreEqual(DisplayStyle.None, panel.ContinueButton.style.display.value);

            panel.PressChoice("pay");
            Assert.IsNull(chosen, "an unavailable choice cannot be picked");
            panel.PressChoice("leave");
            Assert.AreEqual("leave", chosen);
        }

        [Test]
        public void History_RowsGoBackToTheirStep_TheLastOneIsCurrent()
        {
            var panel = new RunPanel();
            int back = -1;
            panel.HistoryClicked += n => back = n;

            panel.SetHistory(new[]
            {
                new RunHistoryItem { Text = "Start", StepsBack = 2 },
                new RunHistoryItem { Text = "Innkeeper: Welcome", StepsBack = 1 },
                new RunHistoryItem { Text = "Choice", StepsBack = 0 }
            });

            Assert.AreEqual(3, panel.HistoryRows.Count);
            panel.PressHistoryRow(0);
            Assert.AreEqual(2, back, "the first row is two steps back");
            back = -1;
            panel.PressHistoryRow(2);
            Assert.AreEqual(-1, back, "the current step goes nowhere");
        }

        [Test]
        public void Navigation_EnablesBackAndCheckpoint()
        {
            var panel = new RunPanel();
            panel.SetNavigation(canGoBack: false, canGoToCheckpoint: true);
            var buttons = panel.Query<Button>().ToList();
            Assert.IsFalse(buttons.First(b => b.text.Contains("Back")).enabledSelf);
            Assert.IsTrue(buttons.First(b => b.text.Contains("Checkpoint")).enabledSelf);
        }
    }
}
