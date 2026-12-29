using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faolline.Accessibility
{
    /// <summary>
    /// The player's control over a game's commands: reassignment without getting stuck, hold replaced by toggle or
    /// single press, sensitivity and inversion. Build it once over your actions, apply the saved preferences, and
    /// dispose it when the game no longer needs it. It draws no options screen and stores nothing.
    /// </summary>
    public sealed class AccessibleInput : IDisposable
    {
        private const float MinSensitivity = 0.1f;
        private const float MaxSensitivity = 3f;

        private sealed class Command
        {
            public InputAction Action;
            public bool Essential;
            public string[] AuthoredPaths;
            public HeldInput Held;
            public HoldMode Mode;
            public PressedInput Pressed;
            public RepeatedInput Repeated;
            public RepeatMode Repeat;
            public float Sensitivity = 1f;
            public bool InvertX;
            public bool InvertY;
        }

        private readonly List<Command> _commands = new List<Command>();
        private readonly List<(string, string)> _together = new List<(string, string)>();
        private ReadingSettings _listened;

        /// <summary>Raised when a key, a mode or a sensitivity changes: refresh hints and options.</summary>
        public event Action Changed;

        /// <summary>Manages the given actions.</summary>
        public AccessibleInput(params InputAction[] actions)
        {
            foreach (var action in actions) Add(action);
            _listened = ReadingSettings.Current;
            _listened.Changed += OnSettingsChanged;
            InputSystem.onAfterUpdate += Observe;
        }

        /// <summary>Manages every action of an asset.</summary>
        public AccessibleInput(InputActionAsset asset) : this(Array.Empty<InputAction>())
        {
            foreach (var map in asset.actionMaps)
                foreach (var action in map.actions) Add(action);
        }

        // ── Declaration ──────────────────────────────────────────────────────────────

        /// <summary>Adds a command. Its "map/name" must be unique: it names it in saved data.</summary>
        public void Add(InputAction action)
        {
            if (action == null || Find(action) != null) return;
            var paths = new string[action.bindings.Count];
            for (int i = 0; i < paths.Length; i++) paths[i] = action.bindings[i].path;
            _commands.Add(new Command { Action = action, AuthoredPaths = paths });
        }

        /// <summary>A command needed to use the menus: no reassignment leaves it without a key on a device.</summary>
        public void MarkEssential(InputAction action) => Get(action).Essential = true;

        /// <summary>
        /// Commands of one map are active together. Declare here two maps that are too, so that their keys conflict.
        /// </summary>
        public void ActiveTogether(string mapA, string mapB) => _together.Add((mapA, mapB));

        // ── Reassignment ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Gives a key to a command, unless another command active with it has that key, or an essential command
        /// would be left without one.
        /// </summary>
        /// <param name="action">A managed command.</param>
        /// <param name="bindingIndex">Index of the key; a part for a composite such as the four directions.</param>
        /// <param name="path">A control path such as <c>&lt;Keyboard&gt;/k</c>.</param>
        public ReassignResult Assign(InputAction action, int bindingIndex, string path)
        {
            Get(action);
            var conflicts = Conflicts(action, bindingIndex, path);
            if (conflicts.Count > 0)
                return new ReassignResult(ReassignStatus.Conflict, action, bindingIndex, path, conflicts);
            return ApplyKeys(action, bindingIndex, path,
                new List<(InputAction, int, string)> { (action, bindingIndex, path) });
        }

        /// <summary>Applies a conflicting reassignment: the commands that had the key get the old one.</summary>
        public ReassignResult Swap(ReassignResult conflict)
        {
            if (conflict == null || conflict.Status != ReassignStatus.Conflict) return conflict;
            var target = conflict.Target;
            var old = target.Action.bindings[target.BindingIndex].effectivePath;
            var changes = new List<(InputAction, int, string)> { (target.Action, target.BindingIndex, conflict.Path) };
            foreach (var other in conflict.Conflicts) changes.Add((other.Action, other.BindingIndex, old));
            return ApplyKeys(target.Action, target.BindingIndex, conflict.Path, changes);
        }

        /// <summary>
        /// Waits for the player's next key or button, on the same kind of device, then assigns it as
        /// <see cref="Assign"/> does. <paramref name="done"/> receives the outcome.
        /// The player cancels on the device being reassigned: Start for a controller key, Escape otherwise. Pass
        /// <paramref name="cancelPath"/> to choose another control, for instance to let the player assign that one.
        /// </summary>
        public InputActionRebindingExtensions.RebindingOperation Rebind(InputAction action, int bindingIndex,
            Action<ReassignResult> done, string cancelPath = null)
        {
            Get(action);
            bool enabled = action.enabled;
            action.Disable();
            var result = new ReassignResult(ReassignStatus.Cancelled, action, bindingIndex, null);

            void Finish(InputActionRebindingExtensions.RebindingOperation operation)
            {
                operation.Dispose();
                if (enabled) action.Enable();
                done?.Invoke(result);
            }

            var current = action.bindings[bindingIndex].effectivePath;
            bool onController = InputControlPath.TryGetDeviceLayout(current) == "Gamepad";
            var rebinding = action.PerformInteractiveRebinding(bindingIndex)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithCancelingThrough(cancelPath ?? (onController ? "<Gamepad>/start" : "<Keyboard>/escape"))
                .OnApplyBinding((_, path) => result = Assign(action, bindingIndex, path))
                .OnComplete(Finish)
                .OnCancel(Finish);

            if (onController)
                rebinding.WithControlsHavingToMatchPath("<Gamepad>");
            else if (!string.IsNullOrEmpty(current))
                rebinding.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
            return rebinding.Start();
        }

        /// <summary>The player's name for a key, for hints and options.</summary>
        public string KeyName(InputAction action, int bindingIndex) => action.GetBindingDisplayString(bindingIndex);

        private List<BindingRef> Conflicts(InputAction action, int bindingIndex, string path)
        {
            var found = new List<BindingRef>();
            foreach (var command in _commands)
            {
                if (!ActiveWith(action, command.Action)) continue;
                var bindings = command.Action.bindings;
                for (int i = 0; i < bindings.Count; i++)
                {
                    // A command's own other keys are not conflicts.
                    if (command.Action == action || bindings[i].isComposite) continue;
                    if (string.Equals(bindings[i].effectivePath, path, StringComparison.OrdinalIgnoreCase))
                        found.Add(new BindingRef(command.Action, i));
                }
            }
            return found;
        }

        private bool ActiveWith(InputAction a, InputAction b)
        {
            string mapA = a.actionMap?.name ?? string.Empty, mapB = b.actionMap?.name ?? string.Empty;
            if (mapA == mapB) return true;
            return _together.Contains((mapA, mapB)) || _together.Contains((mapB, mapA));
        }

        private ReassignResult ApplyKeys(InputAction action, int bindingIndex, string path,
            List<(InputAction action, int index, string path)> changes)
        {
            foreach (var change in changes)
            {
                var command = Find(change.action);
                if (command == null || !command.Essential) continue;
                var after = Devices(command.Action, changes);
                foreach (var device in Devices(command.Action, null))
                    if (!after.Contains(device))
                        return new ReassignResult(ReassignStatus.EssentialWouldBeLost, action, bindingIndex, path);
            }
            foreach (var change in changes) SetKey(change.action, change.index, change.path);
            Changed?.Invoke();
            return new ReassignResult(ReassignStatus.Assigned, action, bindingIndex, path);
        }

        // The devices a command has a key on, as if the changes had been made.
        private static HashSet<string> Devices(InputAction action, List<(InputAction action, int index, string path)> changes)
        {
            var devices = new HashSet<string>();
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (action.bindings[i].isComposite) continue;
                var path = action.bindings[i].effectivePath;
                if (changes != null)
                    foreach (var change in changes)
                        if (change.action == action && change.index == i) path = change.path;
                if (!string.IsNullOrEmpty(path)) devices.Add(InputControlPath.TryGetDeviceLayout(path));
            }
            return devices;
        }

        // Keeps the sensitivity of the binding: an override replaces all of its override fields.
        private static void SetKey(InputAction action, int index, string path)
        {
            var binding = action.bindings[index];
            action.ApplyBindingOverride(index, new InputBinding
            {
                overridePath = path == binding.path ? null : path,
                overrideProcessors = binding.overrideProcessors,
                overrideInteractions = binding.overrideInteractions
            });
        }

        // ── Hold, toggle, single press ───────────────────────────────────────────────

        /// <summary>Sets the player's mode for a held command.</summary>
        public void SetHoldMode(InputAction action, HoldMode mode)
        {
            var command = Get(action);
            if (command.Mode == mode) return;
            command.Mode = mode;
            command.Held?.SetMode(mode);
            Changed?.Invoke();
        }

        /// <summary>The player's mode for a command.</summary>
        public HoldMode GetHoldMode(InputAction action) => Get(action).Mode;

        /// <summary>The command as the game reads it, whatever the player's mode. Always the same object.</summary>
        public HeldInput Held(InputAction action)
        {
            var command = Get(action);
            if (command.Held == null)
            {
                command.Held = new HeldInput(action);
                command.Held.SetMode(command.Mode);
            }
            return command.Held;
        }

        // ── Presses ──────────────────────────────────────────────────────────────────

        /// <summary>A command pressed once, with the player's delay between presses. Always the same object.</summary>
        public PressedInput Pressed(InputAction action)
        {
            var command = Get(action);
            return command.Pressed ??= new PressedInput(action);
        }

        /// <summary>
        /// A command the game has pressed many times. <paramref name="heldPerSecond"/> is how many presses a second
        /// it counts when the player keeps the button down instead. Always the same object.
        /// </summary>
        public RepeatedInput Repeated(InputAction action, float heldPerSecond = 5f)
        {
            var command = Get(action);
            return command.Repeated ??= new RepeatedInput(action, heldPerSecond) { Mode = command.Repeat };
        }

        /// <summary>Sets the player's mode for a mashed command.</summary>
        public void SetRepeatMode(InputAction action, RepeatMode mode)
        {
            var command = Get(action);
            if (command.Repeat == mode) return;
            command.Repeat = mode;
            if (command.Repeated != null) command.Repeated.Mode = mode;
            Changed?.Invoke();
        }

        /// <summary>The player's mode for a mashed command.</summary>
        public RepeatMode GetRepeatMode(InputAction action) => Get(action).Repeat;

        private void Observe()
        {
            foreach (var command in _commands)
            {
                command.Held?.Observe();
                command.Pressed?.Observe();
                command.Repeated?.Observe();
            }
        }

        private void OnSettingsChanged()
        {
            if (!_listened.Suspended) return;
            foreach (var command in _commands) command.Held?.Release();
        }

        // ── Sensitivity and inversion ────────────────────────────────────────────────

        /// <summary>
        /// Multiplies an analog command (stick, trigger, mouse), from 0.1 to 3; 1 is as authored. The game reads
        /// the action as before.
        /// </summary>
        public void SetSensitivity(InputAction action, float sensitivity)
        {
            var command = Get(action);
            command.Sensitivity = float.IsNaN(sensitivity) ? 1f : Mathf.Clamp(sensitivity, MinSensitivity, MaxSensitivity);
            ApplyScale(command);
        }

        /// <summary>The sensitivity of a command.</summary>
        public float GetSensitivity(InputAction action) => Get(action).Sensitivity;

        /// <summary>Inverts the axes of an analog command. A single axis uses <paramref name="x"/>.</summary>
        public void SetInverted(InputAction action, bool x, bool y)
        {
            var command = Get(action);
            command.InvertX = x;
            command.InvertY = y;
            ApplyScale(command);
        }

        private void ApplyScale(Command command)
        {
            var action = command.Action;
            if (action.type == InputActionType.Button)
                throw new InvalidOperationException($"'{action.name}' is a button: it has no sensitivity.");
            bool vector = action.expectedControlType == "Vector2" || action.expectedControlType == "Stick";
            bool authored = Mathf.Approximately(command.Sensitivity, 1f) && !command.InvertX && !command.InvertY;
            string x = Number(command.InvertX ? -command.Sensitivity : command.Sensitivity);
            string y = Number(command.InvertY ? -command.Sensitivity : command.Sensitivity);
            string scale = vector ? $"scaleVector2(x={x},y={y})" : $"scale(factor={x})";

            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                // A composite's processors apply to its result; its parts are left alone.
                if (binding.isPartOfComposite) continue;
                string processors = authored ? null
                    : string.IsNullOrEmpty(binding.processors) ? scale : binding.processors + "," + scale;
                action.ApplyBindingOverride(i, new InputBinding
                {
                    overridePath = binding.overridePath,
                    overrideProcessors = processors,
                    overrideInteractions = binding.overrideInteractions
                });
            }
            Changed?.Invoke();
        }

        private static string Number(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        // ── Saving ───────────────────────────────────────────────────────────────────

        /// <summary>The preferences that differ from what was authored.</summary>
        public InputPreferencesData Capture()
        {
            var data = new InputPreferencesData();
            foreach (var command in _commands)
            {
                var name = Name(command.Action);
                for (int i = 0; i < command.Action.bindings.Count && i < command.AuthoredPaths.Length; i++)
                {
                    var path = command.Action.bindings[i].overridePath;
                    if (path != null)
                        data.keys.Add(new InputPreferencesData.Key
                            { command = name, index = i, authored = command.AuthoredPaths[i], path = path });
                }
                if (command.Repeat != RepeatMode.Authored)
                    data.repeats.Add(new InputPreferencesData.Repeat { command = name, mode = command.Repeat });
                if (command.Mode != HoldMode.Hold)
                    data.modes.Add(new InputPreferencesData.Mode { command = name, mode = command.Mode });
                if (!Mathf.Approximately(command.Sensitivity, 1f) || command.InvertX || command.InvertY)
                    data.analogs.Add(new InputPreferencesData.Analog
                    {
                        command = name,
                        sensitivity = command.Sensitivity,
                        invertX = command.InvertX,
                        invertY = command.InvertY
                    });
            }
            return data;
        }

        /// <summary>Restores captured preferences. What names a command or key the game no longer has is ignored.</summary>
        public void Apply(InputPreferencesData data)
        {
            if (data == null) return;
            Reset();
            foreach (var key in data.keys)
            {
                var command = Find(key.command);
                if (command == null) continue;
                int index = key.index;
                if (index < 0 || index >= command.AuthoredPaths.Length || command.AuthoredPaths[index] != key.authored)
                    index = Array.IndexOf(command.AuthoredPaths, key.authored);
                if (index >= 0) SetKey(command.Action, index, key.path);
            }
            foreach (var mode in data.modes)
            {
                var command = Find(mode.command);
                if (command != null) SetHoldMode(command.Action, mode.mode);
            }
            foreach (var repeat in data.repeats)
            {
                var command = Find(repeat.command);
                if (command != null) SetRepeatMode(command.Action, repeat.mode);
            }
            foreach (var analog in data.analogs)
            {
                var command = Find(analog.command);
                if (command == null || command.Action.type == InputActionType.Button) continue;
                SetSensitivity(command.Action, analog.sensitivity);
                SetInverted(command.Action, analog.invertX, analog.invertY);
            }
            Changed?.Invoke();
        }

        /// <summary>Every command back to what was authored.</summary>
        public void Reset()
        {
            foreach (var command in _commands)
            {
                command.Action.RemoveAllBindingOverrides();
                command.Sensitivity = 1f;
                command.InvertX = command.InvertY = false;
                command.Mode = HoldMode.Hold;
                command.Held?.SetMode(HoldMode.Hold);
                command.Repeat = RepeatMode.Authored;
                if (command.Repeated != null) command.Repeated.Mode = RepeatMode.Authored;
            }
            Changed?.Invoke();
        }

        /// <summary>Stops listening. Keys and sensitivity stay as they are.</summary>
        public void Dispose()
        {
            InputSystem.onAfterUpdate -= Observe;
            if (_listened != null) _listened.Changed -= OnSettingsChanged;
            _listened = null;
        }

        private static string Name(InputAction action) => (action.actionMap?.name ?? string.Empty) + "/" + action.name;

        private Command Find(InputAction action) => _commands.Find(c => c.Action == action);

        private Command Find(string name) => _commands.Find(c => Name(c.Action) == name);

        private Command Get(InputAction action) => Find(action)
            ?? throw new ArgumentException($"'{action?.name}' is not managed: pass it to the constructor or Add it.");
    }
}
