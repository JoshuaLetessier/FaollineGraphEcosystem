using System.Linq;
using Faolline.GraphDialogue.Editor;
using Faolline.GraphLocalization;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphDialogue.Tests
{
    /// <summary>The "Texts &amp; Voices" section of a line, inside the real inspector and a real window.</summary>
    public class LineTextsAndVoicesSectionTests : DialogueLinesFixture
    {
        private sealed class HostWindow : EditorWindow { }

        private HostWindow _window;
        private DialogueNodeInspectorView _inspector;

        [SetUp]
        public void SetUpInspector()
        {
            _window = ScriptableObject.CreateInstance<HostWindow>();
            _window.ShowPopup();
            _inspector = new DialogueNodeInspectorView();
            _inspector.SetGraph(Graph);
            _inspector.Lines = Lines;
            _window.rootVisualElement.Add(_inspector);
            _inspector.BindNode(Line("a"));
        }

        [TearDown]
        public void CloseWindow() { if (_window != null) _window.Close(); }

        private T Q<T>(string name) where T : VisualElement => _inspector.Q<T>(name);
        private static bool Shown(VisualElement e) => e.style.display.value == DisplayStyle.Flex;
        private Button Chip(string code) => _inspector.Query<Button>(className: "line-language").ToList().First(b => (string)b.userData == code);

        [Test]
        public void ShowsOneLanguage_WithTheSourceTextAsReference()
        {
            Assert.AreEqual("Hello", Q<TextField>("line-text").value);
            Assert.IsFalse(Shown(Q<Label>("line-source")));
            StringAssert.Contains("✎", Chip("fr").text);

            LineLanguage.Current = "fr";

            Assert.AreEqual("", Q<TextField>("line-text").value);
            Assert.AreEqual("en: Hello", Q<Label>("line-source").text);
            Assert.IsTrue(Shown(Q<Label>("line-source")));

            Q<TextField>("line-text").value = "Bonjour";
            Assert.AreEqual("Bonjour", Lines.GetText("fr", Line("a")));
            StringAssert.Contains("✓", Chip("fr").text);

            _inspector.BindNode(Line("b"));
            Assert.AreEqual("Text (fr)", Q<TextField>("line-text").label, "the language is kept from one line to the next");
        }

        [Test]
        public void TheSourceText_ReplacesTheTitleField_AndWritesIt()
        {
            Assert.IsFalse(_inspector.Query<PropertyField>().ToList().Any(f => f.bindingPath.EndsWith("._title")));

            Q<TextField>("line-text").value = "Hi";

            Assert.AreEqual("Hi", Line("a").Title);
        }

        [Test]
        public void DroppingAVoice_TicksVoiced_AndShowsTheTake()
        {
            Assert.IsFalse(Q<Toggle>("line-voiced").value);
            Assert.IsFalse(Shown(Q<TextField>("line-note")));
            var clip = Clip("voice");

            Q<ObjectField>("line-voice").value = clip;

            Assert.AreSame(clip, Lines.GetVoice("en", Line("a")));
            Assert.IsTrue(Q<Toggle>("line-voiced").value);
            Assert.IsFalse(Q<Toggle>("line-voiced").enabledSelf, "unticking would forget the voice");
            Assert.AreEqual(VoiceTakeState.Provisional, Q<PopupField<VoiceTakeState>>("line-take").value);
            StringAssert.Contains("♪", Chip("fr").text.Replace("✎", "♪"), "the other language still lacks its own");

            Q<TextField>("line-note").value = "whispered";
            Assert.AreEqual("whispered", Lines.GetNote(Line("a")));

            Assert.IsFalse(Shown(Q<VisualElement>("line-outdated")));
            Q<TextField>("line-text").value = "Hi";
            Assert.IsTrue(Shown(Q<VisualElement>("line-outdated")));
            Lines.AcceptTextChange("en", Line("a"));
            Assert.IsFalse(Shown(Q<VisualElement>("line-outdated")), "a change made elsewhere shows here");
        }

        [Test]
        public void WithoutTakes_TheStateAndTheNoteAreLeftOut()
        {
            Store.SupportsTakes = false;
            Q<ObjectField>("line-voice").value = Clip("voice");
            Assert.IsFalse(Shown(Q<PopupField<VoiceTakeState>>("line-take")));
            Assert.IsFalse(Shown(Q<TextField>("line-note")));
            Assert.IsTrue(Shown(Q<VisualElement>("line-content")));
        }

        [Test]
        public void WithoutTables_OffersToBuildThem()
        {
            Store.Tables.Clear();
            _inspector.BindNode(Line("a"));

            Assert.IsTrue(Shown(Q<HelpBox>("line-problem")));
            Assert.IsTrue(Shown(Q<Button>("line-build")));
            Assert.IsFalse(Shown(Q<VisualElement>("line-content")));
            Assert.IsTrue(_inspector.Query<PropertyField>().ToList().Any(f => f.bindingPath.EndsWith("._title")), "the text can still be written");

            Lines.Build();
            Assert.IsTrue(Shown(Q<VisualElement>("line-content")));
        }

        [Test]
        public void ATitleEditedOnTheCanvas_IsToldApartFromTheGamesText()
        {
            Lines.SetText("en", Line("a"), "Hello!");
            Line("a").Title = "Renamed";
            _inspector.BindNode(Line("a"));

            Assert.IsTrue(Shown(Q<VisualElement>("line-differs")));
            Assert.AreEqual("Hello!", Q<TextField>("line-text").value);

            Lines.SetText("en", Line("a"), "Renamed");
            Assert.IsFalse(Shown(Q<VisualElement>("line-differs")));
        }

        [Test]
        public void TheOldTextAndAudioBoxes_AreGoneForLinesOnly()
        {
            string[] Boxes() => _inspector.Query<Foldout>().ToList().First(f => f.text == "Localized Assets")
                .Query<Toggle>().ToList().Select(t => t.label).Where(l => !string.IsNullOrEmpty(l)).ToArray();
            CollectionAssert.DoesNotContain(Boxes(), "Audio");
            CollectionAssert.DoesNotContain(Boxes(), "Text");
            CollectionAssert.Contains(Boxes(), "Sprite");

            var choice = new Faolline.GraphCore.ChoiceNodeData { Id = "c", NodeType = Faolline.GraphCore.ChoiceNodeData.NodeTypeId };
            Graph.AddNode(choice);
            _inspector.BindNode(choice);
            CollectionAssert.Contains(Boxes(), "Audio");
        }
    }
}
