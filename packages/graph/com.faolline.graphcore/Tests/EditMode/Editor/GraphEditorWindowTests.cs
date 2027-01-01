using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphCore.Tests
{
    /// <summary>
    /// The unified Graph Editor window: one tab per graph, a breadcrumb for SubGraph/GraphLink descents in the same
    /// tab, the "Open graph" screen when nothing is open, and the open tabs surviving a domain reload.
    /// </summary>
    public class GraphEditorWindowTests
    {
        private sealed class GraphA : BaseGraph { }
        private sealed class GraphB : BaseGraph { }
        private sealed class GraphWithoutPanel : BaseGraph { }

        // A node pointing at another graph, like a SubGraph node: double-click opens its target.
        private sealed class LinkNodeView : BaseNodeView
        {
            public LinkNodeView(SubGraphNodeData data) { Initialize(data); }
            protected override void OnBuildView() { }
            protected override bool OpensLinkedGraph => true;
            protected override BaseGraph LinkedGraph => (NodeData as SubGraphNodeData)?.TargetGraph;
        }

        private sealed class StubGraphView : BaseGraphView
        {
            protected override BaseNodeView CreateNodeView(BaseNodeData node) =>
                node is SubGraphNodeData sub ? new LinkNodeView(sub) : null;
            protected override BaseEdgeView CreateEdgeView(BaseEdgeData edge) => null;
        }

        private sealed class PanelA : GraphEditorPanel { protected override BaseGraphView CreateGraphView() => new StubGraphView(); }
        private sealed class PanelB : GraphEditorPanel { protected override BaseGraphView CreateGraphView() => new StubGraphView(); }

        private GraphEditorWindow _window;
        private readonly List<Object> _objects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            GraphEditorWindowRegistry.RegisterPanel(typeof(GraphA), () => new PanelA());
            GraphEditorWindowRegistry.RegisterPanel(typeof(GraphB), () => new PanelB());
            _window = ScriptableObject.CreateInstance<GraphEditorWindow>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_window != null) Object.DestroyImmediate(_window);
            foreach (var o in _objects) if (o) Object.DestroyImmediate(o);
            _objects.Clear();
            GraphEditorWindowRegistry.UnregisterPanel(typeof(GraphA));
            GraphEditorWindowRegistry.UnregisterPanel(typeof(GraphB));
        }

        private T Graph<T>(string name) where T : BaseGraph
        {
            var g = ScriptableObject.CreateInstance<T>();
            g.name = name;
            _objects.Add(g);
            return g;
        }

        [Test]
        public void NothingOpen_ShowsTheOpenGraphScreen()
        {
            Assert.IsTrue(_window.IsShowingEmptyState);
            Assert.AreEqual(0, _window.TabCount);
            Assert.IsNull(_window.ActiveGraph);
            Assert.IsNotNull(_window.rootVisualElement.Q("open-graph"), "the Open graph… button is on screen");
        }

        [Test]
        public void OpenGraph_AddsATab_WithThePanelRegisteredForItsType()
        {
            var a = Graph<GraphA>("A");
            _window.OpenGraph(a);

            Assert.IsFalse(_window.IsShowingEmptyState);
            Assert.AreEqual(1, _window.TabCount);
            Assert.AreSame(a, _window.ActiveGraph);
            Assert.IsInstanceOf<PanelA>(_window.ActivePanel);
            Assert.AreSame(a, _window.ActivePanel.LoadedGraph);
        }

        [Test]
        public void OpeningTheSameGraphAgain_ActivatesItsTab_InsteadOfADuplicate()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);
            _window.OpenGraph(a);

            Assert.AreEqual(2, _window.TabCount, "one tab per graph");
            Assert.AreEqual(0, _window.ActiveTabIndex);
            Assert.AreSame(a, _window.ActiveGraph);
        }

        [Test]
        public void DifferentGraphTypes_ShareTheWindow_EachWithItsOwnPanel()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);

            Assert.IsInstanceOf<PanelB>(_window.ActivePanel);
            _window.ActivateTab(0);
            Assert.IsInstanceOf<PanelA>(_window.ActivePanel);
            Assert.AreSame(a, _window.ActivePanel.LoadedGraph);
        }

        [Test]
        public void LinkedGraphFromTheCanvas_DescendsInTheSameTab_AndTheBreadcrumbWalksBack()
        {
            var a = Graph<GraphA>("Main");
            var b = Graph<GraphB>("Sub");
            _window.OpenGraph(a);

            _window.ActivePanel.GraphView.OpenLinkedGraph(b);   // what a SubGraph / GraphLink double-click does

            Assert.AreEqual(1, _window.TabCount, "no new tab");
            CollectionAssert.AreEqual(new BaseGraph[] { a, b }, _window.Breadcrumb.ToArray());
            Assert.IsInstanceOf<PanelB>(_window.ActivePanel, "the panel follows the linked graph's type");

            _window.NavigateTo(0);
            CollectionAssert.AreEqual(new BaseGraph[] { a }, _window.Breadcrumb.ToArray());
            Assert.IsInstanceOf<PanelA>(_window.ActivePanel);
            Assert.AreSame(a, _window.ActivePanel.LoadedGraph);
        }

        [Test]
        public void NavigatingToACrumbAlreadyInTheTab_WalksBack_InsteadOfStackingACycle()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.NavigateInto(b);
            _window.NavigateInto(a);

            CollectionAssert.AreEqual(new BaseGraph[] { a }, _window.Breadcrumb.ToArray());
        }

        [Test]
        public void ClosingTheLastTab_BringsBackTheOpenGraphScreen()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);

            _window.CloseTab(1);
            Assert.AreEqual(1, _window.TabCount);
            Assert.AreSame(a, _window.ActiveGraph);

            _window.CloseTab(0);
            Assert.IsTrue(_window.IsShowingEmptyState);
            Assert.AreEqual(-1, _window.ActiveTabIndex);
            Assert.IsNull(_window.ActivePanel);
        }

        [Test]
        public void ClosingATabBeforeTheActiveOne_KeepsShowingTheSameGraph()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);   // active = 1

            _window.CloseTab(0);
            Assert.AreSame(b, _window.ActiveGraph);
            Assert.AreEqual(0, _window.ActiveTabIndex);
        }

        [Test]
        public void AGraphTypeWithoutAPanel_IsNotOpened()
        {
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no panel registered"));
            _window.OpenGraph(Graph<GraphWithoutPanel>("X"));
            Assert.AreEqual(0, _window.TabCount);
        }

        [Test]
        public void TabsAndBreadcrumb_SurviveADomainReload()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            var c = Graph<GraphA>("C");
            _window.OpenGraph(a);
            _window.NavigateInto(b);
            _window.OpenGraph(c);
            _window.ActivateTab(0);

            // What Unity does around a domain reload: OnDisable tears the UI down, OnEnable rebuilds it from the
            // serialized tab state.
            Invoke("OnDisable");
            Invoke("OnEnable");

            Assert.AreEqual(2, _window.TabCount);
            Assert.AreEqual(0, _window.ActiveTabIndex);
            CollectionAssert.AreEqual(new BaseGraph[] { a, b }, _window.Breadcrumb.ToArray());
            Assert.IsInstanceOf<PanelB>(_window.ActivePanel);
            Assert.AreSame(b, _window.ActivePanel.LoadedGraph, "the shown panel is rebuilt and reloaded");
        }

        // ── Split (two zones) ────────────────────────────────────────────────

        [Test]
        public void SplitRight_MovesTheTabToASecondZone_SideBySide()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);

            _window.SplitTab(1, vertical: false);

            Assert.AreEqual(2, _window.GroupCount);
            Assert.IsFalse(_window.IsSplitVertical);
            CollectionAssert.AreEqual(new BaseGraph[] { a }, _window.GraphsInGroup(0));
            CollectionAssert.AreEqual(new BaseGraph[] { b }, _window.GraphsInGroup(1));
            Assert.AreEqual(1, _window.FocusedGroupIndex, "the moved tab's zone gets the focus");
            Assert.AreSame(b, _window.ActivePanel.LoadedGraph);
            Assert.IsNotNull(_window.rootVisualElement.Q<TwoPaneSplitView>("graph-editor-split"));
        }

        [Test]
        public void SplitDown_StacksTheZones()
        {
            _window.OpenGraph(Graph<GraphA>("A"));
            _window.OpenGraph(Graph<GraphB>("B"));
            _window.SplitTab(0, vertical: true);
            Assert.AreEqual(2, _window.GroupCount);
            Assert.IsTrue(_window.IsSplitVertical);
        }

        [Test]
        public void SplitRight_ThenSplitDownOnTheZonesOnlyTab_StacksTheZones_InsteadOfCollapsing()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);
            _window.SplitTab(1, vertical: false);   // zone 1 = B alone, focused

            _window.SplitTab(0, vertical: true);

            Assert.AreEqual(2, _window.GroupCount, "still split");
            Assert.IsTrue(_window.IsSplitVertical, "now stacked");
            CollectionAssert.AreEqual(new BaseGraph[] { a }, _window.GraphsInGroup(0));
            CollectionAssert.AreEqual(new BaseGraph[] { b }, _window.GraphsInGroup(1));
        }

        [Test]
        public void SplitDown_OnATabSharingItsZone_MovesItToTheOtherZone_Stacked()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            var c = Graph<GraphA>("C");
            _window.OpenGraph(a);
            _window.OpenGraph(b);
            _window.OpenGraph(c);
            _window.SplitTab(2, vertical: false);   // zone 0 = A, B ; zone 1 = C
            _window.FocusGroup(0);

            _window.SplitTab(1, vertical: true);    // B → zone 1, stacked

            Assert.IsTrue(_window.IsSplitVertical);
            CollectionAssert.AreEqual(new BaseGraph[] { a }, _window.GraphsInGroup(0));
            CollectionAssert.AreEqual(new BaseGraph[] { c, b }, _window.GraphsInGroup(1));
        }

        [Test]
        public void TheOnlyTab_CannotBeSplitOff()
        {
            _window.OpenGraph(Graph<GraphA>("A"));
            _window.SplitTab(0, vertical: false);
            Assert.AreEqual(1, _window.GroupCount, "a zone keeps at least one tab");
        }

        [Test]
        public void MovingTheLastTabOfAZone_CollapsesTheSplit()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);
            _window.SplitTab(1, vertical: false);   // focus = zone 1 (B)

            _window.MoveTabToOtherGroup(0);

            Assert.AreEqual(1, _window.GroupCount);
            CollectionAssert.AreEqual(new BaseGraph[] { a, b }, _window.GraphsInGroup(0));
            Assert.AreSame(b, _window.ActiveGraph);
        }

        [Test]
        public void ClosingTheLastTabOfAZone_CollapsesTheSplit()
        {
            var a = Graph<GraphA>("A");
            _window.OpenGraph(a);
            _window.OpenGraph(Graph<GraphB>("B"));
            _window.SplitTab(1, vertical: false);

            _window.CloseTab(0);   // zone 1's only tab

            Assert.AreEqual(1, _window.GroupCount);
            Assert.AreSame(a, _window.ActiveGraph);
            Assert.IsFalse(_window.IsShowingEmptyState);
        }

        [Test]
        public void OpeningAGraphShownInTheOtherZone_FocusesThatZone()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);
            _window.SplitTab(1, vertical: false);

            _window.OpenGraph(a);

            Assert.AreEqual(0, _window.FocusedGroupIndex);
            Assert.AreSame(a, _window.ActiveGraph);
            Assert.AreEqual(2, _window.GroupCount, "no duplicate tab, no new zone");
        }

        [Test]
        public void NewGraphs_OpenInTheFocusedZone()
        {
            _window.OpenGraph(Graph<GraphA>("A"));
            _window.OpenGraph(Graph<GraphB>("B"));
            _window.SplitTab(1, vertical: false);
            _window.FocusGroup(0);

            var c = Graph<GraphB>("C");
            _window.OpenGraph(c);

            Assert.AreEqual(2, _window.GraphsInGroup(0).Count);
            Assert.AreSame(c, _window.GraphsInGroup(0)[1]);
        }

        [Test]
        public void ALinkedGraph_DescendsInTheZoneItWasOpenedFrom()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            var sub = Graph<GraphA>("Sub");
            _window.OpenGraph(a);
            _window.OpenGraph(b);
            _window.SplitTab(1, vertical: false);
            _window.FocusGroup(0);
            var zone0Panel = _window.ActivePanel;
            _window.FocusGroup(1);

            zone0Panel.GraphView.OpenLinkedGraph(sub);   // a node of zone 0, while zone 1 had the focus

            Assert.AreEqual(0, _window.FocusedGroupIndex);
            CollectionAssert.AreEqual(new BaseGraph[] { a, sub }, _window.Breadcrumb.ToArray());
            CollectionAssert.AreEqual(new BaseGraph[] { b }, _window.GraphsInGroup(1), "zone 1 untouched");
        }

        [Test]
        public void Unsplit_GathersEveryTabInOneZone()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);
            _window.SplitTab(1, vertical: false);

            _window.Unsplit();

            Assert.AreEqual(1, _window.GroupCount);
            CollectionAssert.AreEqual(new BaseGraph[] { a, b }, _window.GraphsInGroup(0));
        }

        [Test]
        public void AfterUnsplit_TheZoneFillsTheWindowAgain()
        {
            _window.OpenGraph(Graph<GraphA>("A"));
            _window.OpenGraph(Graph<GraphB>("B"));
            _window.SplitTab(1, vertical: true);
            // What the split view does to its fixed pane once laid out (pinned height, no grow/shrink).
            foreach (var zone in _window.rootVisualElement.Query("graph-editor-group").ToList())
            {
                zone.style.height = 250f;
                zone.style.flexGrow = 0f;
                zone.style.flexShrink = 0f;
            }

            _window.Unsplit();

            var only = _window.rootVisualElement.Q("graph-editor-group");
            Assert.AreEqual(StyleKeyword.Null, only.style.height.keyword, "no pinned height left over from the split");
            Assert.AreEqual(1f, only.style.flexGrow.value, "the zone grows to fill the window");
            Assert.AreEqual(1f, only.style.flexShrink.value);
        }

        [Test]
        public void CloseOthers_AndCloseAll()
        {
            var b = Graph<GraphB>("B");
            _window.OpenGraph(Graph<GraphA>("A"));
            _window.OpenGraph(b);
            _window.OpenGraph(Graph<GraphA>("C"));

            _window.CloseOtherTabs(1);
            CollectionAssert.AreEqual(new BaseGraph[] { b }, _window.GraphsInGroup(0));

            _window.CloseAllTabs();
            Assert.IsTrue(_window.IsShowingEmptyState);
        }

        [Test]
        public void TheSplit_SurvivesADomainReload()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            _window.OpenGraph(a);
            _window.OpenGraph(b);
            _window.SplitTab(1, vertical: true);

            Invoke("OnDisable");
            Invoke("OnEnable");

            Assert.AreEqual(2, _window.GroupCount);
            Assert.IsTrue(_window.IsSplitVertical);
            CollectionAssert.AreEqual(new BaseGraph[] { b }, _window.GraphsInGroup(1));
            Assert.AreSame(b, _window.ActivePanel.LoadedGraph);
        }

        [Test]
        public void MoveToNewWindow_HandsTheTabAndItsBreadcrumbToAnotherGraphEditor()
        {
            var a = Graph<GraphA>("A");
            var b = Graph<GraphB>("B");
            var sub = Graph<GraphA>("Sub");
            _window.OpenGraph(a);
            _window.OpenGraph(b);
            _window.NavigateInto(sub);   // tab 1 = B › Sub

            var other = _window.MoveTabToNewWindow(1);
            try
            {
                CollectionAssert.AreEqual(new BaseGraph[] { a }, _window.GraphsInGroup(0));
                Assert.IsTrue(other.ContainsGraph(sub));
                CollectionAssert.AreEqual(new BaseGraph[] { b, sub }, other.Breadcrumb.ToArray());
            }
            finally { other.Close(); }
        }

        // ── Double-click on a linked-graph node ──────────────────────────────

        [Test]
        public void DoubleClickingALinkedGraphNode_DescendsIntoItsTarget()
        {
            var main = Graph<GraphA>("Main");
            var sub = Graph<GraphB>("Sub");
            main.AddNode(new SubGraphNodeData { Id = "n", NodeType = SubGraphNodeData.NodeTypeId, TargetGraph = sub });
            _window.OpenGraph(main);
            var node = _window.ActivePanel.GraphView.nodes.ToList().OfType<LinkNodeView>().Single();

            // The pointer events a real double-click produces (dispatched trickle → target → bubble). Without a panel
            // (window never shown) events cannot be dispatched: fall back to the node's public entry point.
            if (node.panel == null) node.OpenLinkedGraph();
            else
                foreach (var count in new[] { 1, 2 })
                {
                    var imgui = new Event { type = EventType.MouseDown, button = 0, clickCount = count };
                    using (var down = PointerDownEvent.GetPooled(imgui)) { down.target = node; node.SendEvent(down); }
                }

            CollectionAssert.AreEqual(new BaseGraph[] { main, sub }, _window.Breadcrumb.ToArray());
        }

        private void Invoke(string method) =>
            typeof(GraphEditorWindow).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_window, null);
    }

    /// <summary>The "Open graph" list logic: search, type filter, recents first.</summary>
    public class GraphBrowserFilterTests
    {
        private class Flow : BaseGraph { }
        private sealed class SubFlow : Flow { }
        private sealed class Quest : BaseGraph { }

        private static readonly GraphBrowser.Entry[] All =
        {
            new GraphBrowser.Entry("g1", "Assets/Data/Flows/MainFlow.asset", "MainFlow", typeof(Flow)),
            new GraphBrowser.Entry("g2", "Assets/Data/Flows/Tavern/DiceFlow.asset", "DiceFlow", typeof(SubFlow)),
            new GraphBrowser.Entry("g3", "Assets/Data/Quests/TavernQuest.asset", "TavernQuest", typeof(Quest)),
        };

        private static string[] Names(IEnumerable<GraphBrowser.Entry> e) => e.Select(x => x.Name).ToArray();

        [Test]
        public void NoFilter_ListsEverything_ByName()
            => CollectionAssert.AreEqual(new[] { "DiceFlow", "MainFlow", "TavernQuest" }, Names(GraphBrowser.Filter(All, "", null, null)));

        [Test]
        public void Search_MatchesNameOrPath_CaseInsensitive()
        {
            CollectionAssert.AreEqual(new[] { "TavernQuest" }, Names(GraphBrowser.Filter(All, "quest", null, null)));
            CollectionAssert.AreEquivalent(new[] { "DiceFlow", "TavernQuest" }, Names(GraphBrowser.Filter(All, "TAVERN", null, null)),
                "'Tavern' is in DiceFlow's folder path and in TavernQuest's name");
        }

        [Test]
        public void TypeFilter_IncludesSubtypes()
            => CollectionAssert.AreEqual(new[] { "DiceFlow", "MainFlow" }, Names(GraphBrowser.Filter(All, null, typeof(Flow), null)));

        [Test]
        public void RecentGraphs_ComeFirst_InRecentOrder()
            => CollectionAssert.AreEqual(new[] { "TavernQuest", "MainFlow", "DiceFlow" },
                Names(GraphBrowser.Filter(All, "", null, new[] { "g3", "g1" })));

        [Test]
        public void DisplayType_DropsTheGraphSuffix()
        {
            Assert.AreEqual("Quest", GraphBrowser.DisplayType(typeof(Quest)));
            Assert.AreEqual("Flow", GraphBrowser.DisplayType(typeof(Flow)));
        }
    }

    /// <summary>The registry's panel half: the unified window's source of truth.</summary>
    public class GraphEditorPanelRegistryTests
    {
        private class ParentGraph : BaseGraph { }
        private sealed class ChildGraph : ParentGraph { }
        private sealed class OtherGraph : BaseGraph { }

        private sealed class StubGraphView : BaseGraphView
        {
            protected override BaseNodeView CreateNodeView(BaseNodeData node) => null;
            protected override BaseEdgeView CreateEdgeView(BaseEdgeData edge) => null;
        }
        private sealed class StubPanel : GraphEditorPanel { protected override BaseGraphView CreateGraphView() => new StubGraphView(); }

        [TearDown]
        public void TearDown() => GraphEditorWindowRegistry.UnregisterPanel(typeof(ParentGraph));

        [Test]
        public void RegisteredPanel_CoversItsTypeAndSubtypes()
        {
            GraphEditorWindowRegistry.RegisterPanel(typeof(ParentGraph), () => new StubPanel());
            Assert.IsTrue(GraphEditorWindowRegistry.HasPanel(typeof(ParentGraph)));
            Assert.IsTrue(GraphEditorWindowRegistry.HasPanel(typeof(ChildGraph)));
            Assert.IsFalse(GraphEditorWindowRegistry.HasPanel(typeof(OtherGraph)));
            Assert.IsTrue(GraphEditorWindowRegistry.TryCreatePanel(typeof(ChildGraph), out var panel));
            Assert.IsInstanceOf<StubPanel>(panel);
        }

        [Test]
        public void Clear_LeavesPanelsAlone_UnregisterPanelRemovesOne()
        {
            GraphEditorWindowRegistry.RegisterPanel(typeof(ParentGraph), () => new StubPanel());
            GraphEditorWindowRegistry.Clear();
            Assert.IsTrue(GraphEditorWindowRegistry.HasPanel(typeof(ParentGraph)), "Clear() is for the legacy openers only");

            GraphEditorWindowRegistry.UnregisterPanel(typeof(ParentGraph));
            Assert.IsFalse(GraphEditorWindowRegistry.HasPanel(typeof(ParentGraph)));
        }
    }
}
