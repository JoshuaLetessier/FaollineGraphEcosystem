using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Faolline.Accessibility.Tests
{
    /// <summary>Behaviour that needs device events.</summary>
    public class AccessibleInputPlayModeTests
    {
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
        private Keyboard _keyboard;
        private Gamepad _pad;
        private InputAction _run, _confirm, _look;
        private AccessibleInput _input;

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            _run = new InputAction("run", InputActionType.Button, "<Keyboard>/leftShift");
            _confirm = new InputAction("confirm", InputActionType.Button, "<Keyboard>/c", "hold(duration=5)");
            _look = new InputAction("look", InputActionType.Value, "<Gamepad>/rightStick", expectedControlType: "Vector2");
            _run.Enable();
            _confirm.Enable();
            _look.Enable();
            _input = new AccessibleInput(_run, _confirm, _look);
        }

        [TearDown]
        public void TearDown()
        {
            _input.Dispose();
            _run.Dispose();
            _confirm.Dispose();
            _look.Dispose();
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.RemoveDevice(_pad);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
            ReadingSettings.Current.ResetToDefaults();
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private IEnumerator Keys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
            yield return Frames(3);
        }

        private IEnumerator Tap(Key key)
        {
            yield return Keys(key);
            yield return Keys();
        }

        // Counts what the game would see, frame by frame, while the keys are in that state.
        private IEnumerator Watch(float seconds, System.Action each, params Key[] keys)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
            var end = Time.realtimeSinceStartup + seconds;
            int frames = 0;
            while (Time.realtimeSinceStartup < end || frames++ < 3)
            {
                yield return null;
                each();
            }
        }

        [UnityTest]
        public IEnumerator MashedCommand_CountsEachPress_AHeldKey_OrOnePressForAll()
        {
            var mash = _input.Repeated(_run, 10f);
            int pressed = 0, completed = 0;
            void Count() { if (mash.Pressed) pressed++; if (mash.Completed) completed++; }

            yield return Watch(0f, Count, Key.LeftShift);
            yield return Watch(0f, Count);
            Assert.AreEqual(1, pressed);

            _input.SetRepeatMode(_run, RepeatMode.Hold);
            pressed = 0;
            yield return Watch(0.55f, Count, Key.LeftShift);
            Assert.That(pressed, Is.InRange(4, 8), "about ten a second");
            yield return Watch(0f, Count);
            pressed = 0;
            yield return Watch(0.3f, Count);
            Assert.AreEqual(0, pressed);

            _input.SetRepeatMode(_run, RepeatMode.Press);
            yield return Watch(0f, Count, Key.LeftShift);
            yield return Watch(0f, Count);
            Assert.AreEqual(1, completed);
            Assert.AreEqual(0, pressed);
        }

        [UnityTest]
        public IEnumerator WithADelay_ADoublePressCountsOnce_AlsoWhenToggling()
        {
            ReadingSettings.Current.PressDelay = 1f;
            var press = _input.Pressed(_run);
            _input.SetHoldMode(_confirm, HoldMode.Toggle);
            var held = _input.Held(_confirm);
            int pressed = 0;
            void Count() { if (press.WasPressed) pressed++; }

            for (int i = 0; i < 2; i++)
            {
                yield return Watch(0f, Count, Key.LeftShift, Key.C);
                yield return Watch(0f, Count);
            }

            Assert.AreEqual(1, pressed);
            Assert.IsTrue(held.IsActive, "the second press did not switch it back off");
        }

        [UnityTest]
        public IEnumerator HeldCommand_FollowsTheKey_OrIsToggled()
        {
            var run = _input.Held(_run);
            yield return Keys(Key.LeftShift);
            Assert.IsTrue(run.IsActive);
            yield return Keys();
            Assert.IsFalse(run.IsActive);

            _input.SetHoldMode(_run, HoldMode.Toggle);
            yield return Tap(Key.LeftShift);
            Assert.IsTrue(run.IsActive, "released, still on");
            yield return Tap(Key.LeftShift);
            Assert.IsFalse(run.IsActive);
        }

        [UnityTest]
        public IEnumerator Toggle_IsSwitchedOffBySuspension_AndDoesNotResume()
        {
            _input.SetHoldMode(_run, HoldMode.Toggle);
            var run = _input.Held(_run);
            yield return Tap(Key.LeftShift);

            ReadingSettings.Current.Suspended = true;
            Assert.IsFalse(run.IsActive);
            yield return Tap(Key.LeftShift);
            ReadingSettings.Current.Suspended = false;

            Assert.IsFalse(run.IsActive);
        }

        [UnityTest]
        public IEnumerator HoldToConfirm_TakesOnePress_WhenThePlayerChoseSo()
        {
            var confirm = _input.Held(_confirm);
            int confirmed = 0;
            void Count() { if (confirm.Confirmed) confirmed++; }
            InputSystem.onAfterUpdate += Count;
            try
            {
                yield return Tap(Key.C);
                Assert.AreEqual(0, confirmed, "as authored, a tap is not enough");

                _input.SetHoldMode(_confirm, HoldMode.Press);
                yield return Tap(Key.C);
                Assert.Greater(confirmed, 0);
            }
            finally { InputSystem.onAfterUpdate -= Count; }
        }

        [UnityTest]
        public IEnumerator InvertedAndSlowedStick_IsReadSo()
        {
            _input.SetSensitivity(_look, 0.5f);
            _input.SetInverted(_look, false, true);

            InputSystem.QueueStateEvent(_pad, new GamepadState { rightStick = new Vector2(0f, 1f) });
            yield return Frames(3);

            Assert.AreEqual(-0.5f, _look.ReadValue<Vector2>().y, 0.01f);
        }

        [UnityTest]
        public IEnumerator InteractiveRebind_TakesTheNextKey()
        {
            ReassignResult result = null;
            _input.Rebind(_run, 0, r => result = r);
            yield return Frames(3);

            yield return Tap(Key.K);
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.IsNotNull(result);
            Assert.AreEqual(ReassignStatus.Assigned, result.Status);
            Assert.AreEqual("<Keyboard>/k", _run.bindings[0].effectivePath);
            Assert.IsTrue(_run.enabled);
        }

        [UnityTest]
        public IEnumerator InteractiveRebind_OfAControllerKey_IsCancelledByStart()
        {
            _run.AddBinding("<Gamepad>/rightShoulder");
            ReassignResult result = null;
            _input.Rebind(_run, 1, r => result = r);
            yield return Frames(3);

            InputSystem.QueueStateEvent(_pad, new GamepadState(GamepadButton.Start));
            yield return Frames(3);
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.IsNotNull(result);
            Assert.AreEqual(ReassignStatus.Cancelled, result.Status);
            Assert.AreEqual("<Gamepad>/rightShoulder", _run.bindings[1].effectivePath);
            Assert.IsTrue(_run.enabled);
        }
    }
}
