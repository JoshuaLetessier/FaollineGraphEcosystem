using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Faolline.Graph.Dialogue.UI
{
    /// <summary>
    /// High contrast of the canvas dialogue view: white texts on black, and the authored colours back afterwards.
    /// A text with no panel behind it gets a black backing.
    /// </summary>
    internal sealed class CanvasDialogueContrast
    {
        /// <summary>The focused choice: white stays at 7:1 on it.</summary>
        public static readonly Color Focused = new Color32(0, 80, 170, 255);

        /// <summary>The focused choice of a button that is only its text.</summary>
        public static readonly Color FocusedText = new Color32(255, 210, 64, 255);

        private const string BackingName = "High contrast backing";
        private static readonly Color Disabled = new Color32(170, 170, 170, 255);

        private readonly List<(Graphic graphic, Color color)> _graphics = new List<(Graphic, Color)>();
        private readonly List<(Button button, ColorBlock colors)> _buttons = new List<(Button, ColorBlock)>();
        private readonly List<(TMP_Text text, bool gradient, bool tags)> _texts = new List<(TMP_Text, bool, bool)>();
        private readonly Dictionary<RectTransform, Image> _backings = new Dictionary<RectTransform, Image>();

        /// <param name="line">The line text.</param>
        /// <param name="speaker">The speaker's name.</param>
        /// <param name="buttons">The choice buttons.</param>
        /// <param name="panel">The visible panel behind the texts, or null.</param>
        /// <param name="hasLine">A line is shown: it may get a backing, even while it is still being typed.</param>
        /// <param name="hasName">A speaker's name is shown.</param>
        public void Apply(TMP_Text line, TMP_Text speaker, List<Button> buttons, Graphic panel, bool hasLine, bool hasName)
        {
            Restore();
            if (panel != null) Paint(panel, Color.black);
            Show(line, panel, hasLine);
            Show(speaker, panel, hasName);
            foreach (var button in buttons)
                if (button != null) Choice(button);
        }

        private void Show(TMP_Text text, Graphic panel, bool shown)
        {
            if (text == null) return;
            White(text, Color.white);
            if (shown && (panel == null || !text.transform.IsChildOf(panel.transform))) Back(text.rectTransform);
        }

        // Gradients and colour tags would put other colours over the one set.
        private void White(TMP_Text text, Color color)
        {
            Paint(text, color);
            _texts.Add((text, text.enableVertexGradient, text.overrideColorTags));
            text.enableVertexGradient = false;
            text.overrideColorTags = true;
        }

        private void Choice(Button button)
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            var graphic = button.targetGraphic;
            var tinted = button.transition == Selectable.Transition.ColorTint;
            // A button that is only its text: the tints colour the letters, over a backing.
            var textOnly = graphic == null || graphic == label;
            if (label != null)
            {
                White(label, textOnly && tinted || button.interactable ? Color.white : Disabled);
                if (textOnly) Back(label.rectTransform);
            }
            if (graphic == null) return;
            if (!tinted)
            {
                if (!textOnly) Paint(graphic, Color.black);
                return;
            }
            // The control's tints multiply its graphic: the graphic is made white and the tints carry the colours.
            if (!textOnly) Paint(graphic, Color.white);
            _buttons.Add((button, button.colors));
            var colors = button.colors;
            colors.normalColor = colors.highlightedColor = colors.pressedColor = textOnly ? Color.white : Color.black;
            colors.disabledColor = textOnly ? Disabled : Color.black;
            if (!textOnly) colors.highlightedColor = new Color32(40, 40, 40, 255);
            colors.selectedColor = textOnly ? FocusedText : Focused;
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }

        /// <summary>The same for a history: white entries on their panel, or on a backing behind all of them.</summary>
        public void ApplyHistory(IEnumerable<TMP_Text> entries, Graphic panel, RectTransform content)
        {
            Restore();
            if (panel != null) Paint(panel, Color.black);
            else Back(content);
            foreach (var entry in entries) White(entry, Color.white);
        }

        public void Restore()
        {
            // Last painted first, so that a graphic painted twice gets its authored colour.
            for (int i = _graphics.Count - 1; i >= 0; i--)
                if (_graphics[i].graphic != null) _graphics[i].graphic.color = _graphics[i].color;
            foreach (var (button, colors) in _buttons)
                if (button != null) button.colors = colors;
            foreach (var backing in _backings.Values)
                if (backing != null) backing.enabled = false;
            foreach (var (text, gradient, tags) in _texts)
            {
                if (text == null) continue;
                text.enableVertexGradient = gradient;
                text.overrideColorTags = tags;
            }
            _graphics.Clear();
            _buttons.Clear();
            _texts.Clear();
        }

        private void Paint(Graphic graphic, Color color)
        {
            _graphics.Add((graphic, graphic.color));
            graphic.color = color;
        }

        // A sibling drawn just before the text, covering it.
        private void Back(RectTransform over)
        {
            if (over.parent == null) return;
            if (!_backings.TryGetValue(over, out var backing) || backing == null)
            {
                var go = new GameObject(BackingName, typeof(RectTransform), typeof(LayoutElement));
                go.GetComponent<LayoutElement>().ignoreLayout = true;
                go.transform.SetParent(over.parent, false);
                go.transform.SetSiblingIndex(over.GetSiblingIndex());
                backing = go.AddComponent<Image>();
                backing.color = Color.black;
                backing.raycastTarget = false;
                _backings[over] = backing;
            }
            var from = over;
            var to = backing.rectTransform;
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.anchoredPosition = from.anchoredPosition;
            to.sizeDelta = from.sizeDelta;
            backing.enabled = true;
        }
    }
}
