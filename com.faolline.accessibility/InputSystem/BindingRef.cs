using UnityEngine.InputSystem;

namespace Faolline.Accessibility
{
    /// <summary>One key of one command.</summary>
    public readonly struct BindingRef
    {
        /// <summary>The command.</summary>
        public InputAction Action { get; }

        /// <summary>Index of the key in <see cref="InputAction.bindings"/>.</summary>
        public int BindingIndex { get; }

        /// <summary>Creates a reference to a command's key.</summary>
        public BindingRef(InputAction action, int bindingIndex)
        {
            Action = action;
            BindingIndex = bindingIndex;
        }
    }
}
