using Faolline.GraphCore;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Faolline.GraphDialogue;
using Faolline.Accessibility;

namespace Faolline.GraphDialogue.UI
{
    /// <summary>
    /// Canvas (UGUI + TextMeshPro) dialogue view. Renders the line/speaker into <see cref="TMP_Text"/>
    /// fields and the choices onto a fixed set of <see cref="Button"/>s. Displays already-resolved
    /// strings; performs no localization. Choice clicks raise <see cref="IDialogueView.ChoiceSelected"/>.
    /// </summary>
    public class CanvasDialogueView : DialogueViewBase, IDialogueInteractiveView
    {
        [Header("Text")]
        [SerializeField] private TMP_Text lineText;
        [SerializeField] private TMP_Text speakerText;

        [Header("Choices")]
        [SerializeField] private GameObject choicesContainer;
        [SerializeField] private List<Button> choiceButtons = new List<Button>();

        [Header("Controls (used by DialogueControls)")]
        [SerializeField, Tooltip("Area a click or tap advances. Empty: the parent of the line text.")]
        private RectTransform advanceArea;
        [SerializeField, Tooltip("Tint of the focused choice button, for keyboard and gamepad.")]
        private Color focusedChoiceColor = new Color(1f, 0.82f, 0.25f);

        [Header("Reading settings")]
        [SerializeField, Tooltip("Panel behind the text, for the player's background opacity. Empty: the advance " +
            "area or the parent of the line text, if it is visible.")]
        private Graphic background;

        private readonly Dictionary<CanvasGroup, (bool interactable, bool blocks)> _suspended =
            new Dictionary<CanvasGroup, (bool, bool)>();

        private readonly CanvasDialogueContrast _contrast = new CanvasDialogueContrast();
        private Action _advanceRequested;
        private bool _hasLine;
        private bool _hasName;
        private DialoguePointerRelay _relay;

        /// <inheritdoc/>
        public event Action AdvanceRequested
        {
            add { _advanceRequested += value; EnsureRelay(); }
            remove => _advanceRequested -= value;
        }

        // ── Rendering ────────────────────────────────────────────────────────────────

        public override void ShowLine(LineStep step)
        {
            if (choicesContainer) choicesContainer.SetActive(false);
            DeactivateAllChoices();

            _contrast.Restore(); // before the colours of this step are set
            _hasLine = true;
            _hasName = !string.IsNullOrEmpty(step?.ResolvedSpeakerName);
            SetText(speakerText, step?.ResolvedSpeakerName);
            if (speakerText != null) speakerText.color = ResolveNameColor(step?.SpeakerId);
            ShowText(s => SetText(lineText, s), step?.ResolvedText);

            RequestAvatarSwap(step?.SpeakerId, step?.ExpressionKey);
            OnStepShown();
        }

        public override void ShowChoices(ChoiceStep step)
        {
            SetText(lineText, string.Empty);
            SetText(speakerText, string.Empty);

            if (choicesContainer) choicesContainer.SetActive(true);
            DeactivateAllChoices();

            _contrast.Restore();
            _hasLine = _hasName = false;
            var options = step?.Options;
            if (options == null) return;

            if (options.Count > choiceButtons.Count)
                GraphWarnings.Once(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this) + "|buttons|" + options.Count, $"[GraphDialogue] CanvasDialogueView: {options.Count} options but only " +
                    $"{choiceButtons.Count} choice buttons — extra options are not shown.");

            for (int i = 0; i < choiceButtons.Count && i < options.Count; i++)
            {
                var button = choiceButtons[i];
                var option = options[i];
                if (button == null || option == null) continue;

                button.gameObject.SetActive(true);
                button.interactable = option.Available;
                SetText(button.GetComponentInChildren<TMP_Text>(), option.ResolvedLabel);

                var choiceId = option.ChoiceId;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => RaiseChoiceSelected(choiceId));
            }
            OnStepShown();
        }

        public override void HideAll()
        {
            _contrast.Restore();
            _hasLine = _hasName = false;
            if (choicesContainer) choicesContainer.SetActive(false);
            SetText(lineText, string.Empty);
            SetText(speakerText, string.Empty);
            DeactivateAllChoices();
            ClearAvatarsOnHide();
        }

        // ── Reading settings ─────────────────────────────────────────────────────────

        /// <inheritdoc/>
        protected override void ApplyReadingSettings(ReadingSettings settings)
        {
            _contrast.Restore();
            CanvasTextScale.Apply(speakerText, settings.TextScale);
            CanvasTextScale.Apply(lineText, settings.TextScale);
            foreach (var button in choiceButtons)
                if (button != null) CanvasTextScale.Apply(button.GetComponentInChildren<TMP_Text>(true), settings.TextScale);
            ApplyBackground(settings.BackgroundOpacity);
            if (settings.HighContrast) _contrast.Apply(lineText, speakerText, choiceButtons, Background(), _hasLine, _hasName);
            ApplySuspension(settings.Suspended);
        }

        private void ApplyBackground(float opacity)
        {
            if (background != null) CanvasPanelOpacity.Apply(background, opacity);
            // An invisible graphic is a click catcher, not a panel: it is left alone.
            else CanvasPanelOpacity.Apply(FindBackground(), opacity, skipInvisible: true);
        }

        // The panel high contrast paints: an invisible one is a click catcher.
        private Graphic Background()
        {
            var panel = background != null ? background : FindBackground();
            return panel != null && (background != null || panel.color.a > 0f) ? panel : null;
        }

        private Graphic FindBackground()
        {
            var area = advanceArea != null ? advanceArea.transform : lineText != null ? lineText.transform.parent : null;
            return area != null ? area.GetComponent<Graphic>() : null;
        }

        private void ApplySuspension(bool suspended)
        {
            if (!suspended)
            {
                foreach (var pair in _suspended)
                {
                    if (pair.Key == null) continue;
                    pair.Key.interactable = pair.Value.interactable;
                    pair.Key.blocksRaycasts = pair.Value.blocks;
                }
                _suspended.Clear();
                return;
            }

            Deselect();
            if (choicesContainer != null) Suspend(choicesContainer);
            else
                foreach (var button in choiceButtons)
                    if (button != null) Suspend(button.gameObject);
        }

        private void Suspend(GameObject target)
        {
            if (!target.TryGetComponent<CanvasGroup>(out var group)) group = target.AddComponent<CanvasGroup>();
            if (!_suspended.ContainsKey(group)) _suspended.Add(group, (group.interactable, group.blocksRaycasts));
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        // ── Controls ─────────────────────────────────────────────────────────────────

        /// <inheritdoc/>
        public void FocusFirstChoice()
        {
            var events = EventSystem.current;
            if (events == null || ReadingSettings.Current.Suspended) return;
            var selected = events.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy) return;

            Button first = null;
            foreach (var button in choiceButtons)
            {
                if (button == null || !button.gameObject.activeInHierarchy || !button.interactable) continue;
                var colors = button.colors;
                colors.selectedColor = ReadingSettings.Current.HighContrast
                    ? button.targetGraphic is TMP_Text ? CanvasDialogueContrast.FocusedText : CanvasDialogueContrast.Focused
                    : focusedChoiceColor;
                button.colors = colors;
                if (first == null) first = button;
            }
            if (first != null) events.SetSelectedGameObject(first.gameObject);
        }

        private void EnsureRelay()
        {
            if (_relay != null) return;
            var area = advanceArea != null ? advanceArea.transform
                : lineText == null ? null
                : lineText.transform.parent != null ? lineText.transform.parent : lineText.transform;
            if (area == null) return;
            _relay = area.gameObject.AddComponent<DialoguePointerRelay>();
            _relay.Clicked = () => _advanceRequested?.Invoke();
        }

        // A hidden button that stayed selected would be confirmed by the next press once shown again.
        private void Deselect()
        {
            var events = EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;
            if (selected == null) return;
            foreach (var button in choiceButtons)
                if (button != null && button.gameObject == selected) { events.SetSelectedGameObject(null); return; }
        }

        // ── Helpers ──────────────────────────────────────────────────────────────────

        private void DeactivateAllChoices()
        {
            Deselect();
            foreach (var b in choiceButtons)
            {
                if (b == null) continue;
                b.onClick.RemoveAllListeners();
                if (b.gameObject.activeSelf) b.gameObject.SetActive(false);
            }
        }

        private static void SetText(TMP_Text label, string value)
        {
            if (label != null) label.text = value ?? string.Empty;
        }

        // ── Test seam ──────────────────────────────────────────────────────────────
        // Lets EditMode tests wire fields without a prefab.

        internal void ConfigureForTest(TMP_Text line, TMP_Text speaker, GameObject container, List<Button> buttons)
        {
            lineText = line;
            speakerText = speaker;
            choicesContainer = container;
            choiceButtons = buttons ?? new List<Button>();
        }
    }
}
