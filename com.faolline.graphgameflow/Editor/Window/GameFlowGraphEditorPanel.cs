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
    /// Editor panel for authoring <see cref="GameFlowGraph"/> assets, hosted by the unified Graph Editor window
    /// (<c>Window ▸ Faolline ▸ Graph Editor</c>, or double-click a <see cref="GameFlowGraph"/>). The toolbar offers Save
    /// (shared) and Validate; running a flow is done with a <c>GraphFlowDriver</c> in Play.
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
            toolbar.Add(new ToolbarButton(ValidateGraph) { text = "Validate" });
        }

        private void ValidateGraph()
        {
            if (LoadedGraph == null)
            {
                Logging.Warning("GraphGameFlow", "[GraphGameFlow] No graph loaded to validate.");
                return;
            }

            var report = GraphValidator.Validate(LoadedGraph);
            if (report.Issues.Count == 0)
            {
                Logging.Info("GraphGameFlow", "[GraphGameFlow] Validation passed: no issues.");
                return;
            }

            foreach (var issue in report.Issues)
            {
                var msg = $"[GraphGameFlow] {issue.Severity}: {issue.Message}" +
                          (string.IsNullOrEmpty(issue.NodeId) ? "" : $" (node {issue.NodeId})");
                if (issue.Severity == GraphIssueSeverity.Error) Logging.Error("GraphGameFlow", msg);
                else if (issue.Severity == GraphIssueSeverity.Warning) Logging.Warning("GraphGameFlow", msg);
                else Logging.Info("GraphGameFlow", msg);
            }
        }
    }
}
