using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphDialogue;
using Faolline.GraphDialogue.Reading;
using Faolline.GraphLogging;

namespace Faolline.GraphDialogue.UI
{
    /// <summary>
    /// UI Toolkit (UIDocument) dialogue view. Renders the line/speaker into <see cref="Label"/>s and the
    /// choices either by creating one <see cref="Button"/> per option (Dynamic) or by reusing buttons
    /// predefined in the UXML (Slots). Displays already-resolved strings; no localization performed.
    /// </summary>
    public class UIToolkitDialogueView : DialogueViewBase, IDialogueInteractiveView
    {
        /// <summary>How choices are rendered.</summary>
        public enum ChoiceDisplayMode { Dynamic, Slots }

        [Header("UI Document")]
        [SerializeField] private UIDocument document;

        [Header("Element names (UXML)")]
        [SerializeField] private string lineElementName = "line-text";
        [SerializeField] private string speakerElementName = "speaker-name";
        [SerializeField] private string choicesContainerName = "choices-container";

        [Header("Choices")]
        [SerializeField] private ChoiceDisplayMode choiceMode = ChoiceDisplayMode.Dynamic;
        [SerializeField] private string choiceButtonClass = "dialogue-choice";
        [SerializeField] private string choiceSlotPrefix = "choice-";
        [SerializeField] private int maxChoiceSlots = 9;

        [Header("Controls (used by DialogueControls)")]
        [SerializeField, Tooltip("Element a click or tap advances. Not found: the parent of the line label.")]
        private string advanceElementName = "dialogue-root";

        [Header("Reading settings")]
        [SerializeField, Tooltip("Panel behind the text, for the player's background opacity. Not found: the parent " +
            "of the line label, if it has a visible background.")]
        private string backgroundElementName = "line-panel";

        private const string DisabledClass = "disabled";

        private readonly UIToolkitTextScale _textScale = new UIToolkitTextScale();
        private readonly Dictionary<Button, bool> _suspended = new Dictionary<Button, bool>();
        private VisualElement _background;
        private StyleColor _authoredBackground;
        private Color _authoredColor;

        private VisualElement _advanceElement;

        /// <inheritdoc/>
        public event Action AdvanceRequested;

        private VisualElement _root;
        private Label _lineLabel;
        private Label _speakerLabel;
        private VisualElement _choicesContainer;
        private bool _bound;

        private void OnEnable() => _bound = false; // re-bind after enable (document may not be ready in tests)

        // ── Rendering ────────────────────────────────────────────────────────────────

        public override void ShowLine(LineStep step)
        {
            EnsureBound();
            ClearChoices();
            SetText(_speakerLabel, step?.ResolvedSpeakerName);
            if (_speakerLabel != null) _speakerLabel.style.color = ResolveNameColor(step?.SpeakerId);
            ShowText(s => SetText(_lineLabel, s), step?.ResolvedText);

            RequestAvatarSwap(step?.SpeakerId, step?.ExpressionKey);
            OnStepShown();
        }

        public override void ShowChoices(ChoiceStep step)
        {
            EnsureBound();
            SetText(_lineLabel, string.Empty);
            SetText(_speakerLabel, string.Empty);
            ClearChoices();

            var options = step?.Options;
            if (options == null) return;

            if (choiceMode == ChoiceDisplayMode.Slots) RenderSlots(options);
            else RenderDynamic(options);
            OnStepShown();
        }

        public override void HideAll()
        {
            EnsureBound();
            SetText(_lineLabel, string.Empty);
            SetText(_speakerLabel, string.Empty);
            ClearChoices();
            ClearAvatarsOnHide();
        }

        // ── Reading settings ─────────────────────────────────────────────────────────

        /// <inheritdoc/>
        protected override void ApplyReadingSettings(DialogueReadingSettings settings)
        {
            if (!_bound) return;
            _textScale.Apply(_speakerLabel, settings.TextScale);
            _textScale.Apply(_lineLabel, settings.TextScale);
            foreach (var button in ChoiceButtons()) _textScale.Apply(button, settings.TextScale);
            ApplyBackground(settings.BackgroundOpacity);
            ApplySuspension(settings.TimersSuspended);
        }

        private void ApplyBackground(float opacity)
        {
            var panel = _background;
            if (panel == null || panel.panel != _root?.panel)
            {
                if (opacity < 0f) return;
                panel = _root?.Q<VisualElement>(backgroundElementName) ?? _lineLabel?.parent;
                if (panel == null) return;
                var inline = panel.style.backgroundColor;
                Color color;
                if (inline.keyword == StyleKeyword.Undefined) color = inline.value;
                else if (panel.panel != null && !float.IsNaN(panel.layout.width)) color = panel.resolvedStyle.backgroundColor;
                else
                {
                    panel.UnregisterCallback<GeometryChangedEvent>(OnBackgroundLaidOut);
                    panel.RegisterCallback<GeometryChangedEvent>(OnBackgroundLaidOut);
                    return;
                }
                if (color.a <= 0f) return;
                _background = panel;
                _authoredBackground = inline;
                _authoredColor = color;
            }

            var tinted = _authoredColor;
            tinted.a = opacity;
            _background.style.backgroundColor = opacity < 0f ? _authoredBackground : new StyleColor(tinted);
        }

        private void OnBackgroundLaidOut(GeometryChangedEvent e)
        {
            ((VisualElement)e.currentTarget).UnregisterCallback<GeometryChangedEvent>(OnBackgroundLaidOut);
            ApplyBackground(DialogueReadingSettings.Current.BackgroundOpacity);
        }

        // Focus and availability are different things: an option keeps the state the dialogue gave it.
        private void ApplySuspension(bool suspended)
        {
            if (!suspended)
            {
                foreach (var pair in _suspended) pair.Key.focusable = pair.Value;
                _suspended.Clear();
                return;
            }

            foreach (var button in ChoiceButtons())
            {
                if (!_suspended.ContainsKey(button)) _suspended.Add(button, button.focusable);
                button.Blur();
                button.focusable = false;
            }
        }

        // ── Controls ─────────────────────────────────────────────────────────────────

        /// <inheritdoc/>
        public void FocusFirstChoice()
        {
            EnsureBound();
            var controller = _root?.panel?.focusController;
            if (controller == null || DialogueReadingSettings.Current.TimersSuspended) return;
            if (controller.focusedElement is VisualElement focused && IsShown(focused)) return;

            foreach (var button in ChoiceButtons())
                if (button.enabledSelf && IsShown(button)) { button.Focus(); return; }
        }

        private IEnumerable<Button> ChoiceButtons()
        {
            if (choiceMode == ChoiceDisplayMode.Dynamic)
            {
                if (_choicesContainer == null) yield break;
                foreach (var button in _choicesContainer.Query<Button>().ToList()) yield return button;
                yield break;
            }
            for (int i = 0; i < maxChoiceSlots; i++)
            {
                var slot = _root?.Q<Button>($"{choiceSlotPrefix}{i}");
                if (slot != null) yield return slot;
            }
        }

        private static bool IsShown(VisualElement element)
        {
            if (element.panel == null) return false;
            for (var e = element; e != null; e = e.hierarchy.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        private void BindAdvanceElement()
        {
            _advanceElement?.UnregisterCallback<ClickEvent>(OnClick);
            _advanceElement = _root.Q<VisualElement>(advanceElementName) ?? _lineLabel?.parent ?? _lineLabel;
            _advanceElement?.RegisterCallback<ClickEvent>(OnClick);
        }

        private void OnClick(ClickEvent e) => HandleClick(e.target as VisualElement);

        // A click on a choice button is a choice, not an advance.
        internal void HandleClick(VisualElement target)
        {
            for (var e = target; e != null; e = e.hierarchy.parent)
                if (e is Button) return;
            AdvanceRequested?.Invoke();
        }

        // ── Choice rendering ─────────────────────────────────────────────────────────

        private void RenderDynamic(IReadOnlyList<ChoiceOption> options)
        {
            if (_choicesContainer == null) return;
            foreach (var option in options)
            {
                if (option == null) continue;
                var choiceId = option.ChoiceId;
                var button = new Button(() => RaiseChoiceSelected(choiceId)) { text = option.ResolvedLabel };
                if (!string.IsNullOrEmpty(choiceButtonClass)) button.AddToClassList(choiceButtonClass);
                SetEnabledState(button, option.Available);
                _choicesContainer.Add(button);
            }
        }

        private void RenderSlots(IReadOnlyList<ChoiceOption> options)
        {
            if (_root == null) return;
            int shown = 0;
            for (int i = 0; i < maxChoiceSlots; i++)
            {
                var slot = _root.Q<Button>($"{choiceSlotPrefix}{i}");
                if (slot == null) continue;

                if (i < options.Count && options[i] != null)
                {
                    var option = options[i];
                    var choiceId = option.ChoiceId;
                    slot.text = option.ResolvedLabel;
                    slot.style.display = DisplayStyle.Flex;
                    SetEnabledState(slot, option.Available);
                    slot.clickable = new Clickable(() => RaiseChoiceSelected(choiceId));
                    shown++;
                }
                else
                {
                    slot.style.display = DisplayStyle.None;
                }
            }
            if (options.Count > shown)
                Logging.Warning("GraphDialogue.Runtime", $"UIToolkitDialogueView: {options.Count} options but only " +
                    $"{shown} slot(s) found with prefix '{choiceSlotPrefix}' — extra options are not shown.");
        }

        private void ClearChoices()
        {
            if (choiceMode == ChoiceDisplayMode.Dynamic)
            {
                foreach (var button in ChoiceButtons())
                {
                    _textScale.Forget(button);
                    _suspended.Remove(button);
                }
                _choicesContainer?.Clear();
            }
            else if (_root != null)
                for (int i = 0; i < maxChoiceSlots; i++)
                {
                    var slot = _root.Q<Button>($"{choiceSlotPrefix}{i}");
                    if (slot != null) { slot.text = string.Empty; slot.style.display = DisplayStyle.None; }
                }
        }

        // ── Binding ──────────────────────────────────────────────────────────────────

        private void EnsureBound()
        {
            if (_bound) return;
            if (document == null) return;
            var root = document.rootVisualElement;
            if (root == null) return;
            _root = root;
            _lineLabel = root.Q<Label>(lineElementName);
            _speakerLabel = root.Q<Label>(speakerElementName);
            _choicesContainer = root.Q<VisualElement>(choicesContainerName);
            BindAdvanceElement();
            _bound = true;
        }

        private static void SetText(Label label, string value)
        {
            if (label != null) label.text = value ?? string.Empty;
        }

        private static void SetEnabledState(Button button, bool available)
        {
            button.SetEnabled(available);
            if (available) button.RemoveFromClassList(DisabledClass);
            else button.AddToClassList(DisabledClass);
        }

        // ── Test seam ──────────────────────────────────────────────────────────────
        // Wires the element tree directly so EditMode tests need no UIDocument/panel.

        internal void ConfigureForTest(VisualElement root, Label line, Label speaker,
            VisualElement choicesContainer, ChoiceDisplayMode mode)
        {
            _root = root;
            _lineLabel = line;
            _speakerLabel = speaker;
            _choicesContainer = choicesContainer;
            choiceMode = mode;
            BindAdvanceElement();
            _bound = true;
        }
    }
}
