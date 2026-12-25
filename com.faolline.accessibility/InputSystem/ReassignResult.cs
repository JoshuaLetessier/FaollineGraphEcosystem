using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Faolline.Accessibility
{
    /// <summary>The outcome of a reassignment, for the options screen.</summary>
    public sealed class ReassignResult
    {
        /// <summary>What happened.</summary>
        public ReassignStatus Status { get; }

        /// <summary>The key that was to be reassigned.</summary>
        public BindingRef Target { get; }

        /// <summary>The requested control path, or null when cancelled.</summary>
        public string Path { get; }

        /// <summary>The commands already using the key.</summary>
        public IReadOnlyList<BindingRef> Conflicts { get; }

        internal ReassignResult(ReassignStatus status, InputAction action, int bindingIndex, string path,
            IReadOnlyList<BindingRef> conflicts = null)
        {
            Status = status;
            Target = new BindingRef(action, bindingIndex);
            Path = path;
            Conflicts = conflicts ?? Array.Empty<BindingRef>();
        }
    }
}
