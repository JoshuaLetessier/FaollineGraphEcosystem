using System.Collections.Generic;
using Faolline.Accessibility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Graph.Dialogue.UI
{
    /// <summary>
    /// High contrast of the UI Toolkit dialogue view. The texts and their panel are coloured inline, which a document's
    /// own styles cannot override, and given back afterwards; buttons are left to the style sheet, so that their focus
    /// and disabled states stay.
    /// </summary>
    internal sealed class ToolkitDialogueContrast
    {
        private readonly List<(VisualElement element, StyleColor color, StyleColor background)> _painted =
            new List<(VisualElement, StyleColor, StyleColor)>();

        public void Apply(VisualElement panel, params VisualElement[] texts)
        {
            Restore();
            if (panel != null)
            {
                // The authored opacity is remembered before the panel turns black.
                ToolkitPanelOpacity.Apply(panel, 1f, skipInvisible: true);
                ToolkitPanelOpacity.Apply(panel, -1f);
                Paint(panel, panel.style.color, Color.black);
            }
            foreach (var text in texts)
                if (text != null) Paint(text, Color.white, Color.black);
        }

        public void Restore()
        {
            foreach (var (element, color, background) in _painted)
            {
                element.style.color = color;
                element.style.backgroundColor = background;
            }
            _painted.Clear();
        }

        private void Paint(VisualElement element, StyleColor color, Color background)
        {
            _painted.Add((element, element.style.color, element.style.backgroundColor));
            element.style.color = color;
            element.style.backgroundColor = background;
        }
    }
}
