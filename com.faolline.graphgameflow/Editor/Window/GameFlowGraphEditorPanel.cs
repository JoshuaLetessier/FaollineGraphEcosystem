using Faolline.GraphLogging.Editor;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;
using Faolline.GraphGameFlow;
using Faolline.GraphLogging;


namespace Faolline.GraphGameFlow.Editor
{
    /// <summary>
    /// Editor panel for game flows, hosted by the unified Graph Editor window: canvas + node inspector, Validate, and
    /// a Run "à sec" outside Play — the flow runs like a driver with auto-advance, but scene loads are simulated
    /// (<see cref="DryRunSceneLoader"/>: recorded, nothing loaded). It stops at a choice (buttons), at a signal wait
    /// (raise it from the Context tab, scene-load signals included) and at a timed wait (Continue skips it).
    /// </summary>
    public class GameFlowGraphEditorPanel : GraphEditorPanel
    {
        private GameFlowNodeInspectorView _inspector;

        [InitializeOnLoadMethod]
        private static void Register() =>
            GraphEditorWindowRegistry.RegisterPanel(typeof(GameFlowGraph), () => new GameFlowGraphEditorPanel());

        protected override BaseGraphView CreateGraphView() => new GameFlowGraphView();

        protected override BaseNodeInspectorView CreateNodeInspectorView()
        {
            _inspector = new GameFlowNodeInspectorView();
            return _inspector;
        }

        protected override void OnGraphLoaded(BaseGraph graph)
        {
            _inspector?.SetGraph(graph);
            _inspector?.SetGraphView(GraphView as GameFlowGraphView);
        }

        protected override void PopulateToolbar(Toolbar toolbar)
        {
            toolbar.Add(new ToolbarButton(RunFlow)
            {
                text = Tr.T("▶ Run"),
                tooltip = Tr.T("Run this flow here, without Play (\"à sec\"): scene loads are simulated, the Run panel shows each step and the canvas follows the run.")
            });
            toolbar.Add(new ToolbarButton(ValidateGraph) { text = Tr.T("Validate") });
        }

        private void ValidateGraph()
        {
            if (LoadedGraph == null)
            {
                SetStatus(Tr.T("No graph loaded."), warning: true);
                return;
            }

            var report = GraphValidator.Validate(LoadedGraph);
            if (report.Issues.Count == 0)
            {
                Logging.Report("GraphGameFlow.Editor", "Validation passed: no issues.");
                return;
            }

            foreach (var issue in report.Issues)
            {
                var msg = $"{issue.Severity}: {issue.Message}" +
                          (string.IsNullOrEmpty(issue.NodeId) ? "" : Tr.F(" (node {0})", issue.NodeId));
                if (issue.Severity == GraphIssueSeverity.Error) Logging.Error("GraphGameFlow.Editor", msg);
                else if (issue.Severity == GraphIssueSeverity.Warning) Logging.Warning("GraphGameFlow.Editor", msg);
                else Logging.Report("GraphGameFlow.Editor", msg);
            }
        }

        // ── Run "à sec" (outside Play) ────────────────────────────────────────

        private const int MaxSteps = 1000;

        private BaseRunner _runner;
        private GameFlowContext _context;
        private DryRunSceneLoader _scenes;
        private BaseGraph _runGraph;
        private bool _runPanelWired;
        private bool _stuck;
        private EndReason _endReason = EndReason.Completed;

        /// <summary>True while a Run session is open.</summary>
        public bool HasActiveSession => _runner != null;

        /// <summary>The runner of the open Run session, or null.</summary>
        public BaseRunner Runner => _runner;

        /// <summary>The simulated scene loads / unloads of the open Run, or null.</summary>
        public DryRunSceneLoader Scenes => _scenes;

        /// <summary>The flow context of the open Run, or null.</summary>
        public GameFlowContext Context => _context;

        /// <summary>Starts (or restarts) a dry Run of the loaded flow on a fresh context.</summary>
        public void RunFlow()
        {
            var graph = LoadedGraph;
            if (graph == null) { SetStatus(Tr.T("No graph loaded."), warning: true); return; }
            if (string.IsNullOrEmpty(graph.EntryNodeId))
            {
                SetStatus(Tr.T("No Start node: add one and save before running."), warning: true);
                Notify(Tr.T("Add a Start node and save before running."));
                return;
            }

            _runner?.DetachEditorProbe();   // the previous run leaves the canvas
            _runGraph = graph;
            _stuck = false;
            _endReason = EndReason.Completed;
            _context = new GameFlowContext();
            _scenes = new DryRunSceneLoader(_context);
            _context.SceneLoader = _scenes;
            _context.InitFromGraph(graph);
            var startValues = RunScenarios.ApplySelected(graph, _context);

            _runner = new BaseRunner { ShowInEditor = true };   // the canvas follows this run
            _runner.OnEnded += reason => _endReason = reason;
            _runner.OnStuck += () => _stuck = true;

            WireRunPanel();
            ShowRunPanel(true);
            try
            {
                _runner.Start(graph, _context, new NodeExecutorRegistry());
            }
            catch (GraphCycleException ex)
            {
                Logging.Error("GraphGameFlow.Editor", $"Cycle detected in graph: {ex.CyclicGraphId}. Run aborted.");
                Show(RunStepKind.Stuck, Tr.T("Cycle detected: the run cannot start."));
                return;
            }
            Drain();
            if (startValues != null) SetStatus(Tr.F("{0}   (start values: {1})", StatusText, startValues));
        }

        /// <summary>Ends the Run session: the panel closes and the canvas forgets the run.</summary>
        public void StopRun()
        {
            _runner?.DetachEditorProbe();
            _runner = null;
            _context = null;
            _scenes = null;
            ShowRunPanel(false);
            SetStatus(string.Empty);
            GraphRunMonitor.NotifyChanged();
        }

        // Closing the tab ends its Run: the canvas must not keep showing a run nobody can stop.
        protected override void OnTeardown() { if (HasActiveSession) StopRun(); }

        /// <summary>Picks a branch at the choice the run waits on, then runs on.</summary>
        public void Choose(string choiceId)
        {
            if (_runner == null || !(_runner.CurrentNode is ChoiceNodeData) || _runner.State != RunnerState.NodeReady) return;
            _runner.ChooseById(choiceId);
            Drain();
        }

        /// <summary>Runs on: after a Back, or past a timed wait (skipped).</summary>
        public void Continue()
        {
            if (_runner == null) return;
            if (_runner.State == RunnerState.WaitingForTime) _runner.Tick(float.MaxValue);
            if (_runner.State == RunnerState.NodeReady && !(_runner.CurrentNode is ChoiceNodeData c && !c.IsRouter))
                _runner.Proceed();
            Drain();
        }

        /// <summary>Raises a signal into the run (the Context tab's Raise): a node waiting for it resumes.</summary>
        public void RaiseSignal(string name)
        {
            if (_runner == null || string.IsNullOrEmpty(name)) return;
            _runner.RaiseSignal(name);
            Drain();
        }

        /// <summary>Steps back one node, restoring earlier values.</summary>
        public void GoBack()
        {
            if (_runner == null || !_runner.CanGoBack) return;
            _stuck = false;
            _runner.GoBack();
            ShowCurrent(paused: true);
        }

        /// <summary>Steps back to the most recent checkpoint.</summary>
        public void GoBackToCheckpoint()
        {
            if (_runner == null || !_runner.CanGoBackToCheckpoint) return;
            _stuck = false;
            _runner.GoBackToCheckpoint();
            ShowCurrent(paused: true);
        }

        private void WireRunPanel()
        {
            if (_runPanelWired) return;
            _runPanelWired = true;
            RunPanel.ChoiceClicked += Choose;
            RunPanel.ContinueClicked += Continue;
            RunPanel.BackClicked += GoBack;
            RunPanel.CheckpointClicked += GoBackToCheckpoint;
            RunPanel.RestartClicked += RunFlow;
            RunPanel.StopClicked += StopRun;
            RunPanel.HistoryClicked += back => { for (int i = 0; i < back && _runner != null; i++) _runner.GoBack(); _stuck = false; ShowCurrent(paused: true); };
            RunPanel.Context.ValueEdited += () => ShowCurrent(paused: _runner != null && _runner.State == RunnerState.NodeReady && !(_runner.CurrentNode is ChoiceNodeData));
            RunPanel.Context.SignalRaiseRequested += RaiseSignal;
        }

        // Auto-advance, like a driver: proceed through the nodes until a choice, a wait, the end or a dead end.
        private void Drain()
        {
            if (_runner == null) return;
            int steps = 0;
            while (_runner.State == RunnerState.NodeReady && !_stuck && steps++ < MaxSteps)
            {
                if (_runner.CurrentNode is ChoiceNodeData choice && !choice.IsRouter) break;   // a choice waits for a pick
                _runner.Proceed();
            }
            if (steps >= MaxSteps)
            {
                Logging.Error("GraphGameFlow.Editor", $"Run aborted after {MaxSteps} steps: possible infinite loop.");
                Show(RunStepKind.Stuck, Tr.F("Aborted after {0} steps: possible infinite loop.", MaxSteps));
                return;
            }
            ShowCurrent(paused: false);
        }

        private void ShowCurrent(bool paused)
        {
            if (_runner == null) return;
            var node = _runner.CurrentNode;
            if (_stuck) { Show(RunStepKind.Stuck, Tr.T("Stuck: no valid branch from this node, or an entry condition failed.")); return; }
            switch (_runner.State)
            {
                case RunnerState.Ended:
                    Show(RunStepKind.Ended, Tr.F("Ended: {0}", _endReason));
                    return;
                case RunnerState.WaitingForSignal:
                case RunnerState.WaitingForTime:
                    Show(RunStepKind.Waiting, StepText(node), BaseNodeView.WaitReason(node));
                    return;
            }
            if (node is ChoiceNodeData choice && !choice.IsRouter) { Show(RunStepKind.Choice, StepText(node)); return; }
            Show(RunStepKind.Node, StepText(node), paused ? Tr.T("Continue to run on.") : null);
        }

        private void Show(RunStepKind kind, string text, string caption = null)
        {
            SetStatus(StatusLine(kind, text), warning: kind == RunStepKind.Stuck);
            if (!_runPanelWired) return;
            var node = _runner?.CurrentNode;
            var scenes = _context != null && _context.LoadedScenes.Count > 0 ? Tr.T("Scenes: ") + string.Join(", ", _context.LoadedScenes) : Tr.T("No scene loaded");
            var step = new RunStepInfo
            {
                Kind = kind,
                Text = text,
                Caption = string.IsNullOrEmpty(caption) ? scenes : caption + "   ·   " + scenes,
                CanContinue = _runner != null && (_runner.State == RunnerState.WaitingForTime
                    || kind == RunStepKind.Node && _runner.State == RunnerState.NodeReady)
            };
            if (kind == RunStepKind.Choice && node is ChoiceNodeData choiceNode)
                foreach (var c in choiceNode.Choices)
                {
                    if (c == null) continue;
                    bool available = c.Condition == null || c.Condition.Evaluate(_context);
                    step.Choices.Add(new RunChoiceItem
                    {
                        Id = c.Id,
                        Label = string.IsNullOrEmpty(c.Title) ? c.Id : c.Title,
                        Available = available,
                        Reason = available ? null : NodeContentText.Describe(c.Condition)
                    });
                }
            RunPanel.ShowStep(step);
            RunPanel.SetHistory(History());
            RunPanel.SetNavigation(_runner != null && _runner.CanGoBack, _runner != null && _runner.CanGoBackToCheckpoint);
            RunPanel.Context.Bind(_context, _runGraph, node);
            GraphRunMonitor.NotifyChanged();
        }

        private static string StatusLine(RunStepKind kind, string text)
        {
            switch (kind)
            {
                case RunStepKind.Choice: return Tr.F("⏸ Choice: {0}", text);
                case RunStepKind.Waiting: return Tr.F("⏸ Waiting: {0}", text);
                case RunStepKind.Ended: return $"■ {text}";
                case RunStepKind.Stuck: return $"⚠ {text}";
                default: return $"▶ {text}";
            }
        }

        private static string StepText(BaseNodeData node)
            => node == null ? string.Empty : !string.IsNullOrEmpty(node.Title) ? node.Title : node.NodeType;

        // History rows from the runner's own history (exact steps back), plus the current node.
        private List<RunHistoryItem> History()
        {
            var rows = new List<RunHistoryItem>();
            if (_runner == null) return rows;
            var left = _runner.HistoryNodes;
            var current = _runner.CurrentNode;
            bool endedOnLast = _runner.State == RunnerState.Ended && left.Count > 0 && left[left.Count - 1] == current;
            for (int i = 0; i < left.Count; i++)
                rows.Add(new RunHistoryItem { Text = StepText(left[i]), StepsBack = endedOnLast && i == left.Count - 1 ? 0 : left.Count - i });
            if (!endedOnLast && current != null) rows.Add(new RunHistoryItem { Text = StepText(current), StepsBack = 0 });
            return rows;
        }
    }
}
