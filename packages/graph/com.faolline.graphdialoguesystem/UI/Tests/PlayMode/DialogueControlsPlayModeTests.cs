#if ENABLE_INPUT_SYSTEM
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Faolline.Accessibility;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Faolline.GraphCore;
using Faolline.Accessibility;
using Faolline.GraphLocalization;
using UguiButton = UnityEngine.UI.Button;

namespace Faolline.GraphDialogue.UI.Tests
{
    /// <summary>A dialogue with a choice played from virtual devices, through the engine's own navigation.</summary>
    public class DialogueControlsPlayModeTests
    {
        private const string Csv = "Key,en\nline_l,Hello\nline_la,AfterA\nline_lb,AfterB\nline_lc,AfterC\n";

        private readonly List<Object> _objects = new List<Object>();
        private readonly List<InputDevice> _devices = new List<InputDevice>();
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
        private readonly List<string> _lines = new List<string>();

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            _lines.Clear();
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _objects) if (o != null) Object.DestroyImmediate(o);
            _objects.Clear();
            foreach (var d in _devices) InputSystem.RemoveDevice(d);
            _devices.Clear();
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
        }

        private T Device<T>() where T : InputDevice
        {
            var device = InputSystem.AddDevice<T>();
            _devices.Add(device);
            return device;
        }

        private GameObject New(string name, params System.Type[] components)
        {
            var go = new GameObject(name, components);
            _objects.Add(go);
            return go;
        }

        // Start → Line l → Choice [a, b (unavailable), c] → Line la / lb / lc → End
        private DialogueGraph Graph()
        {
            var gate = ScriptableObject.CreateInstance<AlwaysFalseCondition>();
            var g = ScriptableObject.CreateInstance<DialogueGraph>();
            _objects.Add(gate);
            _objects.Add(g);
            g.AddNode(new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId });
            g.AddNode(new DialogueLineNodeData { Id = "l", NodeType = DialogueLineNodeData.NodeTypeId });
            var c = new ChoiceNodeData { Id = "c", NodeType = ChoiceNodeData.NodeTypeId };
            c.Choices.Add(new DialogueChoice { Id = "a", Title = "A" });
            c.Choices.Add(new DialogueChoice { Id = "b", Title = "B", Condition = gate });
            c.Choices.Add(new DialogueChoice { Id = "c", Title = "C" });
            g.AddNode(c);
            g.EntryNodeId = "s";
            g.AddEdge(new BaseEdgeData { Id = "e1", FromNodeId = "s", ToNodeId = "l", PortName = "out" });
            g.AddEdge(new BaseEdgeData { Id = "e2", FromNodeId = "l", ToNodeId = "c", PortName = "out" });
            foreach (var id in new[] { "a", "b", "c" })
            {
                g.AddNode(new DialogueLineNodeData { Id = "l" + id, NodeType = DialogueLineNodeData.NodeTypeId });
                g.AddNode(new EndNodeData { Id = "end" + id, NodeType = EndNodeData.NodeTypeId });
                g.AddEdge(new BaseEdgeData { Id = "in" + id, FromNodeId = "c", ToNodeId = "l" + id, PortName = id });
                g.AddEdge(new BaseEdgeData { Id = "out" + id, FromNodeId = "l" + id, ToNodeId = "end" + id, PortName = "out" });
            }
            return g;
        }

        private void Start(IDialogueView view)
        {
            var go = New("driver");
            go.AddComponent<DialogueControls>();
            var driver = go.AddComponent<DialogueDriver>();
            driver.View = view;
            driver.Provider = new CsvLocalizationProvider(Csv, "en");
            driver.OnLineShown += line => _lines.Add(line.NodeId);
            driver.StartDialogue(Graph());
        }

        // Canvas needs it. UI Toolkit does not in a game, but in batchmode (no focused window) it
        // received no navigation event without it.
        private void EventSystemInScene()
        {
            var events = New("events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private CanvasDialogueView CanvasView()
        {
            EventSystemInScene();

            var canvas = New("canvas", typeof(Canvas), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var panel = New("panel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panel.transform.SetParent(canvas.transform, false);
            var line = New("line", typeof(RectTransform));
            line.transform.SetParent(panel.transform, false);
            var container = New("choices", typeof(RectTransform), typeof(VerticalLayoutGroup));
            container.transform.SetParent(canvas.transform, false);
            var buttons = new List<UguiButton>();
            for (int i = 0; i < 3; i++)
            {
                var b = New("choice" + i, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UguiButton));
                b.transform.SetParent(container.transform, false);
                buttons.Add(b.GetComponent<UguiButton>());
            }
            var view = canvas.AddComponent<CanvasDialogueView>();
            view.ConfigureTypewriterForTest(false, 0f);
            view.ConfigureForTest(line.AddComponent<TextMeshProUGUI>(), null, container, buttons);
            return view;
        }

        private UIToolkitDialogueView ToolkitView()
        {
            EventSystemInScene();
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            _objects.Add(panel);
            var go = New("uitk");
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            var view = go.AddComponent<UIToolkitDialogueView>();
            view.ConfigureTypewriterForTest(false, 0f);
            var root = document.rootVisualElement;
            // Explicit heights: a project without a UI theme has no font, and everything would be 0 high.
            var line = new Label { name = "line-text" };
            line.style.height = 40;
            var choices = new VisualElement { name = "choices-container" };
            root.Add(line);
            root.Add(choices);
            view.ConfigureForTest(root, line, null, choices, UIToolkitDialogueView.ChoiceDisplayMode.Dynamic);
            return view;
        }

        private static IEnumerator SizeChoices(IDialogueView view)
        {
            if (!(view is UIToolkitDialogueView toolkit)) yield break;
            toolkit.GetComponent<UIDocument>().rootVisualElement.Query<UnityEngine.UIElements.Button>()
                .ForEach(b => b.style.height = 30);
            yield return Frames(3);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static IEnumerator Press(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState(button));
            yield return Frames(3);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return Frames(3);
        }

        private static IEnumerator Press(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return Frames(3);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Frames(3);
        }

        [UnityTest]
        public IEnumerator ChoiceKeys_CanBeReassigned()
        {
            var keyboard = Device<Keyboard>();
            Start(CanvasView());
            var controls = _objects.OfType<GameObject>().First(o => o.name == "driver").GetComponent<DialogueControls>();
            using var input = new AccessibleInput(controls.ChoiceActions.ToArray());
            Assert.AreEqual(9, controls.ChoiceActions.Count);
            Assert.AreEqual(ReassignStatus.Conflict,
                input.Assign(controls.ChoiceActions[2], 0, "<Keyboard>/1").Status);
            input.Assign(controls.ChoiceActions[2], 0, "<Keyboard>/k");
            yield return Frames(3);
            yield return Press(keyboard, Key.Space);       // line → choices
            CollectionAssert.AreEqual(new[] { "l" }, _lines);

            yield return Press(keyboard, Key.Digit3);
            CollectionAssert.AreEqual(new[] { "l" }, _lines, "3 no longer picks");
            yield return Press(keyboard, Key.K);

            CollectionAssert.AreEqual(new[] { "l", "lc" }, _lines);
        }

        private IEnumerator PlayWithGamepad(IDialogueView view)
        {
            var pad = Device<Gamepad>();
            Start(view);
            yield return Frames(3);
            yield return Press(pad, GamepadButton.South);      // line → choices, A focused
            yield return SizeChoices(view);
            CollectionAssert.AreEqual(new[] { "l" }, _lines, "The press that showed the choices picks none.");
            yield return Press(pad, GamepadButton.DpadDown);   // A → C: the unavailable B is skipped
            yield return Press(pad, GamepadButton.South);
            CollectionAssert.AreEqual(new[] { "l", "lc" }, _lines, "Confirming must not also advance the new line.");
        }

        private IEnumerator PlayWithKeyboard(IDialogueView view)
        {
            var keyboard = Device<Keyboard>();
            Start(view);
            yield return Frames(3);
            yield return Press(keyboard, Key.Enter);
            yield return SizeChoices(view);
            CollectionAssert.AreEqual(new[] { "l" }, _lines);
            yield return Press(keyboard, Key.DownArrow);
            yield return Press(keyboard, Key.Enter);
            CollectionAssert.AreEqual(new[] { "l", "lc" }, _lines);
        }

        private static IEnumerator Click(Mouse mouse, Vector2 position)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return Frames(3);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            yield return Frames(3);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return Frames(3);
        }

        [UnityTest]
        public IEnumerator Canvas_PointerOnly()
        {
            var mouse = Device<Mouse>();
            var view = CanvasView();
            var line = GameObject.Find("line").GetComponent<RectTransform>();
            var choices = GameObject.Find("choices").GetComponent<RectTransform>();
            choices.anchoredPosition = new Vector2(0f, -150f);
            Start(view);
            yield return Frames(3);

            yield return Click(mouse, RectTransformUtility.WorldToScreenPoint(null, line.position));
            CollectionAssert.AreEqual(new[] { "l" }, _lines);
            var third = GameObject.Find("choice2").GetComponent<RectTransform>();
            yield return Click(mouse, RectTransformUtility.WorldToScreenPoint(null, third.TransformPoint(third.rect.center)));

            CollectionAssert.AreEqual(new[] { "l", "lc" }, _lines);
        }

        [UnityTest]
        public IEnumerator UIToolkit_PointerOnly()
        {
            var mouse = Device<Mouse>();
            var view = ToolkitView();
            var root = view.GetComponent<UIDocument>().rootVisualElement;
            yield return null; // the view clears its texts in Start
            Start(view);
            yield return Frames(3);
            // Panel space starts at the top left, screen space at the bottom left.
            System.Func<VisualElement, Vector2> onScreen = e =>
            {
                var scale = Screen.width / root.panel.visualTree.layout.width;
                var center = e.worldBound.center * scale;
                return new Vector2(center.x, Screen.height - center.y);
            };

            yield return Click(mouse, onScreen(root.Q<Label>("line-text")));
            CollectionAssert.AreEqual(new[] { "l" }, _lines);
            yield return SizeChoices(view);
            yield return Click(mouse, onScreen(root.Query<UnityEngine.UIElements.Button>().ToList()[2]));

            CollectionAssert.AreEqual(new[] { "l", "lc" }, _lines);
        }

        [UnityTest]
        public IEnumerator ReboundAdvance_ReplacesTheDefaultKeys()
        {
            var keyboard = Device<Keyboard>();
            var view = CanvasView();
            Start(view);
            var action = GameObject.Find("driver").GetComponent<DialogueControls>().AdvanceAction;
            for (int i = 0; i < action.bindings.Count; i++)
                action.ApplyBindingOverride(i, i == 0 ? "<Keyboard>/f" : "");
            yield return Frames(3);

            yield return Press(keyboard, Key.Space);
            Assert.IsNull(view.GetComponentInChildren<UguiButton>(), "Still on the line.");
            yield return Press(keyboard, Key.F);
            Assert.IsNotNull(view.GetComponentInChildren<UguiButton>(), "Choices shown.");
        }

        [UnityTest] public IEnumerator Canvas_GamepadOnly() { yield return PlayWithGamepad(CanvasView()); }

        [UnityTest] public IEnumerator Canvas_KeyboardOnly() { yield return PlayWithKeyboard(CanvasView()); }

        [UnityTest] public IEnumerator UIToolkit_GamepadOnly() { yield return PlayWithGamepad(ToolkitView()); }

        [UnityTest] public IEnumerator UIToolkit_KeyboardOnly() { yield return PlayWithKeyboard(ToolkitView()); }
    }
}
#endif
