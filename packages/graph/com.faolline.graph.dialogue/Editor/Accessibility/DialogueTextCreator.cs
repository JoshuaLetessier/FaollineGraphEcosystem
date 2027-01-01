using System.Collections.Generic;
using Faolline.Accessibility.Editor;
using Faolline.Graph.Dialogue.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>The choices and history entries the UI Toolkit dialogue views create during play.</summary>
    public sealed class DialogueTextCreator : ITextCreator
    {
        public IEnumerable<TextElement> Create(Component component, UIDocument document, VisualElement root)
        {
            if (component is UIToolkitDialogueView)
            {
                var view = new SerializedObject(component);
                if (view.FindProperty("choiceMode").enumValueIndex != (int)UIToolkitDialogueView.ChoiceDisplayMode.Dynamic)
                    yield break;
                var choice = Added(view, document, root, "choicesContainerName", "choiceButtonClass", new Button(), "choice");
                if (choice == null) yield break;
                yield return choice;
                // Disabled choices are styled apart, and have their own minimum.
                var disabled = Added(view, document, root, "choicesContainerName", "choiceButtonClass", new Button(), "disabled choice");
                disabled.AddToClassList("disabled");
                disabled.SetEnabled(false);
                yield return disabled;
            }
            else if (component is UIToolkitDialogueBacklog)
            {
                var entry = Added(new SerializedObject(component), document, root, "containerName", "entryClass",
                    new Label(), "history entry");
                if (entry != null) yield return entry;
            }
        }

        private static TextElement Added(SerializedObject component, UIDocument document, VisualElement root,
            string containerField, string classField, TextElement text, string name)
        {
            if (component.FindProperty("document").objectReferenceValue != document) return null;
            var container = root.Q(component.FindProperty(containerField).stringValue);
            if (container == null) return null;
            text.name = name;
            var style = component.FindProperty(classField).stringValue;
            if (!string.IsNullOrEmpty(style)) text.AddToClassList(style);
            container.Add(text);
            return text;
        }
    }
}
