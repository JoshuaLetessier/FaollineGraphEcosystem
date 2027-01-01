using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;
using Faolline.Accessibility;

namespace Faolline.Graph.Dialogue.UI.Tests
{
    public class DialogueComfortTests
    {
        private static ReadingSettings Settings => ReadingSettings.Current;

        private readonly List<Object> _objects = new List<Object>();
        private CanvasDialogueView _view;
        private TextMeshProUGUI _line;
        private Image _panel;
        private GameObject _choices;
        private List<Button> _buttons;
        private List<string> _selected;

        [SetUp]
        public void SetUp()
        {
            Settings.ResetToDefaults();
            var root = New("view");
            _panel = New("panel", root, typeof(Image)).GetComponent<Image>();
            _panel.color = new Color(0f, 0f, 0f, 0.5f);
            _line = New("line", _panel.gameObject).AddComponent<TextMeshProUGUI>();
            _line.fontSize = 20f;
            _choices = New("choices", root);
            var button = New("b", _choices, typeof(Image), typeof(Button));
            New("label", button).AddComponent<TextMeshProUGUI>().fontSize = 10f;
            _buttons = new List<Button> { button.GetComponent<Button>() };
            _view = root.AddComponent<CanvasDialogueView>();
            _view.ConfigureForTest(_line, null, _choices, _buttons);
            _selected = new List<string>();
            _view.ChoiceSelected += _selected.Add;
        }

        [TearDown]
        public void TearDown()
        {
            Settings.ResetToDefaults();
            foreach (var o in _objects) if (o != null) Object.DestroyImmediate(o);
            _objects.Clear();
        }

        private GameObject New(string name, GameObject parent = null, params System.Type[] components)
        {
            var go = new GameObject(name, typeof(RectTransform));
            foreach (var c in components) go.AddComponent(c);
            if (parent != null) go.transform.SetParent(parent.transform, false);
            _objects.Add(go);
            return go;
        }

        private static LineStep Line(string text = "Hello", AudioClip voice = null)
            => new LineStep("l", "", "", text, "", voice);

        private static ChoiceStep Choices() => new ChoiceStep("c", new[] { new ChoiceOption("a", "A", true) });

        private TMP_Text ChoiceLabel => _buttons[0].GetComponentInChildren<TMP_Text>(true);

        [Test]
        public void NewSettings_AreClampedAndSaved()
        {
            Settings.TextScale = 5f;
            Settings.BackgroundOpacity = 3f;
            Assert.AreEqual(2f, Settings.TextScale);
            Assert.AreEqual(1f, Settings.BackgroundOpacity);
            var json = JsonUtility.ToJson(Settings.Capture());

            Settings.ResetToDefaults();
            Assert.AreEqual(1f, Settings.TextScale);
            Assert.AreEqual(-1f, Settings.BackgroundOpacity);
            Settings.Apply(JsonUtility.FromJson<ReadingSettingsData>(json));

            Assert.AreEqual(2f, Settings.TextScale);
        }

        [Test]
        public void TextScale_AppliesToShownTexts_AndRestoresThem()
        {
            _view.ShowLine(Line());
            Settings.TextScale = 1.5f;
            Assert.AreEqual(30f, _line.fontSize);

            _view.ShowChoices(Choices());
            Assert.AreEqual(15f, ChoiceLabel.fontSize);

            Settings.TextScale = 1f;
            Assert.AreEqual(20f, _line.fontSize);
            Assert.AreEqual(10f, ChoiceLabel.fontSize);
        }

        [Test]
        public void ADialogueTextTheGameAlsoMarked_IsScaledOnce()
        {
            var readable = _line.gameObject.AddComponent<ReadableText>();
            readable.runInEditMode = true;
            _view.ShowLine(Line());
            Settings.TextScale = 1.5f;

            Assert.IsNotNull(readable);
            Assert.AreEqual(30f, _line.fontSize);
        }

        [Test]
        public void BackgroundOpacity_AppliesAndRestores()
        {
            _view.ShowLine(Line());
            Settings.BackgroundOpacity = 1f;
            Assert.AreEqual(1f, _panel.color.a);

            Settings.BackgroundOpacity = -1f;
            Assert.AreEqual(0.5f, _panel.color.a, 0.01f);
        }

        [Test]
        public void Suspended_ChoicesCannotBeChosen()
        {
            Settings.Suspended = true;
            _view.ShowChoices(Choices());

            _buttons[0].onClick.Invoke();
            Assert.IsEmpty(_selected);
            Assert.IsFalse(_choices.GetComponent<CanvasGroup>().interactable);

            Settings.Suspended = false;
            Assert.IsTrue(_choices.GetComponent<CanvasGroup>().interactable);
            _buttons[0].onClick.Invoke();
            Assert.AreEqual(1, _selected.Count);
        }

        [Test]
        public void ViewStart_KeepsALineAlreadyShown()
        {
            _view.ShowLine(Line("Kept"));

            typeof(DialogueViewBase).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_view, null);

            Assert.AreEqual("Kept", _line.text);
        }

        [Test]
        public void ReplayVoice_RestartsTheClip_AndAutoAdvanceWaitsForIt()
        {
            var audio = New("audio", null, typeof(AudioSource)).GetComponent<AudioSource>();
            var clip = AudioClip.Create("v", 44100, 1, 44100, false);
            _objects.Add(clip);
            var source = new FakePlaybackSource();
            var recording = new RecordingDialogueView();
            var controller = new DialoguePlaybackController(source, () => recording, true, 2f, 0f, audio);
            bool playing = false;
            controller.VoicePlayingForTest = () => playing;
            source.Line(voice: clip);
            audio.clip = null;

            controller.ReplayVoice();
            playing = true;

            Assert.AreSame(clip, audio.clip);
            controller.Tick(Time.time + 10f);
            Assert.AreEqual(0, source.AdvanceCount);
        }

        [Test]
        public void Toolkit_TextScaleAndOpacity_ApplyAndRestore()
        {
            var (view, line, _) = Toolkit();
            var panel = line.parent;
            line.style.fontSize = 20f;
            panel.style.backgroundColor = new Color(0f, 0f, 0f, 0.5f);
            view.ShowLine(Line());

            Settings.TextScale = 1.5f;
            Settings.BackgroundOpacity = 1f;
            Assert.AreEqual(30f, line.style.fontSize.value.value);
            Assert.AreEqual(1f, panel.style.backgroundColor.value.a);

            Settings.TextScale = 1f;
            Settings.BackgroundOpacity = -1f;
            Assert.AreEqual(20f, line.style.fontSize.value.value);
            Assert.AreEqual(0.5f, panel.style.backgroundColor.value.a, 0.01f);
        }

        [Test]
        public void Toolkit_Suspended_ChoicesCannotTakeFocus()
        {
            var (view, _, choices) = Toolkit();
            Settings.Suspended = true;
            view.ShowChoices(Choices());
            var button = choices.Q<UnityEngine.UIElements.Button>();

            Assert.IsFalse(button.focusable);
            Assert.IsTrue(button.enabledSelf, "availability is not touched");

            Settings.Suspended = false;
            Assert.IsTrue(button.focusable);
        }

        private (UIToolkitDialogueView, Label, VisualElement) Toolkit()
        {
            var view = New("toolkit").AddComponent<UIToolkitDialogueView>();
            var root = new VisualElement();
            var panel = new VisualElement { name = "line-panel" };
            var line = new Label();
            var choices = new VisualElement();
            panel.Add(line);
            root.Add(panel);
            root.Add(choices);
            view.ConfigureForTest(root, line, null, choices, UIToolkitDialogueView.ChoiceDisplayMode.Dynamic);
            return (view, line, choices);
        }

        [Test]
        public void ToolkitBacklog_ListsLines_AtTheChosenTextSize()
        {
            var backlog = New("backlog").AddComponent<UIToolkitDialogueBacklog>();
            var container = new ScrollView();
            backlog.ConfigureForTest(container);
            Settings.TextScale = 2f;

            backlog.Add(new LineStep("l", "", "Ana", "Hello", "", null));

            Assert.AreEqual(1, backlog.EntryCount);
            Assert.AreEqual("Ana: Hello", container.Q<Label>().text);
            backlog.Clear();
            Assert.AreEqual(0, container.contentContainer.childCount);
        }

        [Test]
        public void ReplayInput_RestartsTheVoice_ButNotWhileSuspended()
        {
            var audio = New("audio", null, typeof(AudioSource)).GetComponent<AudioSource>();
            var clip = AudioClip.Create("v", 44100, 1, 44100, false);
            _objects.Add(clip);
            var source = new FakePlaybackSource();
            var recording = new RecordingDialogueView();
            var controller = new DialoguePlaybackController(source, () => recording, false, 0f, 0f, audio);
            var controls = New("controls").AddComponent<DialogueControls>();
            controls.Bind(controller, recording);
            source.Line(voice: clip);

            audio.clip = null;
            Settings.Suspended = true;
            controls.ProcessInput(false, false, 0, true);
            Assert.IsNull(audio.clip);

            Settings.Suspended = false;
            controls.ProcessInput(false, false, 0, true);
            Assert.AreSame(clip, audio.clip);
        }

        [Test]
        public void ChoiceTime_IsReadable_AndFrozenWhileSuspended()
        {
            var source = new FakePlaybackSource();
            var recording = new RecordingDialogueView();
            var controller = new DialoguePlaybackController(source, () => recording, false, 0f, 10f, null);
            float start = Time.time;
            source.Choices(new ChoiceOption("a", "A", true));

            controller.Tick(start + 4f);
            Assert.IsTrue(controller.HasChoiceTimeLimit);
            Assert.AreEqual(10f, controller.ChoiceTimeTotal);
            Assert.AreEqual(6f, controller.ChoiceTimeRemaining, 0.01f);

            Settings.Suspended = true;
            controller.Tick(start + 50f);
            Assert.AreEqual(6f, controller.ChoiceTimeRemaining, 0.01f);

            Settings.Suspended = false;
            Settings.NoTimeLimit = true;
            Assert.IsFalse(controller.HasChoiceTimeLimit);
        }
    }
}
