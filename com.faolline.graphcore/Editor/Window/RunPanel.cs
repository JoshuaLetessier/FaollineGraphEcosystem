using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>What a Run step is, for <see cref="RunPanel"/>.</summary>
    public enum RunStepKind
    {
        /// <summary>A node is being run (no text to read).</summary>
        Node,
        /// <summary>A line to read: speaker + text, Continue to go on.</summary>
        Line,
        /// <summary>A choice to make: one button per option.</summary>
        Choice,
        /// <summary>The run waits for a signal or a timer.</summary>
        Waiting,
        /// <summary>The run has ended.</summary>
        Ended,
        /// <summary>The run cannot go on (no valid branch).</summary>
        Stuck
    }

    /// <summary>One option offered at a choice, for <see cref="RunPanel"/>.</summary>
    public sealed class RunChoiceItem
    {
        public string Id;
        public string Label;
        /// <summary>False: shown greyed, with <see cref="Reason"/> (the condition that blocks it).</summary>
        public bool Available = true;
        public string Reason;
    }

    /// <summary>One row of a <see cref="RunPanel"/>'s history.</summary>
    public sealed class RunHistoryItem
    {
        public string Text;
        /// <summary>How many steps back this row is (0 = the current step; negative = a plain log row, not clickable).</summary>
        public int StepsBack;
    }

    /// <summary>The step a <see cref="RunPanel"/> shows.</summary>
    public sealed class RunStepInfo
    {
        public RunStepKind Kind;
        /// <summary>Who speaks (a line), or null.</summary>
        public string Speaker;
        public Color SpeakerColor = new Color(0.35f, 0.35f, 0.35f);
        /// <summary>The main text: the line, the node's title, the end reason…</summary>
        public string Text;
        /// <summary>A small line under the text (node type, what a waiting node awaits…), or null.</summary>
        public string Caption;
        public List<RunChoiceItem> Choices = new List<RunChoiceItem>();
        /// <summary>Shows the Continue button.</summary>
        public bool CanContinue;
    }

    /// <summary>
    /// The Run panel of a graph editor (below the canvas while a Run session is open): the current step in plain
    /// words — a line with its speaker, the choices as buttons (unavailable ones greyed with the condition that
    /// blocks them), Continue — the session controls (Back, Checkpoint, Restart, Stop), and the history of steps,
    /// each row going back to that step. A lib feeds it (<see cref="ShowStep"/>, <see cref="SetHistory"/>) and
    /// handles its events.
    /// </summary>
    public sealed class RunPanel : VisualElement
    {
        public event Action BackClicked;
        public event Action CheckpointClicked;
        public event Action RestartClicked;
        public event Action StopClicked;
        public event Action ContinueClicked;
        /// <summary>A choice button was clicked: its <see cref="RunChoiceItem.Id"/>.</summary>
        public event Action<string> ChoiceClicked;
        /// <summary>A history row was clicked: how many steps back it is (1 = the previous step).</summary>
        public event Action<int> HistoryClicked;

        private readonly Label _kind;
        private readonly VisualElement _speakerRow;
        private readonly Label _speakerBadge;
        private readonly Label _speakerName;
        private readonly Label _text;
        private readonly Label _caption;
        private readonly VisualElement _choices;
        private readonly Button _continue;
        private readonly Button _back;
        private readonly Button _checkpoint;
        private readonly ScrollView _history;
        private readonly List<Button> _choiceButtons = new List<Button>();
        private readonly List<Button> _historyRows = new List<Button>();

        /// <summary>The step shown, or null.</summary>
        public RunStepInfo CurrentStep { get; private set; }

        /// <summary>The choice buttons shown (tests).</summary>
        public IReadOnlyList<Button> ChoiceButtons => _choiceButtons;

        /// <summary>The history rows shown, oldest first (tests).</summary>
        public IReadOnlyList<Button> HistoryRows => _historyRows;

        /// <summary>The Continue button (tests).</summary>
        public Button ContinueButton => _continue;

        public RunPanel()
        {
            name = "graph-run-panel";
            style.flexDirection = FlexDirection.Row;
            style.flexShrink = 0f;
            style.height = 220f;
            style.borderTopWidth = 1f;
            style.borderTopColor = new Color(0f, 0f, 0f, 0.6f);
            style.backgroundColor = new Color(0.16f, 0.16f, 0.16f);

            // ── Left: header, step card, choices / continue ──
            var main = new VisualElement();
            main.style.flexGrow = 1f;
            main.style.paddingLeft = 12f;
            main.style.paddingRight = 12f;
            main.style.paddingTop = 6f;
            Add(main);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            main.Add(header);
            var title = new Label("RUN");
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.fontSize = 10;
            title.style.color = new Color(1f, 1f, 1f, 0.55f);
            title.style.marginRight = 8f;
            header.Add(title);
            _kind = new Label { name = "run-kind" };
            _kind.style.fontSize = 10;
            _kind.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.Add(_kind);
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1f;
            header.Add(spacer);
            _back = SmallButton("← Back", "Step back one node, restoring earlier state.", () => BackClicked?.Invoke());
            _checkpoint = SmallButton("⏮ Checkpoint", "Jump back to the most recent checkpoint.", () => CheckpointClicked?.Invoke());
            header.Add(_back);
            header.Add(_checkpoint);
            header.Add(SmallButton("⟲ Restart", "Run again from the Start node.", () => RestartClicked?.Invoke()));
            header.Add(SmallButton("■ Stop", "End this Run session.", () => StopClicked?.Invoke()));

            _speakerRow = new VisualElement();
            _speakerRow.style.flexDirection = FlexDirection.Row;
            _speakerRow.style.alignItems = Align.Center;
            _speakerRow.style.marginTop = 8f;
            main.Add(_speakerRow);
            _speakerBadge = new Label();
            _speakerBadge.style.width = 22f;
            _speakerBadge.style.height = 22f;
            _speakerBadge.style.borderTopLeftRadius = _speakerBadge.style.borderTopRightRadius =
                _speakerBadge.style.borderBottomLeftRadius = _speakerBadge.style.borderBottomRightRadius = 11f;
            _speakerBadge.style.unityTextAlign = TextAnchor.MiddleCenter;
            _speakerBadge.style.unityFontStyleAndWeight = FontStyle.Bold;
            _speakerBadge.style.color = Color.white;
            _speakerBadge.style.marginRight = 8f;
            _speakerRow.Add(_speakerBadge);
            _speakerName = new Label();
            _speakerName.style.unityFontStyleAndWeight = FontStyle.Bold;
            _speakerRow.Add(_speakerName);

            _text = new Label { name = "run-text" };
            _text.style.fontSize = 14;
            _text.style.whiteSpace = WhiteSpace.Normal;
            _text.style.marginTop = 6f;
            _text.style.color = new Color(0.94f, 0.94f, 0.94f);
            main.Add(_text);
            _caption = new Label { name = "run-caption" };
            _caption.style.fontSize = 10;
            _caption.style.color = new Color(1f, 1f, 1f, 0.5f);
            _caption.style.whiteSpace = WhiteSpace.Normal;
            main.Add(_caption);

            _choices = new VisualElement { name = "run-choices" };
            _choices.style.marginTop = 8f;
            _choices.style.flexDirection = FlexDirection.Row;
            _choices.style.flexWrap = Wrap.Wrap;
            main.Add(_choices);

            _continue = new Button(PressContinue) { text = "▶ Continue", name = "run-continue" };
            _continue.style.alignSelf = Align.FlexStart;
            _continue.style.marginTop = 8f;
            main.Add(_continue);

            // ── Right: History | Context tabs ──
            var side = new VisualElement();
            side.style.width = 320f;
            side.style.borderLeftWidth = 1f;
            side.style.borderLeftColor = new Color(0f, 0f, 0f, 0.5f);
            side.style.paddingTop = 4f;
            side.style.paddingLeft = 8f;
            side.style.paddingRight = 4f;
            Add(side);
            var tabs = new VisualElement();
            tabs.style.flexDirection = FlexDirection.Row;
            side.Add(tabs);
            _historyTab = TabButton("HISTORY", () => ShowContextTab(false));
            _contextTab = TabButton("CONTEXT", () => ShowContextTab(true));
            _contextTab.tooltip = "Variables, collections and signals of this run — editable live (a Back restores the earlier values).";
            tabs.Add(_historyTab);
            tabs.Add(_contextTab);
            _history = new ScrollView(ScrollViewMode.Vertical);
            _history.style.flexGrow = 1f;
            side.Add(_history);
            Context = new RunContextView();
            Context.style.flexGrow = 1f;
            side.Add(Context);
            ShowContextTab(false);

            ShowStep(null);
        }

        private readonly Button _historyTab;
        private readonly Button _contextTab;

        /// <summary>The Context tab: the run's variables, collections and signals (the lib binds it).</summary>
        public RunContextView Context { get; }

        /// <summary>True while the Context tab is shown (else the History).</summary>
        public bool IsContextTabShown { get; private set; }

        /// <summary>Shows the Context tab (true) or the History (false).</summary>
        public void ShowContextTab(bool context)
        {
            IsContextTabShown = context;
            _history.style.display = context ? DisplayStyle.None : DisplayStyle.Flex;
            Context.style.display = context ? DisplayStyle.Flex : DisplayStyle.None;
            _historyTab.style.opacity = context ? 0.5f : 1f;
            _contextTab.style.opacity = context ? 1f : 0.5f;
        }

        private static Button TabButton(string text, Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.style.fontSize = 9;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.backgroundColor = new Color(0f, 0f, 0f, 0f);
            b.style.borderTopWidth = b.style.borderRightWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = 0f;
            b.style.marginLeft = 0f;
            b.style.marginRight = 8f;
            return b;
        }

        private static Button SmallButton(string text, string tooltip, Action onClick)
        {
            var b = new Button(onClick) { text = text, tooltip = tooltip };
            b.style.fontSize = 11;
            return b;
        }

        /// <summary>Shows <paramref name="step"/> (null: an empty panel).</summary>
        public void ShowStep(RunStepInfo step)
        {
            CurrentStep = step;
            _kind.text = step == null ? string.Empty : KindText(step.Kind);
            _kind.style.color = step != null && step.Kind == RunStepKind.Stuck ? new Color(1f, 0.75f, 0.3f) : new Color(0.24f, 0.82f, 0.77f);

            bool speaker = step != null && !string.IsNullOrEmpty(step.Speaker);
            _speakerRow.style.display = speaker ? DisplayStyle.Flex : DisplayStyle.None;
            if (speaker)
            {
                _speakerBadge.text = Initial(step.Speaker);
                _speakerBadge.style.backgroundColor = step.SpeakerColor;
                _speakerName.text = step.Speaker;
            }
            _text.text = step?.Text ?? string.Empty;
            _caption.text = step?.Caption ?? string.Empty;
            _caption.style.display = string.IsNullOrEmpty(step?.Caption) ? DisplayStyle.None : DisplayStyle.Flex;

            _choices.Clear();
            _choiceButtons.Clear();
            if (step != null)
                foreach (var choice in step.Choices)
                {
                    var id = choice.Id;
                    var label = string.IsNullOrEmpty(choice.Label) ? choice.Id : choice.Label;
                    var button = new Button(() => PressChoice(id)) { text = label };
                    button.style.marginRight = 6f;
                    button.style.marginBottom = 4f;
                    if (!choice.Available)
                    {
                        button.SetEnabled(false);
                        if (!string.IsNullOrEmpty(choice.Reason)) button.text = label + "   (if " + choice.Reason + ")";
                        button.tooltip = "Not offered: its condition fails" + (string.IsNullOrEmpty(choice.Reason) ? "." : ": " + choice.Reason);
                    }
                    _choices.Add(button);
                    _choiceButtons.Add(button);
                }
            _continue.style.display = step != null && step.CanContinue ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>The steps run so far, oldest first; a row with <see cref="RunHistoryItem.StepsBack"/> 0 is the current one.</summary>
        public void SetHistory(IReadOnlyList<RunHistoryItem> steps)
        {
            _history.Clear();
            _historyRows.Clear();
            _historyItems.Clear();
            if (steps == null) return;
            for (int i = 0; i < steps.Count; i++)
            {
                var item = steps[i];
                int index = i;
                var row = new Button(() => PressHistoryRow(index))
                {
                    text = item.Text,
                    tooltip = item.StepsBack > 0 ? $"Go back {item.StepsBack} step(s), to this one."
                            : item.StepsBack == 0 ? "The current step." : string.Empty
                };
                row.style.unityTextAlign = TextAnchor.MiddleLeft;
                row.style.whiteSpace = WhiteSpace.NoWrap;
                row.style.overflow = Overflow.Hidden;
                row.style.textOverflow = TextOverflow.Ellipsis;
                row.style.marginLeft = 0f;
                if (item.StepsBack == 0)
                {
                    row.style.unityFontStyleAndWeight = FontStyle.Bold;
                    row.style.borderLeftWidth = 2f;
                    row.style.borderLeftColor = new Color(0.24f, 0.82f, 0.77f);
                }
                _history.Add(row);
                _historyRows.Add(row);
                _historyItems.Add(item);
            }
            if (_historyRows.Count > 0) _history.schedule.Execute(() => _history.ScrollTo(_historyRows[_historyRows.Count - 1]));
        }

        private readonly List<RunHistoryItem> _historyItems = new List<RunHistoryItem>();

        // ── Presses: what the buttons do (also for keyboard shortcuts and tests) ──

        /// <summary>Continue, when the step offers it.</summary>
        public void PressContinue()
        {
            if (CurrentStep != null && CurrentStep.CanContinue) ContinueClicked?.Invoke();
        }

        /// <summary>Picks the choice <paramref name="id"/>, when it is shown and available.</summary>
        public void PressChoice(string id)
        {
            if (CurrentStep == null) return;
            foreach (var choice in CurrentStep.Choices)
                if (choice.Id == id && choice.Available) { ChoiceClicked?.Invoke(id); return; }
        }

        /// <summary>Goes back to history row <paramref name="index"/> (0 = oldest); the current step's row does nothing.</summary>
        public void PressHistoryRow(int index)
        {
            if (index < 0 || index >= _historyItems.Count) return;
            int back = _historyItems[index].StepsBack;
            if (back > 0) HistoryClicked?.Invoke(back);
        }

        /// <summary>Enables Back / Checkpoint.</summary>
        public void SetNavigation(bool canGoBack, bool canGoToCheckpoint)
        {
            _back.SetEnabled(canGoBack);
            _checkpoint.SetEnabled(canGoToCheckpoint);
        }

        private static string KindText(RunStepKind kind)
        {
            switch (kind)
            {
                case RunStepKind.Line: return "▶ LINE";
                case RunStepKind.Choice: return "⏸ CHOICE";
                case RunStepKind.Waiting: return "⏸ WAITING";
                case RunStepKind.Ended: return "■ ENDED";
                case RunStepKind.Stuck: return "⚠ STUCK";
                default: return "▶ RUNNING";
            }
        }

        private static string Initial(string speaker)
        {
            foreach (var c in speaker)
                if (char.IsLetterOrDigit(c)) return char.ToUpperInvariant(c).ToString();
            return "?";
        }
    }
}
