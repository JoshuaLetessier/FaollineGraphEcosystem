using UnityEngine;
using UnityEngine.InputSystem;

namespace Faolline.Accessibility
{
    /// <summary>
    /// A command pressed once, honouring the player's delay between presses. Get it from
    /// <see cref="AccessibleInput.Pressed"/>.
    /// </summary>
    public sealed class PressedInput
    {
        private readonly InputAction _action;
        private readonly PressCooldown _cooldown = new PressCooldown();
        private int _frame = -1;

        internal PressedInput(InputAction action) => _action = action;

        /// <summary>True on the frame of a press that counts.</summary>
        public bool WasPressed => _frame == Time.frameCount && !ReadingSettings.Current.Suspended;

        internal void Observe()
        {
            if (!ReadingSettings.Current.Suspended && _action.WasPressedThisFrame() && _cooldown.Accept())
                _frame = Time.frameCount;
        }
    }
}
