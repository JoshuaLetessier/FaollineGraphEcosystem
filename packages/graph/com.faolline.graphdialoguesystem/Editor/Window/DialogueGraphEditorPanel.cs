using Faolline.GraphLogging.Editor;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;
using Faolline.GraphLogging;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>
    /// Editor panel for dialogue graphs, hosted by the unified Graph Editor window (<c>Window ▸ Faolline ▸ Graph Editor</c>,
    /// or double-click a <see cref="DialogueGraph"/> asset). Hosts a <see cref="DialoguePlayer"/> session so the
    /// author can Run, Choose, Continue, GoBack, and GoBackToCheckpoint from the toolbar. Each open dialogue has
    /// its own tab (and its own session); a sub-dialogue opens in the same tab, behind a breadcrumb.
    /// </summary>
    public class DialogueGraphEditorPanel : GraphEditorPanel
    {
        private DialoguePlayer _player;
        private DialogueContext _context;
        private bool _hasSession;
        private ChoiceStep _waitingChoice;

        private DialogueNodeInspectorView _inspector;

        /// <summary>True once a playback session has started.</summary>
        public bool HasActiveSession => _hasSession;

        /// <summary>The choice step currently awaiting a selection, or null.</summary>
        public ChoiceStep WaitingChoice => _waitingChoice;

        /// <summary>True while paused at a choice awaiting a selection.</summary>
        public bool IsWaitingForChoice => _waitingChoice != null;

        /// <summary>The most recent step emitted by the session, or null.</summary>
        public DialogueStep CurrentStep => _player?.CurrentStep;

        /// <summary>The runner state of the active session (Idle when none).</summary>
        public RunnerState State => _player != null ? _player.State : RunnerState.Idle;

        /// <summary>The currently available (selectable) choice options. Empty when not at a choice.</summary>
        public IReadOnlyList<ChoiceOption> AvailableChoices
        {
            get
            {
                var list = new List<ChoiceOption>();
                if (_waitingChoice != null)
                    foreach (var o in _waitingChoice.Options)
                        if (o.Available) list.Add(o);
                return list;
            }
        }

        [InitializeOnLoadMethod]
        private static void Register() =>
            GraphEditorWindowRegistry.RegisterPanel(typeof(DialogueGraph), () => new DialogueGraphEditorPanel());

        protected override BaseGraphView CreateGraphView()
        {
            var view = new DialogueGraphView();
            view.NodeSelected += node => _voices?.SelectLine(node?.Id);
            view.SelectionCleared += () => _voices?.SelectLine(null);
            return view;
        }

        protected override BaseNodeInspectorView CreateNodeInspectorView()
        {
            _inspector = new DialogueNodeInspectorView();
            LocalizedLineTable.Changed += OnLinesChanged;
            return _inspector;
        }

        // A line's source text is its title on the canvas.
        private void OnLinesChanged(BaseGraph graph)
        {
            if (graph == null || graph == LoadedGraph) GraphView?.RefreshNodeColors();
        }

        protected override void OnGraphLoaded(BaseGraph graph)
        {
            _inspector?.SetGraph(graph);
            _inspector?.SetGraphView(GraphView as DialogueGraphView);
            ShowVoices(EditorPrefs.GetBool(VoicesOpenPrefKey, false));
        }

        // ── Voices panel ──────────────────────────────────────────────────────

        private const string VoicesOpenPrefKey = "Faolline.GraphDialogue.Editor.VoicesOpen";
        private DialogueVoicesPanel _voices;
        private ToolbarToggle _voicesToggle;

        /// <summary>The list of the dialogue's lines to record, or null while it is closed.</summary>
        internal DialogueVoicesPanel Voices => _voices;

        /// <summary>Opens or closes the list of the dialogue's lines (texts, voices, takes, notes) below the canvas.</summary>
        public void ShowVoices(bool show)
        {
            CloseVoices();
            _voicesToggle?.SetValueWithoutNotify(show);
            if (!show || _inspector == null || !(LoadedGraph is DialogueGraph graph)) return;
            _voices = new DialogueVoicesPanel(_inspector.Lines, graph);
            _voices.LineSelected += id => GraphView?.FocusNode(id);
            ShowInDock(_voices, Tr.T("Voices"));
        }

        private void CloseVoices()
        {
            if (_voices == null) return;
            HideFromDock(_voices);
            _voices = null;
        }

        // ── Voices heard during a Run ─────────────────────────────────────────

        private const string RunVoicePrefKey = "Faolline.GraphDialogue.Editor.RunVoice";
        private const string VoiceAsText = "";
        private const string VoiceOff = "off";
        private PopupField<string> _voiceField;
        private bool _refreshingStep;

        /// <summary>The voice of the line the Run is at, or null.</summary>
        internal AudioClip RunVoice { get; private set; }

        // The language of the voices: a locale code, or null for silence.
        private string RunVoiceLocale()
        {
            var chosen = _voiceField != null ? _voiceField.value : VoiceAsText;
            return chosen == VoiceOff ? null : string.IsNullOrEmpty(chosen) ? _locale : chosen;
        }

        private PopupField<string> BuildVoiceField()
        {
            string Label(string choice) => choice == VoiceOff ? Tr.T("♪ off") : string.IsNullOrEmpty(choice) ? Tr.T("♪ same") : "♪ " + choice;
            var field = new PopupField<string>(new List<string> { VoiceAsText }, 0, Label, Label)
            {
                tooltip = Tr.T("Voices heard during a Run: in the language of the texts (same), in another one, or none.")
            };
            field.RegisterValueChangedCallback(e => { if (e.target == field) EditorPrefs.SetString(RunVoicePrefKey, e.newValue); });
            return field;
        }

        private void RefreshVoiceChoices(List<string> locales)
        {
            if (_voiceField == null) return;
            var choices = new List<string> { VoiceAsText };
            choices.AddRange(locales);
            choices.Add(VoiceOff);
            _voiceField.choices = choices;
            var chosen = EditorPrefs.GetString(RunVoicePrefKey, VoiceAsText);
            _voiceField.SetValueWithoutNotify(choices.Contains(chosen) ? chosen : VoiceAsText);
            var settings = LocalizationSettingsLoader.Load();
            bool hasVoices = settings != null && settings.Mode == LocalizationMode.UnityLocalization && settings.GeneratesAssetTables;
            _voiceField.style.display = hasVoices ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Speak(LineStep step)
        {
            if (_refreshingStep) return;   // the same line, shown again after a value was edited
            if (RunVoice != null) AudioPreview.Stop();
            RunVoice = step?.VoiceClip;
            if (RunVoice != null) AudioPreview.Play(RunVoice);
        }

        // ── Run panel ─────────────────────────────────────────────────────────

        private bool _runPanelWired;
        private readonly Dictionary<string, string> _shownText = new Dictionary<string, string>();   // node id → history text

        private void WireRunPanel()
        {
            if (_runPanelWired) return;
            _runPanelWired = true;
            RunPanel.ChoiceClicked += Choose;
            RunPanel.ContinueClicked += Continue;
            RunPanel.BackClicked += Back;
            RunPanel.CheckpointClicked += BackToCheckpoint;
            RunPanel.RestartClicked += RunGraph;
            RunPanel.StopClicked += StopRun;
            RunPanel.HistoryClicked += back => { for (int i = 0; i < back && _hasSession; i++) Back(); };
            // Live values: an edit re-resolves the shown step (a choice may become available); Raise resumes.
            RunPanel.Context.ValueEdited += () =>
            {
                _refreshingStep = true;
                try { if (_hasSession) _player?.RefreshCurrentStep(); }
                finally { _refreshingStep = false; }
                RunPanel.Context.Rebuild();
            };
            RunPanel.Context.SignalRaiseRequested += name => { if (_hasSession) _player?.RaiseSignal(name); RefreshContextTab(); };
        }

        private void RefreshContextTab()
        {
            if (_runPanelWired) RunPanel.Context.Bind(_context, LoadedGraph, _player?.CurrentNode);
        }

        // Closing the tab ends its Run: the canvas must not keep showing a run nobody can stop.
        protected override void OnTeardown()
        {
            LocalizedLineTable.Changed -= OnLinesChanged;
            if (HasActiveSession) StopRun();
            CloseVoices();
        }

        /// <summary>Ends the Run session: the panel closes and the canvas forgets the run.</summary>
        public void StopRun()
        {
            _player?.DetachEditorProbe();
            _player = null;
            _hasSession = false;
            _waitingChoice = null;
            _shownText.Clear();
            Speak(null);
            ShowRunPanel(false);
            SetStatus(string.Empty);
            GraphRunMonitor.NotifyChanged();
        }

        private void AddToHistory(string nodeId, string text)
        {
            if (!string.IsNullOrEmpty(nodeId)) _shownText[nodeId] = text;
        }

        // A history row for a node a reader saw: a line or an offered choice (pass-through nodes and routers are
        // skipped). Each row knows exactly how many Backs return to it (the runner's own history).
        private static bool IsReadStep(BaseNodeData node)
            => node is DialogueLineNodeData || (node is ChoiceNodeData choice && !DialoguePresenter.IsRouter(choice));

        private string RowText(BaseNodeData node)
            => _shownText.TryGetValue(node.Id, out var text) ? text
             : !string.IsNullOrEmpty(node.Title) ? node.Title : node.NodeType;

        private List<RunHistoryItem> History()
        {
            var rows = new List<RunHistoryItem>();
            if (_player == null) return rows;
            var left = _player.HistoryNodes;
            var current = _player.CurrentNode;
            bool endedOnLast = _player.State == RunnerState.Ended && left.Count > 0 && left[left.Count - 1] == current;
            for (int i = 0; i < left.Count; i++)
            {
                var node = left[i];
                if (node == null || !IsReadStep(node)) continue;
                rows.Add(new RunHistoryItem { Text = RowText(node), StepsBack = endedOnLast && i == left.Count - 1 ? 0 : left.Count - i });
            }
            if (!endedOnLast && current != null && IsReadStep(current))
                rows.Add(new RunHistoryItem { Text = RowText(current), StepsBack = 0 });
            return rows;
        }

        private void ShowStep(RunStepInfo step)
        {
            if (!_runPanelWired) return;
            RunPanel.ShowStep(step);
            RunPanel.SetHistory(History());
            RunPanel.SetNavigation(_player != null && _player.CanGoBack, _player != null && _player.CanGoBackToCheckpoint);
            RefreshContextTab();
        }

        private static RunStepInfo LineStepInfo(LineStep step)
        {
            var speaker = !string.IsNullOrEmpty(step.ResolvedSpeakerName) ? step.ResolvedSpeakerName : step.SpeakerId;
            return new RunStepInfo
            {
                Kind = RunStepKind.Line,
                Speaker = speaker,
                SpeakerColor = DialogueLineNodeView.SpeakerColor(step.SpeakerId),
                Text = step.ResolvedText,
                Caption = string.IsNullOrEmpty(step.ExpressionKey) || step.ExpressionKey == "neutral" ? null : step.ExpressionKey,
                CanContinue = true
            };
        }

        private RunStepInfo ChoiceStepInfo(ChoiceStep step)
        {
            var info = new RunStepInfo { Kind = RunStepKind.Choice, Text = Tr.T("Choose:") };
            var node = FindChoiceNode(step.NodeId);
            foreach (var option in step.Options)
            {
                string reason = null;
                if (!option.Available && node != null)
                    foreach (var c in node.Choices)
                        if (c != null && c.Id == option.ChoiceId && c.Condition != null) reason = NodeContentText.Describe(c.Condition);
                info.Choices.Add(new RunChoiceItem
                {
                    Id = option.ChoiceId,
                    Label = string.IsNullOrEmpty(option.ResolvedLabel) ? option.ChoiceId : option.ResolvedLabel,
                    Available = option.Available,
                    Reason = reason
                });
            }
            return info;
        }

        private ChoiceNodeData FindChoiceNode(string nodeId)
        {
            if (LoadedGraph == null) return null;
            foreach (var n in LoadedGraph.Nodes)
                if (n is ChoiceNodeData c && c.Id == nodeId) return c;
            return null;
        }

        private string _locale = "en";
        private PopupField<string> _localeField;

        protected override void PopulateToolbar(Toolbar toolbar)
        {
            // Playback group — tooltips double as on-screen hints for the primary actions (accessibility, FR-011).
            toolbar.Add(new ToolbarButton(RunGraph)
            {
                text = Tr.T("▶ Run"),
                tooltip = Tr.T("Play this dialogue here, without Play mode: the Run panel opens below the canvas (lines, choices as buttons, history) and the canvas follows the run.")
            });

            _voicesToggle = new ToolbarToggle
            {
                text = Tr.T("♪ Voices"),
                tooltip = Tr.T("The dialogue's lines in a list below the canvas: texts, voices, takes and recording notes, one language at a time.")
            };
            _voicesToggle.RegisterValueChangedCallback(e =>
            {
                EditorPrefs.SetBool(VoicesOpenPrefKey, e.newValue);
                ShowVoices(e.newValue);
            });
            toolbar.Add(_voicesToggle);

            // Verify group.
            toolbar.Add(ToolbarSeparator());
            toolbar.Add(new ToolbarButton(ValidateGraph)    { text = Tr.T("✓ Validate"),   tooltip = Tr.T("Check this graph for structural issues (Start/End, dangling edges, empty choices…).") });
        }

        protected override void PopulateToolbarRight(Toolbar toolbar)
        {
            // Run language (a setting, not an action) — right-aligned. A dropdown of the project's configured
            // languages (Unity Localization locales, or the CSV locale columns) instead of free text
            // (FR-032/SC-004). Applied on Run with no graph change; the list reloads on Save / ↻ Refresh.
            _localeField = new PopupField<string>
            {
                tooltip = Tr.T("Active language for a Run. Sourced from your localization settings (Unity Localization locales, or the CSV locale columns). Reloads on Save / Refresh.")
            };
            _localeField.style.minWidth = 56;
            _localeField.RegisterValueChangedCallback(e => _locale = string.IsNullOrEmpty(e.newValue) ? "en" : e.newValue);
            _voiceField = BuildVoiceField();
            RefreshLocaleChoices();
            toolbar.Add(_localeField);
            toolbar.Add(_voiceField);
        }

        /// <summary>Reloads the toolbar's language list from the localization settings (Save / ↻ Refresh).</summary>
        protected override void OnRefresh()
        {
            RefreshLocaleChoices();
            _voices?.Refresh();
        }

        private void RefreshLocaleChoices()
        {
            if (_localeField == null) return;
            var locales = new List<string>(LocalizationLocaleCatalog.AvailableLocales());
            _localeField.choices = locales;
            if (!locales.Contains(_locale)) _locale = locales.Count > 0 ? locales[0] : "en";
            _localeField.SetValueWithoutNotify(_locale);
            RefreshVoiceChoices(locales);
        }

        /// <summary>Where a Run takes its voices; null (the default): the project's tables.</summary>
        internal ILocalizedAssetProvider VoiceSource { get; set; }

        // ── Public session API (also used by tests) ───────────────────────────

        /// <summary>Starts a playback session on the loaded dialogue graph.</summary>
        public void RunGraph()
        {
            var graph = LoadedGraph as DialogueGraph;
            if (graph == null)
            {
                SetStatus(Tr.T("No dialogue loaded."), warning: true);
                return;
            }
            if (string.IsNullOrEmpty(graph.EntryNodeId))
            {
                SetStatus(Tr.T("No Start node: add one and save before running."), warning: true);
                Notify(Tr.T("Add a Start node and save before running."));
                return;
            }

            _waitingChoice = null;
            _context = new DialogueContext();
            var startValues = RunScenarios.ApplySelected(graph, _context);   // the Context tab's selected start values

            // Apply the toolbar locale for this Run (FR-032). The CSV provider tracks its own active
            // locale; for other providers the locale is set on the shared settings.
            LocalizationContext.Current.CurrentLocale = _locale;
            var provider = LocalizationContext.Current.Provider;
            if (provider is CsvLocalizationProvider csv) csv.SetLocale(_locale);

            _player?.DetachEditorProbe();   // the previous run leaves the canvas
            _player = new DialoguePlayer(graph, _context, provider, BuildSpeakerLookup(),
                LocalizationContext.Current.StrictMode, VoiceSource ?? new EditorVoiceProvider(RunVoiceLocale)) { ShowInEditor = true };   // the canvas follows this run
            _shownText.Clear();
            WireRunPanel();
            ShowRunPanel(true);

            // The Run panel and the status line show where the session is; the step trace is Info (opt-in).
            _player.OnLine += step =>
            {
                var who = string.IsNullOrEmpty(step.SpeakerId) ? string.Empty : step.SpeakerId + ": ";
                SetStatus($"▶ {who}{step.ResolvedText}");
                AddToHistory(step.NodeId, who + step.ResolvedText);
                ShowStep(LineStepInfo(step));
                Speak(step);
                Logging.Info("GraphDialogue.Editor", $"Line [{step.SpeakerId}] {step.ResolvedText}");
            };
            _player.OnChoices += step =>
            {
                Speak(null);
                _waitingChoice = step;
                SetStatus(Tr.F("⏸ Choice: {0} option(s), pick one with Choose.", AvailableChoices.Count));
                AddToHistory(step.NodeId, Tr.F("Choice ({0} option(s))", AvailableChoices.Count));
                ShowStep(ChoiceStepInfo(step));
                Logging.Info("GraphDialogue.Editor", $"Choice at {step.NodeId} ({step.Options.Count} options)");
            };
            _player.OnEnded += step =>
            {
                Speak(null);
                _waitingChoice = null;
                SetStatus(Tr.F("■ Ended: {0}.", step.EndReason));
                ShowStep(new RunStepInfo { Kind = RunStepKind.Ended, Text = Tr.F("Ended: {0}", step.EndReason) });
                Logging.Info("GraphDialogue.Editor", $"Ended: {step.EndReason}");
            };
            _player.OnStuck += () =>
            {
                _waitingChoice = null;
                SetStatus(Tr.T("⚠ Stuck: no valid branch from this node."), warning: true);
                ShowStep(new RunStepInfo { Kind = RunStepKind.Stuck, Text = Tr.T("Stuck: no valid branch from this node.") });
                Logging.Warning("GraphDialogue.Editor", $"'{graph.name}' is stuck: no valid branch from the current node.");
            };
            _player.OnWaitingForSignal += (line, signal) =>
                ShowStep(new RunStepInfo { Kind = RunStepKind.Waiting, Text = line?.ResolvedText, Caption = $"awaits {signal}" });
            _player.OnWaitingForTime += (line, seconds) =>
                ShowStep(new RunStepInfo { Kind = RunStepKind.Waiting, Text = line?.ResolvedText, Caption = $"waits {NodeContentText.Seconds(seconds)}" });

            _hasSession = true;
            _player.Start();
            if (startValues != null) SetStatus(Tr.F("{0}   (start values: {1})", StatusText, startValues));
        }

        private bool RequireSession()
        {
            if (_hasSession && _player != null) return true;
            SetStatus(Tr.T("No session: click Run first."));
            return false;
        }

        /// <summary>Selects a choice by id and resumes. No-op when not waiting at a choice.</summary>
        public void Choose(string choiceId)
        {
            if (!RequireSession()) return;
            _waitingChoice = null;
            _player.Choose(choiceId);
        }

        /// <summary>Advances past the current line.</summary>
        public void Continue()
        {
            if (!RequireSession()) return;
            if (IsWaitingForChoice) { SetStatus(Tr.T("⏸ Paused at a choice: use Choose.")); return; }
            _player.Advance();
        }

        /// <summary>Steps back one entry.</summary>
        public void Back()
        {
            if (!RequireSession()) return;
            if (!_player.CanGoBack) { SetStatus(Tr.T("← Nothing to go back to.")); return; }
            _waitingChoice = null;
            _player.Back();
            ShowCurrentStep();
        }

        /// <summary>Steps back to the most recent checkpoint.</summary>
        public void BackToCheckpoint()
        {
            if (!RequireSession()) return;
            if (!_player.CanGoBackToCheckpoint) { SetStatus(Tr.T("⏮ No checkpoint in the history.")); return; }
            _waitingChoice = null;
            _player.BackToCheckpoint();
            ShowCurrentStep();
        }

        // After a rewind: the restored node's step (a pass-through node shows as a plain step with Continue).
        private void ShowCurrentStep()
        {
            var node = _player.CurrentNode;
            if (node != null && _player.CurrentStep != null && _player.CurrentStep.NodeId == node.Id)
            {
                if (_player.CurrentStep is LineStep line) { ShowStep(LineStepInfo(line)); Speak(line); return; }
                if (_player.CurrentStep is ChoiceStep choice) { _waitingChoice = choice; ShowStep(ChoiceStepInfo(choice)); return; }
            }
            ShowStep(new RunStepInfo
            {
                Kind = RunStepKind.Node,
                Text = node == null ? string.Empty : RowText(node),
                CanContinue = _player.State == RunnerState.NodeReady
            });
        }

        /// <summary>Runs the structural validator on the loaded graph and logs a report to the console.</summary>
        public void ValidateGraph()
        {
            var graph = LoadedGraph;
            if (graph == null)
            {
                SetStatus(Tr.T("No dialogue loaded."), warning: true);
                return;
            }
            GraphValidator.LogReport(graph.name, GraphValidator.Validate(graph));
        }

        // ── Helpers ───────────────────────────────────────────────────────────


        private static System.Func<string, Speaker> BuildSpeakerLookup()
        {
            // Index Speaker assets by SpeakerId for display-name resolution during a Run.
            var byId = new Dictionary<string, Speaker>();
            foreach (var guid in AssetDatabase.FindAssets("t:Speaker"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var sp = AssetDatabase.LoadAssetAtPath<Speaker>(path);
                if (sp != null && !string.IsNullOrEmpty(sp.SpeakerId) && !byId.ContainsKey(sp.SpeakerId))
                    byId[sp.SpeakerId] = sp;
            }
            return key => (key != null && byId.TryGetValue(key, out var s)) ? s : null;
        }
    }
}
