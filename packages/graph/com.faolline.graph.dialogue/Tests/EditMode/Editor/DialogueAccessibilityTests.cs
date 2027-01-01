using System.Collections.Generic;
using System.Linq;
using Faolline.Accessibility.Editor;
using Faolline.Graph.Dialogue.Editor;
using Faolline.Graph.Dialogue.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Faolline.Graph.Dialogue.Tests
{
    public class DialogueAccessibilityTests : DialogueLinesFixture
    {
        [Test]
        public void AVoicedLineWithoutText_IsReported_PerLanguage()
        {
            var voice = Clip("voice");
            var source = Lines.SourceLocale;
            var other = Lines.Locales.First(l => l != source);
            Lines.SetText(source, Line("a"), "Hello");
            Lines.SetText(other, Line("a"), string.Empty);
            Lines.SetVoice(other, Line("a"), voice);

            var findings = new List<AuditFinding>();
            VoicedLineWithoutTextCheck.Look(Graph, Lines, findings);

            Assert.AreEqual(1, findings.Count, string.Join("\n", findings.Select(f => f.Message)));
            StringAssert.Contains(other, findings[0].Message);
            CollectionAssert.Contains(DialogueCaptionExclusion.Voices(Graph, Lines).ToList(), voice);
        }

        [Test]
        public void TheVoiceSourceOfADriver_IsNotASoundWithoutVolume()
        {
            var go = new GameObject("driver");
            var driver = go.AddComponent<DialogueDriver>();
            var audio = go.AddComponent<AudioSource>();
            var serialized = new UnityEditor.SerializedObject(driver);
            serialized.FindProperty("voiceSource").objectReferenceValue = audio;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            CollectionAssert.AreEqual(new[] { audio }, DialogueVolumeExclusion.VoiceSources(driver).ToList());
            Object.DestroyImmediate(go);
        }

        [Test]
        public void TheTextsOfADialogueView_AreSizedByIt()
        {
            var root = new GameObject("view");
            var view = root.AddComponent<CanvasDialogueView>();
            var line = new GameObject("line", typeof(TextMeshProUGUI));
            var serialized = new UnityEditor.SerializedObject(view);
            serialized.FindProperty("lineText").objectReferenceValue = line.GetComponent<TextMeshProUGUI>();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            CollectionAssert.Contains(new DialogueTextSizer().SizedObjects(view).ToList(), line);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(line);
        }
    }
}
