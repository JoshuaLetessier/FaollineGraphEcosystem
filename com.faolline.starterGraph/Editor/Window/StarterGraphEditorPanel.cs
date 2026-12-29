using Faolline.GraphLogging.Editor;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.StarterGraph;
using Faolline.GraphLogging;

namespace Faolline.StarterGraph.Editor
{
    /// <summary>
    /// Editor panel for the StarterGraph verification package, hosted by the unified Graph Editor window
    /// (<c>Window ▸ Faolline ▸ Graph Editor</c>, or double-click a <see cref="StarterGraph"/> asset). Maintains a persistent
    /// runner session enabling GoBack and GoBackToCheckpoint after a Run.
    /// </summary>
    public class StarterGraphEditorPanel : GraphEditorPanel
    {
        // ── Session state ─────────────────────────────────────────────────────

        private BaseRunner _activeRunner;
        private BaseContext _activeContext;
        private bool _hasActiveSession;

        // Choice pause/resume state
        private bool _waitingForChoice;
        private ChoiceNodeData _waitingChoiceNode;

        // Run-loop state, kept as fields so the loop can resume after a Choose.
        private bool _stuck;
        private EndReason _endReason = EndReason.Completed;
        private int _steps;

        private const int MaxSteps = 1000;

        /// <summary>True when a runner session has been started and can be navigated with GoBack.</summary>
        public bool HasActiveSession => _hasActiveSession;

        /// <summary>True while execution is paused at a Choice node awaiting a selection.</summary>
        public bool IsWaitingForChoice => _waitingForChoice;

        /// <summary>The Choice node currently awaiting a selection, or null when not waiting.</summary>
        public ChoiceNodeData WaitingChoiceNode => _waitingChoiceNode;

        /// <summary>
        /// The choices selectable at the current pause point: those with no condition or whose
        /// condition passes against the live context. Empty when not waiting for a choice.
        /// </summary>
        public IReadOnlyList<BaseChoice> AvailableChoices => GetAvailableChoices(_waitingChoiceNode);

        private readonly List<BaseNodeData> _enteredNodes = new List<BaseNodeData>();

        /// <summary>The nodes entered since the last Run, in order (the step trace, also logged as opt-in Info).</summary>
        public IReadOnlyList<BaseNodeData> EnteredNodes => _enteredNodes;

        [InitializeOnLoadMethod]
        private static void Register() =>
            GraphEditorWindowRegistry.RegisterPanel(typeof(StarterGraph), () => new StarterGraphEditorPanel());

        protected override BaseGraphView CreateGraphView()
            => new StarterGraphView();

        protected override BaseNodeInspectorView CreateNodeInspectorView()
        {
            _testInspector = new StarterNodeInspectorView();
            return _testInspector;
        }

        private StarterNodeInspectorView _testInspector;

        protected override void OnGraphLoaded(BaseGraph graph)
        {
            _testInspector?.SetGraph(graph);
            _testInspector?.SetGraphView(GraphView as StarterGraphView);
        }

        // ── Toolbar ───────────────────────────────────────────────────────────

        protected override void PopulateToolbar(Toolbar toolbar)
        {
            toolbar.Add(new ToolbarButton(RunGraph)
            {
                text = Tr.T("▶ Run"),
                tooltip = Tr.T("Run this graph here, without Play: the Run panel opens below the canvas and the canvas follows the run.")
            });
        }

        // ── Run panel ─────────────────────────────────────────────────────────

        private bool _runPanelWired;
        private bool _restoring;   // a rewind re-enters a node: not a new step of the trace

        private void WireRunPanel()
        {
            if (_runPanelWired) return;
            _runPanelWired = true;
            RunPanel.ChoiceClicked += Choose;
            RunPanel.ContinueClicked += Continue;
            RunPanel.BackClicked += GoBack;
            RunPanel.CheckpointClicked += GoBackToCheckpoint;
            RunPanel.RestartClicked += () => ExecuteGraph(LoadedGraph);
            RunPanel.StopClicked += StopRun;
            RunPanel.HistoryClicked += back => { for (int i = 0; i < back && _hasActiveSession; i++) GoBack(); };
            // Live values: an edit re-shows the step (choice conditions are re-checked); Raise resumes the run.
            RunPanel.Context.ValueEdited += () => UpdateRunPanel(_lastKind, _lastText);
            RunPanel.Context.SignalRaiseRequested += RaiseSignal;
        }

        private RunStepKind _lastKind;
        private string _lastText;

        /// <summary>Raises a signal into the run (the Context tab's Raise): a node waiting for it resumes.</summary>
        public void RaiseSignal(string name)
        {
            if (!_hasActiveSession || string.IsNullOrEmpty(name)) return;
            _activeRunner.RaiseSignal(name);
            if (_activeRunner.State == RunnerState.NodeReady) DrainLoop();
            else UpdateRunPanel(_lastKind, _lastText);
        }

        // Closing the tab ends its Run: the canvas must not keep showing a run nobody can stop.
        protected override void OnTeardown() { if (HasActiveSession) StopRun(); }

        /// <summary>Ends the Run session: the panel closes and the canvas forgets the run.</summary>
        public void StopRun()
        {
            _activeRunner?.DetachEditorProbe();
            _activeRunner = null;
            _hasActiveSession = false;
            _waitingForChoice = false;
            _waitingChoiceNode = null;
            ShowRunPanel(false);
            SetStatus(string.Empty);
            GraphRunMonitor.NotifyChanged();
        }

        private static string Label(BaseChoice choice)
            => choice is StarterChoice sc && !string.IsNullOrEmpty(sc.Label) ? sc.Label
             : !string.IsNullOrEmpty(choice.Title) ? choice.Title : choice.Id;

        private static string StepText(BaseNodeData node)
        {
            if (node == null) return string.Empty;
            if (node is StarterStatementNodeData stmt && !string.IsNullOrEmpty(stmt.Label)) return stmt.Label;
            return !string.IsNullOrEmpty(node.Title) ? node.Title : node.NodeType;
        }

        // The history rows, from the runner's own history (exact steps back for each row) + the current node. When
        // the run has ended on a node it also left (an End), that last entry is the current row.
        private List<RunHistoryItem> History()
        {
            var rows = new List<RunHistoryItem>();
            if (_activeRunner == null) return rows;
            var left = _activeRunner.HistoryNodes;
            var current = _activeRunner.CurrentNode;
            bool endedOnLast = _activeRunner.State == RunnerState.Ended && left.Count > 0 && left[left.Count - 1] == current;
            for (int i = 0; i < left.Count; i++)
                rows.Add(new RunHistoryItem
                {
                    Text = StepText(left[i]),
                    StepsBack = endedOnLast && i == left.Count - 1 ? 0 : left.Count - i
                });
            if (!endedOnLast && current != null) rows.Add(new RunHistoryItem { Text = StepText(current), StepsBack = 0 });
            return rows;
        }

        // Shows where the session is: the step card, the choices, the history, Back / Checkpoint.
        private void UpdateRunPanel(RunStepKind kind, string text)
        {
            if (!_runPanelWired) return;
            _lastKind = kind;
            _lastText = text;
            var node = _activeRunner?.CurrentNode;
            var step = new RunStepInfo
            {
                Kind = kind,
                Text = text,
                Caption = node == null ? null : kind == RunStepKind.Waiting ? BaseNodeView.WaitReason(node) : node.NodeType,
                CanContinue = _activeRunner != null && (kind == RunStepKind.Node && _activeRunner.State == RunnerState.NodeReady
                                                        || _activeRunner.State == RunnerState.WaitingForTime),
            };
            if (kind == RunStepKind.Choice && _waitingChoiceNode != null)
                foreach (var choice in _waitingChoiceNode.Choices)
                {
                    if (choice == null) continue;
                    bool available = choice.Condition == null || choice.Condition.Evaluate(_activeContext);
                    step.Choices.Add(new RunChoiceItem
                    {
                        Id = choice.Id,
                        Label = Label(choice),
                        Available = available,
                        Reason = available ? null : NodeContentText.Describe(choice.Condition)
                    });
                }
            RunPanel.ShowStep(step);
            RunPanel.SetHistory(History());
            RunPanel.SetNavigation(_activeRunner != null && _activeRunner.CanGoBack,
                                   _activeRunner != null && _activeRunner.CanGoBackToCheckpoint);
            RunPanel.Context.Bind(_activeContext, LoadedGraph ?? _runGraph, node);
        }

        private void RunGraph() => ExecuteGraph(LoadedGraph);

        // ── Public navigation API ─────────────────────────────────────────────

        /// <summary>Steps back one entry in the runner history and logs the restored node.</summary>
        public void GoBack()
        {
            if (!_hasActiveSession)
            {
                SetStatus(Tr.T("No session: click Run first."));
                return;
            }

            // Stepping back invalidates any pending choice (FR-012) and resets the forward
            // run-loop budget so a subsequent Continue can advance cleanly from the restored node.
            _waitingForChoice = false;
            _waitingChoiceNode = null;
            _stuck = false;
            _steps = 0;

            if (!_activeRunner.CanGoBack)
            {
                SetStatus(Tr.T("← Nothing to go back to."));
                return;
            }
            _restoring = true;
            _activeRunner.GoBack();
            _restoring = false;
            var node = _activeRunner.CurrentNode;
            SetStatus(Tr.F("← Back at {0}.", Describe(node)));
            ShowCurrentAfterRewind();
        }

        // After a rewind the runner sits on the restored node, ready: a Choice pauses again, else Continue.
        private void ShowCurrentAfterRewind()
        {
            var node = _activeRunner.CurrentNode;
            if (node is ChoiceNodeData choice && !choice.IsRouter)
            {
                _waitingForChoice = true;
                _waitingChoiceNode = choice;
                UpdateRunPanel(RunStepKind.Choice, StepText(choice));
            }
            else UpdateRunPanel(RunStepKind.Node, StepText(node));
        }

        /// <summary>Restores to the nearest checkpoint node in history and logs the result.</summary>
        public void GoBackToCheckpoint()
        {
            if (!_hasActiveSession)
            {
                SetStatus(Tr.T("No session: click Run first."));
                return;
            }

            // Restoring a checkpoint invalidates any pending choice and resets the forward
            // run-loop budget so a subsequent Continue can advance cleanly from the restored node.
            _waitingForChoice = false;
            _waitingChoiceNode = null;
            _stuck = false;
            _steps = 0;

            if (!_activeRunner.CanGoBackToCheckpoint)
            {
                SetStatus(Tr.T("⏮ No checkpoint in the history."));
                return;
            }
            _restoring = true;
            _activeRunner.GoBackToCheckpoint();
            _restoring = false;
            var node = _activeRunner.CurrentNode;
            SetStatus(Tr.F("⏮ Back at checkpoint {0}.", Describe(node)));
            ShowCurrentAfterRewind();
        }

        private static string Describe(BaseNodeData node)
            => node is StarterStatementNodeData stmt && !string.IsNullOrEmpty(stmt.Label)
                ? $"\"{stmt.Label}\""
                : (!string.IsNullOrEmpty(node.Title) ? $"\"{node.Title}\"" : node.NodeType);

        // ── Execution ─────────────────────────────────────────────────────────

        /// <summary>
        /// Executes <paramref name="graph"/> synchronously, logging each visited node.
        /// Stores the runner session for GoBack/GoBackToCheckpoint use after completion.
        /// </summary>
        public void ExecuteGraph(BaseGraph graph)
        {
            if (graph == null)
            {
                SetStatus(Tr.T("No graph loaded."), warning: true);
                return;
            }

            if (string.IsNullOrEmpty(graph.EntryNodeId))
            {
                SetStatus(Tr.T("No Start node: add one and save before running."), warning: true);
                Notify(Tr.T("Add a Start node and save before running."));
                return;
            }

            // Always reset session before a new run
            _hasActiveSession = false;
            _waitingForChoice = false;
            _waitingChoiceNode = null;
            _stuck = false;
            _endReason = EndReason.Completed;
            _steps = 0;

            _activeRunner?.DetachEditorProbe();   // the previous run leaves the canvas
            _activeRunner = new BaseRunner { ShowInEditor = true };   // the canvas follows this run
            _activeContext = new StarterContext();
            WireRunPanel();
            ShowRunPanel(true);
            _activeContext.InitFromGraph(graph);
            var startValues = RunScenarios.ApplySelected(graph, _activeContext);   // the Context tab's selected start values
            _runGraph = graph;

            _enteredNodes.Clear();
            _activeRunner.OnNodeEntered += node =>
            {
                if (_restoring) return;   // a rewind re-enters a node already in the history
                _enteredNodes.Add(node);
                string label = (node is StarterStatementNodeData stmt && !string.IsNullOrEmpty(stmt.Label))
                    ? $" \"{stmt.Label}\""
                    : string.Empty;
                Logging.Info("StarterGraph.Editor", $"Node: {node.NodeType}{label}");   // step trace: opt-in Info
            };

            _activeRunner.OnEnded += reason => _endReason = reason;
            _activeRunner.OnStuck += () => _stuck = true;

            try
            {
                _activeRunner.Start(graph, _activeContext, new NodeExecutorRegistry());
                _hasActiveSession = true;
            }
            catch (GraphCycleException ex)
            {
                Logging.Error("StarterGraph.Editor", $"Cycle detected in graph: {ex.CyclicGraphId}. Execution aborted.");
                return;
            }
            catch (System.InvalidOperationException ex)
            {
                Logging.Error("StarterGraph.Editor", $"Cannot run graph: {ex.Message}");
                return;
            }

            DrainLoop();
            if (startValues != null) SetStatus(Tr.F("{0}   (start values: {1})", StatusText, startValues));
        }

        private BaseGraph _runGraph;

        /// <summary>
        /// Selects the choice with <paramref name="choiceId"/> on the paused Choice node and resumes
        /// execution. No-op (with a console message) when not currently paused at a choice.
        /// </summary>
        public void Choose(string choiceId)
        {
            if (!_waitingForChoice)
            {
                SetStatus(_hasActiveSession ? Tr.T("Not at a choice.") : Tr.T("No session: click Run first."));
                return;
            }

            _waitingForChoice = false;
            _waitingChoiceNode = null;
            _activeRunner.ChooseById(choiceId);
            DrainLoop();
        }

        /// <summary>
        /// Resumes the forward execution loop from the runner's current node — used after a GoBack or
        /// checkpoint restore to re-advance (e.g. back to a Choice node to pick a different branch).
        /// No-op (with a message) when there is no session, when paused at a choice (use Choose), or
        /// when execution has already ended.
        /// </summary>
        public void Continue()
        {
            if (!_hasActiveSession)
            {
                SetStatus(Tr.T("No session: click Run first."));
                return;
            }
            if (_waitingForChoice)
            {
                SetStatus(Tr.T("⏸ Paused at a choice: use Choose."));
                return;
            }
            if (_activeRunner.State == RunnerState.WaitingForTime)
            {
                _activeRunner.Tick(float.MaxValue);   // skip the wait
                if (_activeRunner.State == RunnerState.NodeReady) DrainLoop();
                return;
            }
            if (_activeRunner.State != RunnerState.NodeReady)
            {
                SetStatus(Tr.T("Nothing to continue: the run has ended. Use GoBack first."));
                return;
            }

            DrainLoop();
        }

        /// <summary>
        /// Advances the runner until it reaches a Choice node (pause), gets stuck, ends, or hits the
        /// step cap. At a Choice node with no available choices, halts as stuck instead of pausing.
        /// </summary>
        private void DrainLoop()
        {
            while (_activeRunner.State == RunnerState.NodeReady && !_stuck && _steps < MaxSteps)
            {
                // A router Choice is not a pause: Proceed resolves it (first passing branch) like any node.
                if (_activeRunner.CurrentNode is ChoiceNodeData choiceNode && !choiceNode.IsRouter)
                {
                    var available = GetAvailableChoices(choiceNode);
                    if (available.Count == 0)
                    {
                        SetStatus(Tr.T("⚠ Stuck at a choice: no choice passes its condition (or none defined)."), warning: true);
                        Logging.Warning("StarterGraph.Editor", "Run stuck at a choice: no choice passed its condition, or no choices defined.");
                        _waitingChoiceNode = choiceNode;
                        UpdateRunPanel(RunStepKind.Stuck, Tr.T("Stuck at a choice: no choice passes its condition."));
                        _waitingChoiceNode = null;
                        return;
                    }

                    _waitingForChoice = true;
                    _waitingChoiceNode = choiceNode;
                    SetStatus(Tr.F("⏸ Choice: {0} option(s), pick one with Choose.", available.Count));
                    UpdateRunPanel(RunStepKind.Choice, StepText(choiceNode));
                    return;
                }

                _activeRunner.Proceed();
                _steps++;
            }

            if (_activeRunner.State == RunnerState.WaitingForSignal || _activeRunner.State == RunnerState.WaitingForTime)
            {
                var waiting = _activeRunner.CurrentNode;
                var reason = BaseNodeView.WaitReason(waiting);
                SetStatus(Tr.F("⏸ Waiting: {0}.", reason));
                UpdateRunPanel(RunStepKind.Waiting, StepText(waiting));
                return;
            }
            if (_stuck)
            {
                SetStatus(Tr.T("⚠ Stuck: no valid outgoing edge, or an entry condition failed."), warning: true);
                Logging.Warning("StarterGraph.Editor", "Run stuck: no valid outgoing edge, or an entry condition failed. Make sure all nodes are connected.");
                UpdateRunPanel(RunStepKind.Stuck, Tr.T("Stuck: no valid outgoing edge, or an entry condition failed."));
            }
            else if (_steps >= MaxSteps)
            {
                SetStatus(Tr.F("⚠ Aborted after {0} steps: possible infinite loop.", MaxSteps), warning: true);
                Logging.Error("StarterGraph.Editor", $"Run aborted after {MaxSteps} steps: possible infinite loop.");
                UpdateRunPanel(RunStepKind.Stuck, Tr.F("Aborted after {0} steps: possible infinite loop.", MaxSteps));
            }
            else
            {
                SetStatus(Tr.F("■ Ended: {0}.", _endReason));
                UpdateRunPanel(RunStepKind.Ended, Tr.F("Ended: {0}", _endReason));
            }
        }

        /// <summary>
        /// Returns the choices on <paramref name="node"/> that are available: those with a null
        /// condition or whose condition passes against the live context. Empty when null.
        /// </summary>
        private List<BaseChoice> GetAvailableChoices(ChoiceNodeData node)
        {
            var result = new List<BaseChoice>();
            if (node == null) return result;

            foreach (var choice in node.Choices)
            {
                if (choice == null) continue;
                if (choice.Condition == null || choice.Condition.Evaluate(_activeContext))
                    result.Add(choice);
            }
            return result;
        }
    }
}
