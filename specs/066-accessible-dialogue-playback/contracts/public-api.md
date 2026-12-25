# Public API added (graphdialoguesystem 0.29.0)

Additive only. Signatures to confirm while writing the tests.

```csharp
namespace Faolline.GraphDialogue.Reading
{
    public enum AutoAdvanceMode { Authored, On, Off }

    public sealed class DialogueReadingSettings
    {
        public static DialogueReadingSettings Current { get; }
        public float TextSpeed { get; set; }
        public bool InstantText { get; set; }
        public AutoAdvanceMode AutoAdvance { get; set; }
        public float AutoAdvanceDelay { get; set; }
        public float DelayPerCharacter { get; set; }
        public float ChoiceTimeMultiplier { get; set; }
        public bool NoChoiceTimeLimit { get; set; }
        public bool TimersSuspended { get; set; }
        public event Action Changed;
        public ReadingSettingsData Capture();
        public void Apply(ReadingSettingsData data);
        public void ResetToDefaults();
    }

    [Serializable] public sealed class ReadingSettingsData { /* one public field per saved setting */ }
}

namespace Faolline.GraphDialogue.UI
{
    public interface IDialogueInteractiveView
    {
        event Action AdvanceRequested;   // click or tap on the dialogue, not on a choice
        void FocusFirstChoice();
    }

    public sealed class DialogueControls : MonoBehaviour
    {
        public void Bind(DialoguePlaybackController controller, IDialogueView view);
        public void Unbind();
        public InputAction AdvanceAction { get; }   // with the Input System
    }
}
```

`CanvasDialogueView` and `UIToolkitDialogueView` implement `IDialogueInteractiveView`. A custom view may; `IDialogueView`
does not change. `DialogueDriver` binds a `DialogueControls` found on its GameObject and then stops reading Space and
1–9 itself.
