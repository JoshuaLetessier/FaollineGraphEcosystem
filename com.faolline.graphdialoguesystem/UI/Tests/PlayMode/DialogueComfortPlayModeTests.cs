using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Faolline.GraphDialogue.Reading;

namespace Faolline.GraphDialogue.UI.Tests
{
    /// <summary>
    /// The comfort settings on a real panel: sizes and colours that come from a style sheet are only known once
    /// the elements are laid out.
    /// </summary>
    public class DialogueComfortPlayModeTests
    {
        private static DialogueReadingSettings Settings => DialogueReadingSettings.Current;

        private readonly List<Object> _objects = new List<Object>();
        private UIToolkitDialogueView _view;
        private VisualElement _root;
        private Label _line;
        private VisualElement _choices;

        [SetUp]
        public void SetUp()
        {
            Settings.ResetToDefaults();
            var panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            var go = new GameObject("uitk");
            _objects.Add(panelSettings);
            _objects.Add(go);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            _view = go.AddComponent<UIToolkitDialogueView>();
            _view.ConfigureTypewriterForTest(false, 0f);
            _root = document.rootVisualElement;
            _line = new Label { name = "line-text" };
            _line.style.height = 40;
            _choices = new VisualElement { name = "choices-container" };
            _root.Add(_line);
            _root.Add(_choices);
            _view.ConfigureForTest(_root, _line, null, _choices, UIToolkitDialogueView.ChoiceDisplayMode.Dynamic);
        }

        [TearDown]
        public void TearDown()
        {
            Settings.ResetToDefaults();
            foreach (var o in _objects) if (o != null) Object.DestroyImmediate(o);
            _objects.Clear();
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static ChoiceStep Choices() => new ChoiceStep("c", new[] { new ChoiceOption("a", "A", true) });

        [UnityTest]
        public IEnumerator SizeSetBeforeTheChoicesExist_AppliesOnceTheyAreLaidOut()
        {
            Settings.TextScale = 2f;
            _view.ShowLine(new LineStep("l", "", "", "Hello", "", null));
            yield return Frames(3);
            float lineSize = _line.resolvedStyle.fontSize;

            _view.ShowChoices(Choices());
            var button = _choices.Q<Button>();
            button.style.height = 30;
            yield return Frames(4);
            float doubled = button.resolvedStyle.fontSize;

            Settings.TextScale = 1f;
            yield return Frames(3);

            Assert.AreEqual(button.resolvedStyle.fontSize * 2f, doubled, 0.01f);
            Assert.AreEqual(_line.resolvedStyle.fontSize * 2f, lineSize, 0.01f);
            Assert.AreEqual(StyleKeyword.Null, _line.style.fontSize.keyword, "The authored style is back.");
        }

        [UnityTest]
        public IEnumerator SuspendedChoices_CannotBeFocused()
        {
            _view.ShowChoices(Choices());
            var button = _choices.Q<Button>();
            button.style.height = 30;
            yield return Frames(3);
            _view.FocusFirstChoice();
            yield return Frames(2);
            var focus = _root.panel.focusController;
            Assert.AreSame(button, focus.focusedElement);

            Settings.TimersSuspended = true;
            yield return Frames(2);
            Assert.AreNotSame(button, focus.focusedElement);
            button.Focus();
            _view.FocusFirstChoice();
            yield return Frames(2);
            Assert.AreNotSame(button, focus.focusedElement);

            Settings.TimersSuspended = false;
            _view.FocusFirstChoice();
            yield return Frames(2);
            Assert.AreSame(button, focus.focusedElement);
        }

        [UnityTest]
        public IEnumerator LineShownInTheFrameTheViewAppears_IsKept()
        {
            _view.ShowLine(new LineStep("l", "", "", "Kept", "", null));
            yield return Frames(3);
            Assert.AreEqual("Kept", _line.text);
        }
    }
}
