using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphCore.Tests
{
    /// <summary>The Run panel's Context tab (live values) and the start values saved per graph in local prefs.</summary>
    [TestFixture]
    public class RunContextTests
    {
        private BaseGraph _graph;

        [SetUp]
        public void SetUp()
        {
            _graph = ScriptableObject.CreateInstance<BaseGraph>();
            _graph.name = "RunContextTests_" + System.Guid.NewGuid().ToString("N");   // its own prefs key
        }

        [TearDown]
        public void TearDown()
        {
            RunScenarios.Clear(_graph);
            Object.DestroyImmediate(_graph);
        }

        // ── Start values ─────────────────────────────────────────────────────

        [Test]
        public void StartValues_SavedFromAContext_AppliedToANewOne()
        {
            var ctx = new BaseContext();
            ctx.Set("gold", 12);
            ctx.Set("door", true);
            ctx.Set("ratio", 0.5f);
            ctx.Set("mood", "angry");
            ctx.AddToCollection("bag", "key");
            ctx.AddToCollection("bag", "coin", 3);

            RunScenarios.SaveFrom(_graph, "rich", ctx);
            CollectionAssert.AreEqual(new[] { "rich" }, RunScenarios.Names(_graph));
            Assert.AreEqual("rich", RunScenarios.Selected(_graph), "a saved scenario is selected");

            var fresh = new BaseContext();
            fresh.Set("gold", 0);
            Assert.AreEqual("rich", RunScenarios.ApplySelected(_graph, fresh));
            Assert.AreEqual(12, fresh.Get<int>("gold"));
            Assert.IsTrue(fresh.Get<bool>("door"));
            Assert.AreEqual(0.5f, fresh.Get<float>("ratio"));
            Assert.AreEqual("angry", fresh.Get<string>("mood"));
            Assert.AreEqual(3, fresh.CollectionItemCount("bag", "coin"));
            Assert.IsTrue(fresh.CollectionContains("bag", "key"));
        }

        [Test]
        public void StartValues_NoneSelected_LeaveTheContextAlone_DeleteForgets()
        {
            var ctx = new BaseContext();
            ctx.Set("gold", 5);
            RunScenarios.SaveFrom(_graph, "poor", ctx);
            RunScenarios.Select(_graph, null);

            var fresh = new BaseContext();
            Assert.IsNull(RunScenarios.ApplySelected(_graph, fresh));
            Assert.IsFalse(fresh.Has("gold"));

            RunScenarios.Select(_graph, "poor");
            RunScenarios.Delete(_graph, "poor");
            Assert.IsEmpty(RunScenarios.Names(_graph));
            Assert.IsNull(RunScenarios.Selected(_graph));
        }

        // ── Context tab ──────────────────────────────────────────────────────

        [Test]
        public void ContextTab_ListsAndEditsTheRunsValues()
        {
            var ctx = new BaseContext();
            ctx.Set("door", false);
            ctx.Set("gold", 3);
            ctx.AddToCollection("bag", "key");
            var view = new RunContextView();
            int edits = 0;
            view.ValueEdited += () => edits++;
            view.Bind(ctx, _graph, null);

            Assert.IsNotNull(view.Q<Toggle>("var-door"), "a bool shows as a toggle");
            Assert.IsNotNull(view.Q<IntegerField>("var-gold"));

            view.Write("door", true);
            Assert.IsTrue(ctx.Get<bool>("door"), "the edit goes into the run's context");
            view.AddItem("bag", "coin");
            view.RemoveItem("bag", "key");
            Assert.IsTrue(ctx.CollectionContains("bag", "coin"));
            Assert.IsFalse(ctx.CollectionContains("bag", "key"));
            Assert.AreEqual(3, edits, "each edit tells the lib (it re-shows the step)");
        }

        [Test]
        public void ContextTab_OffersTheSignalsTheNodeWaitsFor()
        {
            var view = new RunContextView();
            var node = new StatementNodeData { Id = "w", AwaitSignalName = "door_opened" };
            view.Bind(new BaseContext(), _graph, node);
            CollectionAssert.AreEqual(new[] { "door_opened" }, view.AwaitedSignals.ToArray());
        }

        [Test]
        public void RunPanel_HasHistoryAndContextTabs()
        {
            var panel = new RunPanel();
            Assert.IsFalse(panel.IsContextTabShown, "History first");
            panel.ShowContextTab(true);
            Assert.IsTrue(panel.IsContextTabShown);
            Assert.AreEqual(DisplayStyle.Flex, panel.Context.style.display.value);
        }
    }
}
