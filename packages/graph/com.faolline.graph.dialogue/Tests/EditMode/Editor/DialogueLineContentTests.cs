using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.Graph.Dialogue.Editor;

namespace Faolline.Graph.Dialogue.Tests
{
    /// <summary>The dialogue line body: speaker badge + key, expression chip, long text preview.</summary>
    public class DialogueLineContentTests
    {
        private static string[] Texts(VisualElement root, string className)
            => root.Query<Label>(className: className).ToList().Select(l => l.text).ToArray();

        [Test]
        public void Speaker_BadgeAndKey_ExpressionChip_LongTextPreview()
        {
            var longText = "Welcome back, traveller. The cellar door has been locked since the storm.";
            var data = new DialogueLineNodeData { Id = "l", NodeType = DialogueLineNodeData.NodeTypeId, SpeakerKey = "innkeeper", ExpressionKey = "worried", Title = longText };
            var view = new DialogueLineNodeView(data);

            Assert.AreEqual("I", view.Q<Label>("gd-speaker-badge").text);
            CollectionAssert.Contains(Texts(view, "gd-node-speaker"), "innkeeper");
            CollectionAssert.Contains(Texts(view, "fg-chip"), "worried");
            var preview = Texts(view, "fg-preview").Single();
            StringAssert.Contains("cellar door", preview);
        }

        [Test]
        public void NeutralExpression_ShortText_NoSpeaker()
        {
            var data = new DialogueLineNodeData { Id = "l", NodeType = DialogueLineNodeData.NodeTypeId, Title = "Hello." };
            var view = new DialogueLineNodeView(data);

            Assert.AreEqual("?", view.Q<Label>("gd-speaker-badge").text);
            CollectionAssert.Contains(Texts(view, "gd-node-speaker"), "(no speaker)");
            Assert.IsEmpty(Texts(view, "fg-chip"), "neutral is the default expression: no chip");
            Assert.IsEmpty(Texts(view, "fg-preview"), "a short line fits in the header");
        }

        [Test]
        public void SpeakerColor_IsStablePerKey()
        {
            Assert.AreEqual(DialogueLineNodeView.SpeakerColor("innkeeper"), DialogueLineNodeView.SpeakerColor("innkeeper"));
            Assert.AreNotEqual(DialogueLineNodeView.SpeakerColor("innkeeper"), DialogueLineNodeView.SpeakerColor("guard"));
            Assert.AreEqual(new Color(0.35f, 0.35f, 0.35f), DialogueLineNodeView.SpeakerColor(null));
        }
    }
}
