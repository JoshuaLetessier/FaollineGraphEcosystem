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
        private int _toggleFrame = -1;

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
        public bool Confirmed => _mode == HoldMode.Hold
            ? _action.WasPerformedThisFrame()
            : !ReadingSettings.Current.Suspended && _action.WasPressedThisFrame();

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
            if (_mode != HoldMode.Toggle) return;
            if (!_action.enabled || ReadingSettings.Current.Suspended) { _toggled = false; return; }
            if (!_action.WasPressedThisFrame() || Time.frameCount == _toggleFrame) return;
            _toggleFrame = Time.frameCount;
            _toggled = !_toggled;
        }
    }
}
