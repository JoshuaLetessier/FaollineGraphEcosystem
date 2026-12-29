using Faolline.GraphLogging.Editor;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphQuest.Editor
{
    /// <summary>
    /// Editor panel for quest graphs, hosted by the unified Graph Editor window (<c>Window ▸ Faolline ▸ Graph
    /// Editor</c>, or double-click a <see cref="QuestGraph"/> asset): canvas + objective inspector, and a Run outside
    /// Play — the quest evaluated live on a fresh context: the canvas shows each objective's state (locked dimmed,
    /// available, completed), the Run panel lists the objectives (an active one can be completed by hand to test what
    /// it unlocks) and logs every change; the Context tab edits the values the conditions read.
    /// </summary>
    public sealed class QuestGraphEditorPanel : GraphEditorPanel
    {
        private QuestNodeInspectorView _inspector;

        private QuestEvaluator _evaluator;
        private QuestContext _context;
        private QuestGraph _runQuest;
        private bool _runPanelWired;
        private readonly List<string> _log = new List<string>();

        [InitializeOnLoadMethod]
        private static void Register() =>
            GraphEditorWindowRegistry.RegisterPanel(typeof(QuestGraph), () => new QuestGraphEditorPanel());

        protected override BaseGraphView CreateGraphView() => new QuestGraphView();

        protected override BaseNodeInspectorView CreateNodeInspectorView()
        {
            _inspector = new QuestNodeInspectorView();
            return _inspector;
        }

        protected override void OnGraphLoaded(BaseGraph graph) => _inspector?.SetGraph(graph);

        protected override void PopulateToolbar(Toolbar toolbar)
        {
            toolbar.Add(new ToolbarButton(RunQuest)
            {
                text = Tr.T("▶ Run"),
                tooltip = Tr.T("Evaluate this quest here, without Play: the canvas shows each objective's state, the Run panel lists them, and the Context tab changes the values their conditions read.")
            });
        }

        // ── Run (outside Play) ────────────────────────────────────────────────

        /// <summary>True while a Run session is open.</summary>
        public bool HasActiveSession => _evaluator != null;

        /// <summary>The evaluator of the open Run session, or null.</summary>
        public QuestEvaluator Evaluator => _evaluator;

        /// <summary>The Run's change log, oldest first ("Find the key → Active").</summary>
        public IReadOnlyList<string> Log => _log;

        /// <summary>Starts (or restarts) a Run of the loaded quest on a fresh context.</summary>
        public void RunQuest()
        {
            var quest = LoadedGraph as QuestGraph;
            if (quest == null)
            {
                SetStatus(Tr.T("No quest loaded."), warning: true);
                return;
            }

            _evaluator?.DetachEditorProbe();   // the previous run leaves the canvas
            _runQuest = quest;
            _log.Clear();
            _context = new QuestContext();
            _context.InitFromGraph(quest);
            var startValues = RunScenarios.ApplySelected(quest, _context);   // the Context tab's start values

            _evaluator = new QuestEvaluator(quest, _context);
            _evaluator.OnObjectiveStateChanged += (id, state) => _log.Add($"{ObjectiveTitle(id)} → {state}");
            _evaluator.OnQuestStateChanged += state => _log.Add(Tr.F("Quest → {0}", state));
            _evaluator.OnRewardFired += id => _log.Add(Tr.F("Reward: {0}", ObjectiveTitle(id)));
            _evaluator.ShowInEditor();   // the canvas follows the states

            WireRunPanel();
            ShowRunPanel(true);
            Evaluate();
            SetStatus(Tr.F("▶ Quest {0}", _evaluator.State) + (startValues != null ? Tr.F("   (start values: {0})", startValues) : string.Empty));
        }

        // Closing the tab ends its Run: the canvas must not keep showing a run nobody can stop.
        protected override void OnTeardown() { if (HasActiveSession) StopRun(); }

        /// <summary>Ends the Run session: the panel closes and the canvas forgets the run.</summary>
        public void StopRun()
        {
            _evaluator?.DetachEditorProbe();
            _evaluator = null;
            _context = null;
            _log.Clear();
            ShowRunPanel(false);
            SetStatus(string.Empty);
            GraphRunMonitor.NotifyChanged();
        }

        /// <summary>
        /// Marks an active objective completed by hand (as its completion condition would), then re-evaluates:
        /// what it unlocks becomes available.
        /// </summary>
        public void CompleteObjective(string objectiveId)
        {
            if (_evaluator == null || _runQuest == null || string.IsNullOrEmpty(objectiveId)) return;
            _context.AddToCollection(QuestContextKeys.CompletedSet(_runQuest.ResolveQuestId()), objectiveId);
            Evaluate();
        }

        private void Evaluate()
        {
            if (_evaluator == null) return;
            _evaluator.Evaluate();
            GraphRunMonitor.NotifyChanged();
            ShowState();
        }

        private void WireRunPanel()
        {
            if (_runPanelWired) return;
            _runPanelWired = true;
            RunPanel.ChoiceClicked += CompleteObjective;
            RunPanel.RestartClicked += RunQuest;
            RunPanel.StopClicked += StopRun;
            RunPanel.Context.ValueEdited += Evaluate;
            RunPanel.Context.SignalRaiseRequested += name =>
            {
                if (_context == null) return;
                _context.RaiseSignal(name);
                Evaluate();
            };
        }

        // The step card: the quest and its objectives — an active one is a button that completes it, the others are
        // listed greyed with their state. The history is the change log (not a path: a quest has no Back).
        private void ShowState()
        {
            if (!_runPanelWired || _evaluator == null) return;
            var step = new RunStepInfo
            {
                Kind = _evaluator.State == QuestState.Completed || _evaluator.State == QuestState.Failed
                    ? RunStepKind.Ended : RunStepKind.Node,
                Text = $"{_evaluator.DisplayName}: {_evaluator.State}",
                Caption = Tr.F("{0} of {1} required objective(s) completed. Click an active objective to complete it by hand.", _evaluator.RequiredCompleted, _evaluator.RequiredTotal)
            };
            foreach (var objective in _evaluator.GetObjectives())
            {
                bool active = objective.State == QuestState.Active;
                var label = (active ? "✓ " : StateMark(objective.State)) + objective.DisplayName +
                            (objective.HasProgress ? $" ({objective.Progress}/{objective.ProgressTarget})" : string.Empty);
                step.Choices.Add(new RunChoiceItem
                {
                    Id = objective.Id,
                    Label = label,
                    Available = active,
                    Reason = active ? null : objective.State.ToString().ToLowerInvariant()
                });
            }
            RunPanel.ShowStep(step);

            var rows = new List<RunHistoryItem>(_log.Count);
            foreach (var line in _log) rows.Add(new RunHistoryItem { Text = line, StepsBack = -1 });
            RunPanel.SetHistory(rows);
            RunPanel.SetNavigation(false, false);
            RunPanel.Context.Bind(_context, _runQuest, null);
        }

        private static string StateMark(QuestState state)
        {
            switch (state)
            {
                case QuestState.Completed: return "✔ ";
                case QuestState.Locked: return "🔒 ";
                case QuestState.Failed: return "✕ ";
                default: return string.Empty;
            }
        }

        private string ObjectiveTitle(string id)
        {
            if (_runQuest != null)
                foreach (var node in _runQuest.Nodes)
                    if (node is ObjectiveNodeData obj && obj.Id == id)
                        return string.IsNullOrEmpty(obj.Title) ? id : obj.Title;
            return id;
        }
    }
}
