using System;
using UnityEngine;
using Faolline.Accessibility;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Faolline.Graph.Dialogue.UI
{
    /// <summary>
    /// Makes a dialogue playable without precise keyboard use: advance by keyboard, gamepad, click or touch with
    /// replaceable inputs, and focus on the choices so that the UI system's navigation can move and confirm.
    /// Put it next to a <see cref="DialogueDriver"/>, which then leaves input to it; a custom presenter calls
    /// <see cref="Bind"/>. Ignores everything while <see cref="ReadingSettings.Suspended"/> is set.
    /// </summary>
    public sealed class DialogueControls : MonoBehaviour
    {
#if ENABLE_INPUT_SYSTEM
        [SerializeField, Tooltip("Optional action of your own input asset. Replaces the bindings below.")]
        private InputActionReference advanceReference;
        [SerializeField, Tooltip("Inputs that advance a line.")]
        private InputAction advance = CreateDefaultAdvance();
        [SerializeField, Tooltip("Optional action of your own input asset. Replaces the bindings below.")]
        private InputActionReference replayReference;
        [SerializeField, Tooltip("Inputs that play the current line's voice again.")]
        private InputAction replayVoice = CreateDefaultReplay();
        [SerializeField, Tooltip("Inputs that pick the choices 1 to 9.")]
        private InputAction[] choiceActions = CreateDefaultChoices();
#else
        [SerializeField, Tooltip("Keys and buttons that advance a line.")]
        private KeyCode[] advanceKeys = { KeyCode.Space, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.JoystickButton0 };
        [SerializeField, Tooltip("Keys and buttons that play the current line's voice again.")]
        private KeyCode[] replayKeys = { KeyCode.R, KeyCode.JoystickButton3 };
#endif
        [SerializeField, Tooltip("A click or tap on the dialogue advances it.")]
        private bool pointerAdvance = true;
        [SerializeField, Tooltip("Focus the first available choice, for keyboard and gamepad.")]
        private bool focusChoices = true;
        [SerializeField, Tooltip("Keys 1 to 9 pick a choice.")]
        private bool numberKeys = true;

        private DialoguePlaybackController _controller;
        private IDialogueInteractiveView _view;
        private int _lastAdvanceFrame = -1;

        internal Func<int> Frame = () => Time.frameCount;
        internal Func<double> Now = () => Time.unscaledTimeAsDouble;

        // The player's delay between two presses, per command.
        private PressCooldown _advancing, _replaying, _choosing;

        private bool Accept(ref PressCooldown cooldown) => (cooldown ??= new PressCooldown(() => Now())).Accept();

        /// <summary>Drives <paramref name="controller"/>, shown by <paramref name="view"/>. Replaces a previous binding.</summary>
        public void Bind(DialoguePlaybackController controller, IDialogueView view)
        {
            Unbind();
            _controller = controller;
            _view = view as IDialogueInteractiveView;
            if (_view != null && pointerAdvance) _view.AdvanceRequested += TryAdvance;
        }

        /// <summary>Stops driving the bound dialogue.</summary>
        public void Unbind()
        {
            if (_view != null) _view.AdvanceRequested -= TryAdvance;
            _view = null;
            _controller = null;
        }

        private void OnDestroy() => Unbind();

        private void Update()
        {
            if (_controller == null) return;
            ProcessInput(AdvancePressed(), AdvanceHeld(), numberKeys ? PressedChoice() : 0, ReplayPressed());
        }

        internal void ProcessInput(bool advancePressed, bool advanceHeld, int digit, bool replayPressed = false)
        {
            if (_controller == null || ReadingSettings.Current.Suspended) return;

            if (replayPressed && Accept(ref _replaying)) _controller.ReplayVoice();

            if (_controller.AwaitingChoice)
            {
                if (digit > 0) { if (Accept(ref _choosing)) _controller.ChooseByIndex(digit); }
                // Not while the advance input is down: the press that brought the choices would confirm one.
                else if (focusChoices && !advanceHeld && Frame() != _controller.StepFrame) _view?.FocusFirstChoice();
                return;
            }

            if (advancePressed) TryAdvance();
        }

        // One press, one step: a step that just appeared, or a second source in the same frame, is ignored.
        private void TryAdvance()
        {
            if (_controller == null || !enabled || ReadingSettings.Current.Suspended) return;
            if (_controller.AwaitingChoice || _controller.Ended) return;
            int frame = Frame();
            if (frame == _controller.StepFrame || frame == _lastAdvanceFrame) return;
            _lastAdvanceFrame = frame;
            if (Accept(ref _advancing)) _controller.Advance();
        }

#if ENABLE_INPUT_SYSTEM
        /// <summary>The action that advances a line, for a remapping screen (apply binding overrides to it).</summary>
        public InputAction AdvanceAction => advanceReference != null ? advanceReference.action : advance;

        private static InputAction CreateDefaultAdvance()
        {
            var action = new InputAction("Advance", InputActionType.Button);
            action.AddBinding("<Keyboard>/space");
            action.AddBinding("<Keyboard>/enter");
            action.AddBinding("<Keyboard>/numpadEnter");
            action.AddBinding("<Gamepad>/buttonSouth");
            return action;
        }

        /// <summary>The action that replays the voice, for a remapping screen.</summary>
        public InputAction ReplayAction => replayReference != null ? replayReference.action : replayVoice;

        private static InputAction CreateDefaultReplay()
        {
            var action = new InputAction("Replay voice", InputActionType.Button);
            action.AddBinding("<Keyboard>/r");
            action.AddBinding("<Gamepad>/buttonNorth");
            return action;
        }

        private void OnEnable()
        {
            AdvanceAction?.Enable();
            ReplayAction?.Enable();
            foreach (var action in choiceActions) action.Enable();
        }

        // A referenced action belongs to the game's asset: only ours are disabled.
        private void OnDisable()
        {
            advance?.Disable();
            replayVoice?.Disable();
            foreach (var action in choiceActions) action.Disable();
        }

        private bool ReplayPressed() => ReplayAction != null && ReplayAction.WasPressedThisFrame();

        /// <summary>The actions that pick the choices 1 to 9, for a remapping screen.</summary>
        public System.Collections.Generic.IReadOnlyList<InputAction> ChoiceActions => choiceActions;

        private static InputAction[] CreateDefaultChoices()
        {
            var actions = new InputAction[9];
            for (int i = 0; i < actions.Length; i++)
            {
                actions[i] = new InputAction("Choice " + (i + 1), InputActionType.Button);
                actions[i].AddBinding("<Keyboard>/" + (i + 1));
                actions[i].AddBinding("<Keyboard>/numpad" + (i + 1));
            }
            return actions;
        }

        private int PressedChoice()
        {
            for (int i = 0; i < choiceActions.Length; i++)
                if (choiceActions[i].WasPressedThisFrame()) return i + 1;
            return 0;
        }

        private bool AdvancePressed() => AdvanceAction != null && AdvanceAction.WasPressedThisFrame();

        private bool AdvanceHeld() => AdvanceAction != null && AdvanceAction.IsPressed();

        internal static int ReadChoiceDigit()
        {
            var kb = Keyboard.current;
            if (kb == null) return 0;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) return 1;
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) return 2;
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) return 3;
            if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) return 4;
            if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) return 5;
            if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) return 6;
            if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) return 7;
            if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) return 8;
            if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) return 9;
            return 0;
        }
#else
        private bool AdvancePressed()
        {
            foreach (var key in advanceKeys)
                if (Input.GetKeyDown(key)) return true;
            return false;
        }

        private bool AdvanceHeld()
        {
            foreach (var key in advanceKeys)
                if (Input.GetKey(key)) return true;
            return false;
        }

        private bool ReplayPressed()
        {
            foreach (var key in replayKeys)
                if (Input.GetKeyDown(key)) return true;
            return false;
        }

        private int PressedChoice() => ReadChoiceDigit();

        internal static int ReadChoiceDigit()
        {
            for (int k = 1; k <= 9; k++)
                if (Input.GetKeyDown(KeyCode.Alpha0 + k) || Input.GetKeyDown(KeyCode.Keypad0 + k)) return k;
            return 0;
        }
#endif
    }
}
