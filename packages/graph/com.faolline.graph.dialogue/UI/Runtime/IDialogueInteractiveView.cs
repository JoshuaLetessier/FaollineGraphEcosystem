using System;

namespace Faolline.Graph.Dialogue.UI
{
    /// <summary>
    /// What a view adds for <see cref="DialogueControls"/>: advancing by pointer or touch, and giving keyboard and
    /// gamepad a starting point among the choices. Optional for a custom view. Nothing happens until
    /// <see cref="DialogueControls"/> uses it.
    /// </summary>
    public interface IDialogueInteractiveView
    {
        /// <summary>Raised when the player clicks or taps the dialogue, outside the choice buttons.</summary>
        event Action AdvanceRequested;

        /// <summary>
        /// Highlights and focuses the first available choice, unless something is already focused. Moving between
        /// choices and confirming is then the UI system's own navigation.
        /// </summary>
        void FocusFirstChoice();
    }
}
