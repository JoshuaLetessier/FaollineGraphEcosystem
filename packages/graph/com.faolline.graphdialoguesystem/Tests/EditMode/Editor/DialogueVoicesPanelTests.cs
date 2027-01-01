using System.Linq;
using Faolline.GraphCore;
using Faolline.GraphDialogue.Editor;
using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphDialogue.Tests
{
    /// <summary>The list of a dialogue's lines to record, in a real window.</summary>
    public class DialogueVoicesPanelTests : DialogueLinesFixture
    {
        private sealed class HostWindow : EditorWindow { }

        private HostWindow _window;
        private DialogueVoicesPanel _panel;

        [SetUp]
        public void SetUpPanel()
        {
            _window = ScriptableObject.CreateInstance<HostWindow>();
            _window.ShowPopup();
            _panel = new DialogueVoicesPanel(Lines, Graph);
            _window.rootVisualElement.Add(_panel);
        }

        [TearDown]
        public void CloseWindow() { if (_window != null) _window.Close(); }

        private string[] Ids => _panel.Rows.Select(l => l.Id).ToArray();
        private string Count => _panel.Q<Label>("voices-count").text;
        private static bool Shown(VisualElement e) => e.style.display.value == DisplayStyle.Flex;

        [Test]
        public void Lines_AreListedAsTheDialogueIsTold()
        {
            var graph = ScriptableObject.CreateInstance<DialogueGraph>();
            try
            {
                void Line(string id) => graph.AddNode(new DialogueLineNodeData { Id = id, NodeType = DialogueLineNodeData.NodeTypeId });
                void Edge(string from, string to, string port = "out")
                    => graph.AddEdge(new BaseEdgeData { Id = from + to, FromNodeId = from, ToNodeId = to, PortName = port });
                foreach (var id in new[] { "lost", "noEnd", "yesEnd", "no", "yes", "first" }) Line(id);
                graph.AddNode(new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId });
                var choice = new ChoiceNodeData { Id = "c", NodeType = ChoiceNodeData.NodeTypeId };
                choice.Choices.Add(new DialogueChoice { Id = "optYes" });
                choice.Choices.Add(new DialogueChoice { Id = "optNo" });
                graph.AddNode(choice);
                Edge("s", "first");
                Edge("first", "c");
                Edge("c", "no", "optNo");
                Edge("c", "yes", "optYes");
                Edge("yes", "yesEnd");
                Edge("no", "noEnd");
                Edge("noEnd", "first");   // a loop
                graph.EntryNodeId = "s";

                CollectionAssert.AreEqual(new[] { "first", "yes", "yesEnd", "no", "noEnd", "lost" },
                    DialogueVoicesPanel.InReadingOrder(graph).Select(l => l.Id));
            }
            finally { Object.DestroyImmediate(graph); }
        }

        [Test]
        public void Filters_AndCounter_FollowTheVoices()
        {
            CollectionAssert.AreEqual(new[] { "a", "b" }, Ids);
            Assert.AreEqual("No voiced line", Count);

            Lines.SetVoiced(Line("a"), true);
            Lines.SetVoiced(Line("b"), true);
            Assert.AreEqual("0 / 2 voices", Count);

            Lines.SetVoice("en", Line("a"), Clip("voice"));
            Assert.AreEqual("1 / 2 voices", Count);
            _panel.Q<Toggle>("voices-todo").value = true;
            CollectionAssert.AreEqual(new[] { "b" }, Ids);

            Lines.SetText("en", Line("a"), "Hi");
            Assert.AreEqual("0 / 2 voices", Count, "the voice no longer says the text");
            CollectionAssert.AreEqual(new[] { "a", "b" }, Ids);

            _panel.Q<PopupField<string>>("voices-speaker").value = "Bob";
            CollectionAssert.AreEqual(new[] { "b" }, Ids);
            Assert.AreEqual("0 / 1 voices", Count);

            _panel.Q<PopupField<string>>("voices-speaker").value = DialogueVoicesPanel.AllSpeakers;
            _panel.Q<PopupField<string>>("voices-language").value = "fr";
            Assert.AreEqual("fr", LineLanguage.Current, "the inspector follows");
            CollectionAssert.AreEqual(new[] { "a", "b" }, Ids);
        }

        [Test]
        public void Selection_GoesBothWays_WithoutEcho()
        {
            var told = new System.Collections.Generic.List<string>();
            _panel.LineSelected += id => { told.Add(id); _panel.SelectLine(null); _panel.SelectLine(id); };

            _panel.ClickRow(1);
            CollectionAssert.AreEqual(new[] { "b" }, told);
            Assert.AreEqual("b", _panel.SelectedLineId);

            _panel.SelectLine("a");
            Assert.AreEqual("a", _panel.SelectedLineId);
            Assert.AreEqual(1, told.Count, "a selection made on the canvas is not sent back");

            _panel.SelectLine("someChoice");
            Assert.IsNull(_panel.SelectedLineId);
        }

        [Test]
        public void WithoutTables_OffersToBuildThem()
        {
            Store.Tables.Clear();
            Lines.Reload();
            _panel.Refresh();
            Assert.IsTrue(Shown(_panel.Q<Button>("voices-build")));
            Assert.IsFalse(Shown(_panel.Q("voices-list")));

            Lines.Build();
            Assert.IsTrue(Shown(_panel.Q("voices-list")));
        }

        [Test]
        public void ACellReusedForAnotherLine_KeepsEachTextWithItsLine()
        {
            var cell = new DialogueVoicesPanel.TextCell((line, text) => Lines.SetText("fr", line, text));
            _window.rootVisualElement.Add(cell);
            cell.Bind((DialogueLineNodeData)Line("a"), "");
            cell.value = "Bonjour";
            cell.Bind((DialogueLineNodeData)Line("b"), Lines.GetText("fr", Line("b")));
            cell.value = "Au revoir";

            Assert.AreEqual("Bonjour", Lines.GetText("fr", Line("a")));
            Assert.AreEqual("Au revoir", Lines.GetText("fr", Line("b")));
        }

        [Test]
        public void ARun_HearsTheLinesVoice_AndStaysOverTheVoicesTab()
        {
            Graph.AddNode(new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId });
            Graph.AddNode(new EndNodeData { Id = "e", NodeType = EndNodeData.NodeTypeId });
            Graph.AddEdge(new BaseEdgeData { Id = "1", FromNodeId = "s", ToNodeId = "a", PortName = "out" });
            Graph.AddEdge(new BaseEdgeData { Id = "2", FromNodeId = "a", ToNodeId = "b", PortName = "out" });
            Graph.AddEdge(new BaseEdgeData { Id = "3", FromNodeId = "b", ToNodeId = "e", PortName = "out" });
            Graph.EntryNodeId = "s";
            var clip = Clip("voice");
            Lines.SetVoice("fr", Line("a"), clip);

            var editor = new DialogueGraphEditorPanel { VoiceSource = new EditorVoiceProvider(() => "fr", Store) };
            try
            {
                editor.Build();
                editor.LoadGraph(Graph);
                editor.ShowVoices(true);
                Assert.AreSame(editor.Voices, editor.DockFront);

                editor.RunGraph();
                Assert.AreSame(clip, editor.RunVoice);
                Assert.AreSame(editor.RunPanel, editor.DockFront);

                editor.Continue();
                Assert.IsNull(editor.RunVoice, "this line has none");
                editor.Back();
                Assert.AreSame(clip, editor.RunVoice, "heard again when coming back");

                editor.StopRun();
                Assert.IsNull(editor.RunVoice);
                Assert.AreSame(editor.Voices, editor.DockFront);
            }
            finally
            {
                editor.Teardown();
                GraphRunMonitor.Clear();
            }
        }
    }
}
