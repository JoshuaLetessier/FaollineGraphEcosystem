using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Faolline.Accessibility;

namespace Faolline.Graph.Dialogue.UI.Tests
{
    public class DialogueControlsTests
    {
        private sealed class InteractiveView : IDialogueView, IDialogueInteractiveView
        {
            public int FocusCount;
            public event System.Action<string> ChoiceSelected { add { } remove { } }
            public event System.Action AdvanceRequested;
            public void Click() => AdvanceRequested?.Invoke();
            public void FocusFirstChoice() => FocusCount++;
            public void BindSpeakers(IReadOnlyList<Speaker> speakers) { }
            public void ShowLine(LineStep step) { }
            public void ShowChoices(ChoiceStep step) { }
            public void HideAll() { }
        }

        private FakePlaybackSource _source;
        private InteractiveView _view;
        private DialoguePlaybackController _controller;
        private DialogueControls _controls;
        private GameObject _go;
        private int _frame;

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            _source = new FakePlaybackSource();
            _view = new InteractiveView();
            _controller = new DialoguePlaybackController(_source, () => _view, false, 0f, 0f, null);
            _go = new GameObject("controls");
            _controls = _go.AddComponent<DialogueControls>();
            _frame = Time.frameCount + 10;
            _controls.Frame = () => _frame;
            _controls.Bind(_controller, _view);
        }

        [TearDown]
        public void TearDown()
        {
            ReadingSettings.Current.ResetToDefaults();
            Object.DestroyImmediate(_go);
        }

        private static ChoiceOption[] Options() => new[] { new ChoiceOption("a", "A", true) };

        [Test]
        public void ClickAndPressInTheSameFrame_AdvanceOnce()
        {
            _source.Line();

            _view.Click();
            _controls.ProcessInput(true, true, 0);

            Assert.AreEqual(1, _source.AdvanceCount);
        }

        [Test]
        public void TheFrameTheStepAppeared_IsIgnored()
        {
            _source.Line();
            _frame = _controller.StepFrame;

            _controls.ProcessInput(true, true, 0);

            Assert.AreEqual(0, _source.AdvanceCount);
        }

        [Test]
        public void WithADelay_ADoublePressAdvancesOnce()
        {
            double now = 10;
            _controls.Now = () => now;
            ReadingSettings.Current.PressDelay = 0.5f;
            _source.Line();

            _controls.ProcessInput(true, true, 0);
            _frame++;
            now += 0.2;
            _controls.ProcessInput(true, true, 0);
            Assert.AreEqual(1, _source.AdvanceCount);

            _frame++;
            now += 0.4;
            _controls.ProcessInput(true, true, 0);
            Assert.AreEqual(2, _source.AdvanceCount);
        }

        [Test]
        public void SuspendedTimers_IgnoreInput()
        {
            _source.Line();
            ReadingSettings.Current.Suspended = true;

            _view.Click();
            _controls.ProcessInput(true, true, 0);

            Assert.AreEqual(0, _source.AdvanceCount);
        }

        [Test]
        public void Choices_AreFocusedOnlyOnceTheAdvanceInputIsReleased()
        {
            _source.Choices(Options());

            _controls.ProcessInput(false, true, 0);
            Assert.AreEqual(0, _view.FocusCount);
            _controls.ProcessInput(false, false, 0);
            Assert.AreEqual(1, _view.FocusCount);
        }

        [Test]
        public void NumberKey_PicksTheChoice()
        {
            _source.Choices(Options());

            _controls.ProcessInput(false, false, 1);

            Assert.AreEqual("a", _source.Chosen);
        }

        [Test]
        public void Unbind_StopsListeningToTheView()
        {
            _source.Line();
            _controls.Unbind();

            _view.Click();

            Assert.AreEqual(0, _source.AdvanceCount);
        }

        [Test]
        public void CanvasView_ClickOnTheLine_RequestsAdvance_OnlyOnceUsed()
        {
            var root = new GameObject("canvas-view", typeof(RectTransform));
            var lineGo = new GameObject("line", typeof(RectTransform));
            lineGo.transform.SetParent(root.transform);
            var view = root.AddComponent<CanvasDialogueView>();
            view.ConfigureForTest(lineGo.AddComponent<TextMeshProUGUI>(), null, null, new List<UnityEngine.UI.Button>());
            try
            {
                Assert.AreEqual(0, root.GetComponents<IPointerClickHandler>().Length, "Nothing added until used.");
                int count = 0;
                view.AdvanceRequested += () => count++;

                ExecuteEvents.ExecuteHierarchy(lineGo, new PointerEventData(null), ExecuteEvents.pointerClickHandler);

                Assert.AreEqual(1, count);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void UIToolkitView_ClickOnAChoiceButton_IsNotAnAdvance()
        {
            var go = new GameObject("uitk-view");
            var view = go.AddComponent<UIToolkitDialogueView>();
            var line = new Label();
            var button = new UnityEngine.UIElements.Button();
            int count = 0;
            view.AdvanceRequested += () => count++;
            try
            {
                view.HandleClick(button);
                view.HandleClick(line);

                Assert.AreEqual(1, count);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
