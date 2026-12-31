using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Put it on a <see cref="UIDocument"/>: elements of the class <c>a11y-text</c> follow the player's text size,
    /// those of the class <c>a11y-panel</c> the background opacity, including elements added while the game runs.
    /// Marking a container makes all its texts follow. While <see cref="ReadingSettings.HighContrast"/> is on, the
    /// document's root has the class <see cref="ToolkitContrast.OnClass"/>, for the game's styles. No other code is needed.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ToolkitReadingApplier : MonoBehaviour
    {
        /// <summary>USS class of a text, or a container of texts, that follows the text size.</summary>
        public const string TextClass = "a11y-text";

        /// <summary>USS class of a panel that follows the background opacity.</summary>
        public const string PanelClass = "a11y-panel";

        private readonly List<TextElement> _texts = new List<TextElement>();
        private bool _changed;

        private void LateUpdate()
        {
            var settings = ReadingSettings.Current;
            bool differs = !Mathf.Approximately(settings.TextScale, 1f) || settings.BackgroundOpacity >= 0f
                || settings.HighContrast;
            // At the authored values there is nothing to look for, once they have been given back.
            if (!differs && !_changed) return;
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null) return;
            Apply(root);
            _changed = differs;
        }

        internal void Apply(VisualElement root)
        {
            var settings = ReadingSettings.Current;
            root.EnableInClassList(ToolkitContrast.OnClass, settings.HighContrast);
            _texts.Clear();
            root.Query(className: TextClass).ForEach(marked =>
            {
                if (marked is TextElement text) _texts.Add(text);
                marked.Query<TextElement>().ForEach(_texts.Add);
            });
            foreach (var text in _texts) ToolkitTextScale.Capture(text);
            foreach (var text in _texts) ToolkitTextScale.Apply(text, settings.TextScale);
            root.Query(className: PanelClass)
                .ForEach(panel => ToolkitPanelOpacity.Apply(panel, settings.BackgroundOpacity));
        }
    }
}
