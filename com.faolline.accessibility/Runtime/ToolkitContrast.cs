using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility
{
    /// <summary>
    /// High contrast in UI Toolkit, as the ready-made views do it: mark the elements with these classes, then call
    /// <see cref="Apply"/> on an element around them.
    /// </summary>
    public static class ToolkitContrast
    {
        /// <summary>USS class put around everything while high contrast is on.</summary>
        public const string OnClass = "a11y-high-contrast";

        /// <summary>A text: white on black.</summary>
        public const string TextClass = "a11y-contrast-text";

        /// <summary>A panel behind texts: black.</summary>
        public const string PanelClass = "a11y-contrast-panel";

        /// <summary>A button: white on black, black on yellow when focused, grey when disabled.</summary>
        public const string ChoiceClass = "a11y-contrast-choice";

        private static StyleSheet _sheet;

        /// <summary>Turns high contrast on or off for the marked elements under <paramref name="root"/>.</summary>
        public static void Apply(VisualElement root, bool on)
        {
            if (root == null) return;
            root.EnableInClassList(OnClass, on);
            if (!on) return;
            if (_sheet == null) _sheet = Resources.Load<StyleSheet>("Faolline/AccessibilityHighContrast");
            if (_sheet != null && !root.styleSheets.Contains(_sheet)) root.styleSheets.Add(_sheet);
        }
    }
}
