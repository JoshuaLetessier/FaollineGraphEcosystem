using System.Linq;
using NUnit.Framework;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.GraphQuest.Editor;

namespace Faolline.GraphQuest.Tests
{
    /// <summary>
    /// The quest editor's Run outside Play: the quest evaluated live, objectives listed in the Run panel (an active one
    /// completable by hand), the canvas told about each state, the Context tab driving the conditions.
    /// </summary>
    public sealed class QuestRunTests : QuestTestBase
    {
        private QuestGraphEditorPanel _panel;
        private QuestGraph _quest;

        [SetUp]
        public void SetUp()
        {
            GraphRunMonitor.Clear();   // a run from another test must not answer for this quest
            _quest = TrackGraph(QuestBuilder.Create("q")
                .AddObjective("find").CompleteWhen(Flag("found"))
                .AddObjective("open").Requires("find").CompleteWhen(Flag("opened"))
                .Build());
            _panel = new QuestGraphEditorPanel();
            _panel.LoadGraph(_quest);
        }

        [TearDown]
        public void TearDown()
        {
            _panel?.StopRun();
            _panel?.Teardown();
            RunScenarios.Clear(_quest);
            GraphRunMonitor.Clear();
        }

        private RunChoiceItem Objective(string titleOrId)
            => _panel.RunPanel.CurrentStep.Choices.First(c => c.Label.Contains(titleOrId) || c.Id == titleOrId);

        private string IdOf(string title) => _quest.Nodes.OfType<ObjectiveNodeData>()
            .First(o => o.Title == title || o.Id == title).Id;

        [Test]
        public void Run_ListsTheObjectives_ActiveOnesCompletable_AndTellsTheCanvas()
        {
            _panel.RunQuest();

            Assert.IsTrue(_panel.IsRunPanelShown);
            Assert.IsTrue(Objective("find").Available, "an active objective is a button");
            Assert.IsFalse(Objective("open").Available, "a locked one is greyed");
            Assert.AreEqual("locked", Objective("open").Reason);

            Assert.AreEqual(1, GraphRunMonitor.Probes.Count, "the canvas shows the states");
            Assert.AreEqual(GraphRunNodeStatus.Available, GraphRunMonitor.Probes[0].StatusOf(_quest, IdOf("find")));
            Assert.AreEqual(GraphRunNodeStatus.Locked, GraphRunMonitor.Probes[0].StatusOf(_quest, IdOf("open")));
        }

        [Test]
        public void CompletingAnObjectiveByHand_UnlocksTheNext_AndLogsIt()
        {
            _panel.RunQuest();
            _panel.RunPanel.PressChoice(IdOf("find"));

            Assert.IsTrue(Objective("open").Available, "what it gated is now active");
            Assert.AreEqual(GraphRunNodeStatus.Completed, GraphRunMonitor.Probes[0].StatusOf(_quest, IdOf("find")));
            Assert.IsTrue(_panel.Log.Any(l => l.Contains("Completed")), "the change is logged");
        }

        [Test]
        public void ContextValues_DriveTheConditions()
        {
            _panel.RunQuest();
            _panel.RunPanel.Context.Write("found", true);
            _panel.RunPanel.Context.Write("opened", true);

            Assert.AreEqual(QuestState.Completed, _panel.Evaluator.State, "both conditions hold: the quest completes");
            Assert.AreEqual(RunStepKind.Ended, _panel.RunPanel.CurrentStep.Kind);
        }

        [Test]
        public void StartValues_AreAppliedAtTheNextRun()
        {
            _panel.RunQuest();
            _panel.RunPanel.Context.Write("found", true);
            RunScenarios.SaveFrom(_quest, "found", _panel.RunPanel.Context.Context);
            _panel.RunQuest();   // Restart: fresh context + start values

            Assert.AreEqual(QuestState.Completed, _panel.Evaluator.GetObjectiveState(IdOf("find")));
        }

        [Test]
        public void Stop_ClosesThePanel_AndTheCanvasForgetsTheRun()
        {
            _panel.RunQuest();
            _panel.StopRun();
            Assert.IsFalse(_panel.IsRunPanelShown);
            Assert.IsFalse(_panel.HasActiveSession);
            Assert.AreEqual(0, GraphRunMonitor.Probes.Count);
        }
    }
}
