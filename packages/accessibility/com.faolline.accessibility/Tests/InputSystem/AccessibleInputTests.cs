using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faolline.Accessibility.Tests
{
    public class AccessibleInputTests
    {
        private InputActionAsset _asset;
        private InputAction _jump, _fire, _submit, _look, _menu;
        private AccessibleInput _input;

        [SetUp]
        public void SetUp()
        {
            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var game = _asset.AddActionMap("game");
            _jump = game.AddAction("jump", InputActionType.Button);
            _jump.AddBinding("<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");
            _fire = game.AddAction("fire", InputActionType.Button, "<Keyboard>/f");
            _look = game.AddAction("look", InputActionType.Value, expectedControlLayout: "Vector2");
            _look.AddBinding("<Gamepad>/rightStick", processors: "stickDeadzone");
            var ui = _asset.AddActionMap("ui");
            _submit = ui.AddAction("submit", InputActionType.Button, "<Keyboard>/enter");
            _menu = ui.AddAction("menu", InputActionType.Button, "<Keyboard>/f");
            _input = new AccessibleInput(_asset);
        }

        [TearDown]
        public void TearDown()
        {
            _input.Dispose();
            Object.DestroyImmediate(_asset);
        }

        private static string Path(InputAction action, int index = 0) => action.bindings[index].effectivePath;

        [Test]
        public void AFreeKey_IsAssigned_AndTheGameIsTold()
        {
            int changes = 0;
            _input.Changed += () => changes++;

            var result = _input.Assign(_jump, 0, "<Keyboard>/k");

            Assert.AreEqual(ReassignStatus.Assigned, result.Status);
            Assert.AreEqual("<Keyboard>/k", Path(_jump));
            Assert.AreEqual(1, changes);
            StringAssert.AreEqualIgnoringCase("K", _input.KeyName(_jump, 0));
        }

        [Test]
        public void ATakenKey_IsReported_ThenSwapped()
        {
            var result = _input.Assign(_jump, 0, "<Keyboard>/f");

            Assert.AreEqual(ReassignStatus.Conflict, result.Status);
            Assert.AreSame(_fire, result.Conflicts.Single().Action, "ui/menu is never active with game");
            Assert.AreEqual("<Keyboard>/space", Path(_jump));

            Assert.AreEqual(ReassignStatus.Assigned, _input.Swap(result).Status);
            Assert.AreEqual("<Keyboard>/f", Path(_jump));
            Assert.AreEqual("<Keyboard>/space", Path(_fire));
        }

        [Test]
        public void TheRepeatMode_IsSavedAndRestored()
        {
            _input.SetRepeatMode(_jump, RepeatMode.Press);
            var json = JsonUtility.ToJson(_input.Capture());

            _input.Reset();
            Assert.AreEqual(RepeatMode.Authored, _input.GetRepeatMode(_jump));
            _input.Apply(JsonUtility.FromJson<InputPreferencesData>(json));

            Assert.AreEqual(RepeatMode.Press, _input.GetRepeatMode(_jump));
            Assert.AreEqual(RepeatMode.Press, _input.Repeated(_jump).Mode);
        }

        [Test]
        public void MapsDeclaredActiveTogether_Conflict()
        {
            _input.ActiveTogether("game", "ui");

            Assert.AreEqual(2, _input.Assign(_jump, 0, "<Keyboard>/f").Conflicts.Count);
        }

        [Test]
        public void AnEssentialCommand_NeverLosesADevice()
        {
            _input.MarkEssential(_jump);

            var moved = _input.Assign(_jump, 1, "<Keyboard>/j");
            Assert.AreEqual(ReassignStatus.EssentialWouldBeLost, moved.Status);
            Assert.AreEqual("<Gamepad>/buttonSouth", Path(_jump, 1));

            _input.MarkEssential(_fire);
            _fire.ApplyBindingOverride(0, "<Keyboard>/g");
            Assert.AreEqual(ReassignStatus.Assigned, _input.Assign(_jump, 0, "<Keyboard>/h").Status);
        }

        [Test]
        public void Preferences_SurviveASave_AndAReset()
        {
            _input.Assign(_jump, 0, "<Keyboard>/k");
            _input.SetHoldMode(_fire, HoldMode.Toggle);
            _input.SetSensitivity(_look, 1.5f);
            _input.SetInverted(_look, false, true);
            var json = JsonUtility.ToJson(_input.Capture());

            _input.Reset();
            Assert.AreEqual("<Keyboard>/space", Path(_jump));
            Assert.AreEqual(HoldMode.Hold, _input.GetHoldMode(_fire));
            Assert.AreEqual(1f, _input.GetSensitivity(_look));

            _input.Apply(JsonUtility.FromJson<InputPreferencesData>(json));
            Assert.AreEqual("<Keyboard>/k", Path(_jump));
            Assert.AreEqual(HoldMode.Toggle, _input.GetHoldMode(_fire));
            Assert.AreEqual(1.5f, _input.GetSensitivity(_look));
            StringAssert.Contains("y=-1.5", _look.bindings[0].effectiveProcessors);
        }

        [Test]
        public void UnknownSavedCommands_AreIgnored()
        {
            var data = new InputPreferencesData();
            data.keys.Add(new InputPreferencesData.Key { command = "game/gone", path = "<Keyboard>/k" });
            data.modes.Add(new InputPreferencesData.Mode { command = "game/gone", mode = HoldMode.Press });
            data.keys.Add(new InputPreferencesData.Key
                { command = "game/jump", index = 0, authored = "<Keyboard>/space", path = "<Keyboard>/k" });

            _input.Apply(data);

            Assert.AreEqual("<Keyboard>/k", Path(_jump));
        }

        [Test]
        public void Sensitivity_KeepsTheAuthoredProcessors_AndDefaultsAddNothing()
        {
            Assert.IsNull(_look.bindings[0].overrideProcessors);

            _input.SetSensitivity(_look, 0.5f);
            StringAssert.StartsWith("stickDeadzone", _look.bindings[0].effectiveProcessors);
            StringAssert.Contains("x=0.5", _look.bindings[0].effectiveProcessors);

            _input.Assign(_look, 0, "<Gamepad>/leftStick");
            StringAssert.Contains("x=0.5", _look.bindings[0].effectiveProcessors, "a new key keeps it");

            _input.SetSensitivity(_look, 1f);
            Assert.IsNull(_look.bindings[0].overrideProcessors);

            _input.SetSensitivity(_look, 100f);
            Assert.AreEqual(3f, _input.GetSensitivity(_look));
        }
    }
}
