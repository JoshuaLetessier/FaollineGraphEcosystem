using UnityEngine;
using UnityEngine.InputSystem;

namespace Faolline.Accessibility
{
    /// <summary>
    /// A command the game holds down, read the same way whatever mode the player chose. Get it from
    /// <see cref="AccessibleInput.Held"/>.
    /// </summary>
    public sealed class HeldInput
    {
        private readonly InputAction _action;
        private HoldMode _mode;
        private bool _toggled;
        private int _pressFrame = -1;
        private readonly PressCooldown _cooldown = new PressCooldown();

        internal HeldInput(InputAction action) => _action = action;

        /// <summary>The player's mode.</summary>
        public HoldMode Mode => _mode;

        /// <summary>For something that lasts while held (running, aiming): whether it is on.</summary>
        public bool IsActive
        {
            get
            {
                switch (_mode)
                {
                    case HoldMode.Toggle: return _toggled && _action.enabled;
                    case HoldMode.Press: return Confirmed;
                    default: return _action.IsPressed();
                }
            }
        }

        /// <summary>For "hold to confirm": true on the frame it is confirmed.</summary>
        public bool Confirmed => _pressFrame == Time.frameCount
            && (_mode == HoldMode.Hold || !ReadingSettings.Current.Suspended);

        /// <summary>Switches a toggled command off.</summary>
        public void Release() => _toggled = false;

        internal void SetMode(HoldMode mode)
        {
            _mode = mode;
            _toggled = false;
        }

        // Called after each input update, so that a press is seen even when the game does not ask that frame.
        internal void Observe()
        {
            bool hold = _mode == HoldMode.Hold;
            if (!hold && (!_action.enabled || ReadingSettings.Current.Suspended)) { _toggled = false; return; }
            bool done = hold ? _action.WasPerformedThisFrame() : _action.WasPressedThisFrame();
            // Once per frame, and not again within the player's delay.
            if (!done || Time.frameCount == _pressFrame || !_cooldown.Accept()) return;
            _pressFrame = Time.frameCount;
            if (_mode == HoldMode.Toggle) _toggled = !_toggled;
        }
    }
}
