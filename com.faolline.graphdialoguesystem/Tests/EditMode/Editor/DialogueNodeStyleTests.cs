using NUnit.Framework;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.GraphDialogue.Editor;

namespace Faolline.GraphDialogue.Tests
{
    /// <summary>The dialogue line node has its own canvas identity; graphcore types keep the ecosystem palette.</summary>
    public class DialogueNodeStyleTests
    {
        [Test]
        public void DialogueLine_HasTheLineStyle_AndItsViewShowsIt()
        {
            DialogueNodeColors.Register();
            Assert.IsTrue(NodeTypeStyleRegistry.TryGet(DialogueLineNodeData.NodeTypeId, out var style));
            Assert.AreEqual(GraphIcon.Message, style.Icon);
            Assert.AreEqual("LINE", style.Tag);

            var view = new DialogueLineNodeView(new DialogueLineNodeData { Id = "l", NodeType = DialogueLineNodeData.NodeTypeId });
            Assert.AreEqual("LINE", view.HeaderTag?.text);
            Assert.AreEqual(GraphIcon.Message, view.HeaderIcon.Icon);
        }

        [Test]
        public void GraphCoreTypes_AreNotRecolouredByTheDialogueLib()
        {
            DialogueNodeColors.Register();
            Assert.IsFalse(NodeTypeColorRegistry.TryGet(StartNodeData.NodeTypeId, out _),
                "Start keeps graphcore's style (no colour-only registration overriding it)");
            Assert.IsTrue(NodeTypeStyleRegistry.TryGet(StartNodeData.NodeTypeId, out var start));
            Assert.AreEqual(NodeShape.Pill, start.Shape);
        }
    }
}
