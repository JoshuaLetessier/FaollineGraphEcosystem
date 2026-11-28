using NUnit.Framework;
using UnityEngine;
using Faolline.GraphCore;
using Faolline.GraphDialogue;
using Faolline.GraphDialogue.UI;
using Faolline.GraphLocalization;

namespace Faolline.GraphDialogue.UI.Tests
{
    /// <summary>
    /// A dialogue with no table entry for its line: by default the driver shows the authored Title (as
    /// PlayDialogueAction and DialogueBus already do) instead of the bare <c>#key</c>; the option turns it off.
    /// </summary>
    public class DialogueDriverTitleFallbackTests
    {
        private static DialogueGraph BuildGraph()
        {
            var g = ScriptableObject.CreateInstance<DialogueGraph>();
            var s = new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId };
            var l = new DialogueLineNodeData { Id = "l", NodeType = DialogueLineNodeData.NodeTypeId, Title = "Bonjour" };
            var e = new EndNodeData { Id = "e", NodeType = EndNodeData.NodeTypeId, EndReason = EndReason.Completed };
            g.AddNode(s); g.AddNode(l); g.AddNode(e);
            g.EntryNodeId = "s";
            g.AddEdge(new BaseEdgeData { Id = "e1", FromNodeId = "s", ToNodeId = "l", PortName = "out" });
            g.AddEdge(new BaseEdgeData { Id = "e2", FromNodeId = "l", ToNodeId = "e", PortName = "out" });
            return g;
        }

        private static string FirstLineText(bool? titleFallback)
        {
            var graph = BuildGraph();
            var go = new GameObject("driver");
            try
            {
                var driver = go.AddComponent<DialogueDriver>();
                var view = new RecordingDialogueView();
                driver.View = view;
                driver.Provider = new CsvLocalizationProvider("Key,en\n", "en");   // empty table
                if (titleFallback.HasValue) driver.TitleFallback = titleFallback.Value;
                driver.StartDialogue(graph);
                Assert.IsNotNull(view.LastLine, "the line reached the view");
                return view.LastLine.ResolvedText;
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(graph);
            }
        }

        [Test]
        public void MissingKey_ShowsTheAuthoredTitle_ByDefault()
            => Assert.AreEqual("Bonjour", FirstLineText(null));

        [Test]
        public void MissingKey_ShowsTheKeyMarker_WhenTitleFallbackIsOff()
            => Assert.AreEqual("#line_l", FirstLineText(false));
    }
}
