using System.Collections.Generic;
using Faolline.Accessibility.Editor;
using Faolline.Graph.Dialogue.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>The speakers' name colours, which the dialogue views give the speaker's text.</summary>
    public sealed class DialogueTextColors : ITextColors
    {
        public IEnumerable<(string name, Color color)> Colors(AuditContext context, Component component, UIDocument document,
            VisualElement element)
        {
            if (!(component is UIToolkitDialogueView)) return System.Array.Empty<(string, Color)>();
            var view = new SerializedObject(component);
            var named = view.FindProperty("document").objectReferenceValue == document
                && element.name == view.FindProperty("speakerElementName").stringValue;
            return named ? SpeakerColors(context) : System.Array.Empty<(string, Color)>();
        }

        public IEnumerable<(string name, Color color)> Colors(AuditContext context, Component component, Component text)
            => component is CanvasDialogueView
               && new SerializedObject(component).FindProperty("speakerText").objectReferenceValue == text
                ? SpeakerColors(context)
                : System.Array.Empty<(string, Color)>();

        // Those that go into the build: a speaker nothing uses is never shown.
        private static IEnumerable<(string, Color)> SpeakerColors(AuditContext context)
        {
            foreach (var (_, speaker) in context.Assets<Speaker>())
                if (speaker != null) yield return (speaker.name, speaker.NameColor);
        }
    }
}
