using System.Collections.Generic;
using Faolline.Accessibility.Editor;
using Faolline.Graph.Dialogue.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>The texts the dialogue views and backlogs size themselves.</summary>
    public sealed class DialogueTextSizer : ITextSizer
    {
        private static readonly string[] CanvasFields = { "lineText", "speakerText", "choiceButtons", "entryTemplate" };

        public IEnumerable<GameObject> SizedObjects(Component component)
        {
            if (!(component is CanvasDialogueView) && !(component is CanvasDialogueBacklog)) yield break;
            var serialized = new SerializedObject(component);
            foreach (var field in CanvasFields)
            {
                var property = serialized.FindProperty(field);
                if (property == null) continue;
                int count = property.isArray ? property.arraySize : 1;
                for (int i = 0; i < count; i++)
                {
                    var value = property.isArray ? property.GetArrayElementAtIndex(i) : property;
                    if (value.objectReferenceValue is Component referenced) yield return referenced.gameObject;
                }
            }
        }

        public bool Sizes(Component component, UIDocument document, VisualElement element)
        {
            if (!(component is UIToolkitDialogueView)) return false;
            var view = new SerializedObject(component);
            if (view.FindProperty("document").objectReferenceValue != document) return false;
            string Named(string field) => view.FindProperty(field).stringValue;

            if (element.name == Named("lineElementName") || element.name == Named("speakerElementName")) return true;
            if (element.ClassListContains(Named("choiceButtonClass"))) return true;
            if (element is Button && element.name.StartsWith(Named("choiceSlotPrefix"))) return true;
            for (var e = element.parent; e != null; e = e.parent)
                if (e.name == Named("choicesContainerName")) return true;
            return false;
        }
    }
}
