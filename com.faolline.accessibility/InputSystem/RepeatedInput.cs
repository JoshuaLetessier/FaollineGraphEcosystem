using UnityEngine;
using UnityEngine.InputSystem;

namespace Faolline.Accessibility
{
    /// <summary>
    /// A command the game has pressed many times (forcing a door, a quick time event), read the same way whatever
    /// the player chose. Get it from <see cref="AccessibleInput.Repeated"/>:
    /// <c>if (mash.Completed) Open(); else if (mash.Pressed) Push();</c>
    /// </summary>
    public sealed class RepeatedInput
    {
        private readonly InputAction _action;
        private readonly double _period;
        private readonly PressCooldown _cooldown = new PressCooldown();
        private double _next;
        private bool _holding;
        private int _pressed = -1;
        private int _completed = -1;

        internal RepeatedInput(InputAction action, float heldPerSecond)
        {
            _action = action;
            _period = 1d / Mathf.Max(0.1f, heldPerSecond);
        }

        /// <summary>The player's mode.</summary>
        public RepeatMode Mode { get; internal set; }

        /// <summary>True on the frame of one counted press.</summary>
        public bool Pressed => _pressed == Time.frameCount && !ReadingSettings.Current.Suspended;

        /// <summary>True on the frame where one press stands for the whole action.</summary>
        public bool Completed => _completed == Time.frameCount && !ReadingSettings.Current.Suspended;

        internal void Observe()
        {
            if (!_action.enabled || ReadingSettings.Current.Suspended)
            {
                _holding = false;
                return;
            }
            switch (Mode)
            {
                case RepeatMode.Press:
                    if (_action.WasPressedThisFrame() && _cooldown.Accept()) _completed = Time.frameCount;
                    break;
                case RepeatMode.Hold:
                    var now = Time.unscaledTimeAsDouble;
                    bool down = _action.IsPressed() || _action.WasPressedThisFrame();
                    // The delay between presses does not slow the declared rate down.
                    if (down && (!_holding || now >= _next))
                    {
                        _pressed = Time.frameCount;
                        _next = now + _period;
                    }
                    _holding = _action.IsPressed();
                    break;
                default:
                    // Every press: a delay would make mashing, which the player kept, impossible.
                    if (_action.WasPressedThisFrame()) _pressed = Time.frameCount;
                    break;
            }
        }
    }
}
