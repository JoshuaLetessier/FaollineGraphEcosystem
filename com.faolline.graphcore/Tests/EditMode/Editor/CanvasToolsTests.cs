using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphCore.Tests
{
    /// <summary>
    /// Graph editor art direction, phase 4: sticky notes (data + canvas), tinted groups, the minimap, the node
    /// search and the zoomed-out view.
    /// </summary>
    [TestFixture]
    public class CanvasToolsTests
    {
        private sealed class TestNodeData : BaseNodeData { }

        private sealed class TestNodeView : BaseNodeView
        {
            public TestNodeView(BaseNodeData data) { title = "Test"; Initialize(data); }
            protected override void OnBuildView() { }
        }

        private sealed class TestGraphView : BaseGraphView
        {
            protected override BaseNodeView CreateNodeView(BaseNodeData node) => new TestNodeView(node);
            protected override BaseEdgeView CreateEdgeView(BaseEdgeData edge) => null;
        }

        private readonly List<Object> _created = new List<Object>();
        private bool _savedMiniMap;

        [SetUp]
        public void SetUp() => _savedMiniMap = GraphEditorPrefs.ShowMiniMap;

        [TearDown]
        public void TearDown()
        {
            GraphEditorPrefs.ShowMiniMap = _savedMiniMap;
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private BaseGraph Graph()
        {
            var g = ScriptableObject.CreateInstance<BaseGraph>();
            _created.Add(g);
            return g;
        }

        // ── Sticky notes ─────────────────────────────────────────────────────

        [Test]
        public void Notes_LoadFromTheGraph_AddAndSyncBackToTheData()
        {
            var g = Graph();
            g.AddNote(new GraphNoteData { Id = "n1", Title = "Why", Text = "The guard only talks once.", Position = new Vector2(10, 20) });
            var view = new TestGraphView();
            view.LoadGraph(g);

            var loaded = view.NoteViews.Single();
            Assert.AreEqual("Why", loaded.title);
            Assert.AreEqual("The guard only talks once.", loaded.contents);
            Assert.AreEqual(new Vector2(10, 20), new Vector2(loaded.style.left.value.value, loaded.style.top.value.value));

            view.AutoSave(writeToDisk: false);   // saving a canvas that was never drawn must not move the note
            Assert.AreEqual(new Vector2(10, 20), g.Notes[0].Position);

            var added = view.AddNote(new Vector2(300, 40));
            Assert.AreEqual(2, g.Notes.Count, "Add Note writes to the graph");
            Assert.IsFalse(string.IsNullOrEmpty(added.NoteData.Id));

            added.contents = "Edited";
            added.SetPosition(new Rect(320, 60, 240, 160));
            view.AutoSave(writeToDisk: false);   // what Save / closing the window runs
            Assert.AreEqual("Edited", added.NoteData.Text);
            Assert.AreEqual(new Vector2(320, 60), added.NoteData.Position);
            Assert.AreEqual(new Vector2(240, 160), added.NoteData.Size);
        }

        [Test]
        public void Notes_DeletedOnTheCanvas_LeaveTheGraph()
        {
            var g = Graph();
            g.AddNote(new GraphNoteData { Id = "n1" });
            var view = new TestGraphView();
            view.LoadGraph(g);

            view.HandleRemovalsForTest(new List<GraphElement> { view.NoteViews.Single() });
            Assert.AreEqual(0, g.Notes.Count);
        }

        [Test]
        public void Notes_ReloadDoesNotDuplicate()
        {
            var g = Graph();
            g.AddNote(new GraphNoteData { Id = "n1" });
            var view = new TestGraphView();
            view.LoadGraph(g);
            view.ReloadView();
            Assert.AreEqual(1, view.NoteViews.Count);
            Assert.AreEqual(1, view.graphElements.ToList().OfType<BaseNoteView>().Count());
        }

        // ── Saving a canvas never drawn ──────────────────────────────────────

        [Test]
        public void SavingACanvasNeverDrawn_KeepsNodeAndGroupPositions()
        {
            // Regression: SyncCanvasToData read GetPosition() (the layout, empty until drawn): a background tab
            // saved after a script reload put every node at (0,0), stacked on top of each other.
            var g = Graph();
            g.AddNode(new TestNodeData { Id = "a", NodeType = "test/canvas", Position = new Vector2(120, 40) });
            g.AddNode(new TestNodeData { Id = "b", NodeType = "test/canvas", Position = new Vector2(480, -60) });
            var group = new GraphGroupData { Id = "g", Position = new Vector2(100, 20), Size = new Vector2(300, 200), IsCollapsed = true };
            group.NodeIds.Add("a");
            g.AddGroup(group);
            var view = new TestGraphView();
            view.LoadGraph(g);

            view.AutoSave(writeToDisk: false);
            view.ReloadView();
            view.AutoSave(writeToDisk: false);

            Assert.AreEqual(new Vector2(120, 40), g.Nodes[0].Position);
            Assert.AreEqual(new Vector2(480, -60), g.Nodes[1].Position);
            Assert.AreEqual(new Vector2(100, 20), group.Position, "a collapsed group keeps its place too");
            Assert.AreEqual(new Vector2(300, 200), group.Size, "and its expanded size");
        }

        [Test]
        public void CanvasGeometry_PrefersTheStyle_RejectsAnEmptyLayout()
        {
            var placed = new VisualElement();
            placed.style.left = 10; placed.style.top = 20; placed.style.width = 30; placed.style.height = 40;
            Assert.IsTrue(CanvasGeometry.TryGetRect(placed, out var rect));
            Assert.AreEqual(new Rect(10, 20, 30, 40), rect);
            Assert.IsFalse(CanvasGeometry.TryGetRect(new VisualElement(), out _), "nothing known: leave the saved position alone");
        }

        // ── Groups ───────────────────────────────────────────────────────────

        [Test]
        public void GroupColour_TintedFromThePalette_NeutralByDefault()
        {
            var group = new BaseGroupView(new GraphGroupData { Id = "g" });
            Assert.IsFalse(group.ClassListContains("fg-group--tinted"), "the default grey stays the plain box");

            var teal = GroupPalette.Colors.First(c => c.name == "Teal").color;
            group.SetColor(teal);
            Assert.IsTrue(group.ClassListContains("fg-group--tinted"));
            Assert.AreEqual(0.10f, group.style.backgroundColor.value.a, 1e-3f, "a faint wash, not a solid fill");
            Assert.AreEqual(teal.r, group.style.borderLeftColor.value.r, 1e-3f);
            Assert.AreEqual(teal, group.GroupData.Color, "the colour is saved in the group data");

            group.SetColor(GroupPalette.Neutral);
            Assert.IsFalse(group.ClassListContains("fg-group--tinted"));
        }

        [Test]
        public void GroupPalette_NeutralDetection()
        {
            Assert.IsTrue(GroupPalette.IsNeutral(GroupPalette.Neutral));
            Assert.IsTrue(GroupPalette.IsNeutral(new Color(0.5f, 0.5f, 0.5f, 1f)));
            foreach (var (name, color) in GroupPalette.Colors.Skip(1))
                Assert.IsFalse(GroupPalette.IsNeutral(color), name);
        }

        // ── Minimap ──────────────────────────────────────────────────────────

        [Test]
        public void MiniMap_ShowsAndHides_AndFollowsThePreference()
        {
            GraphEditorPrefs.ShowMiniMap = false;
            var view = new TestGraphView();
            Assert.IsFalse(view.IsMiniMapVisible);

            view.SetMiniMapVisible(true);
            Assert.IsTrue(view.IsMiniMapVisible);
            Assert.IsTrue(view.MiniMap.anchored, "fixed in the canvas corner, not on the graph");
            view.SetMiniMapVisible(false);
            Assert.IsFalse(view.IsMiniMapVisible);

            GraphEditorPrefs.ShowMiniMap = true;
            Assert.IsTrue(new TestGraphView().IsMiniMapVisible, "a new canvas starts with the preference");
        }

        // ── Node search ──────────────────────────────────────────────────────

        [Test]
        public void NodeSearch_ListsEveryNodeByTitle_AndFocusSelectsIt()
        {
            var g = Graph();
            g.AddNode(new TestNodeData { Id = "b", NodeType = "test/canvas", Title = "Bravo" });
            g.AddNode(new TestNodeData { Id = "a", NodeType = "test/canvas", Title = "alpha" });
            g.AddNode(new StatementNodeData { Id = "s", NodeType = StatementNodeData.NodeTypeId, Title = "Charlie" });
            var view = new TestGraphView();
            view.LoadGraph(g);

            var entries = view.NodeSearchEntries();
            CollectionAssert.AreEqual(new[] { "a", "b", "s" }, entries.Select(e => e.nodeId).ToArray(), "sorted by title, case-insensitive");
            Assert.AreEqual("Charlie  ·  STATEMENT", entries[2].label, "the type tag helps tell nodes apart");

            Assert.IsTrue(view.FocusNode("b"));
            Assert.AreEqual(1, view.selection.Count);
            Assert.AreEqual("b", ((BaseNodeView)view.selection[0]).NodeData.Id);
            Assert.IsFalse(view.FocusNode("missing"));

            var provider = ScriptableObject.CreateInstance<NodeSearchProvider>();
            _created.Add(provider);
            provider.Canvas = view;
            var tree = provider.CreateSearchTree(default);
            Assert.AreEqual(4, tree.Count, "a title row + one entry per node");
            Assert.AreEqual("s", tree.Last().userData);
        }

        // ── Zoomed-out view ──────────────────────────────────────────────────

        [Test]
        public void ZoomLevel_BelowTheThreshold_SwitchesToHeadersOnly()
        {
            var view = new TestGraphView();
            view.ApplyZoomLevel(1f);
            Assert.IsFalse(view.IsZoomedOut);
            view.ApplyZoomLevel(BaseGraphView.ZoomedOutScale - 0.05f);
            Assert.IsTrue(view.IsZoomedOut);
            view.ApplyZoomLevel(0.8f);
            Assert.IsFalse(view.IsZoomedOut);
        }

        [Test]
        public void ZoomLevel_FollowsTheViewTransform()
        {
            var view = new TestGraphView();
            view.UpdateViewTransform(Vector3.zero, new Vector3(0.3f, 0.3f, 1f));
            Assert.IsTrue(view.IsZoomedOut);
            view.UpdateViewTransform(Vector3.zero, Vector3.one);
            Assert.IsFalse(view.IsZoomedOut);
        }
    }
}
