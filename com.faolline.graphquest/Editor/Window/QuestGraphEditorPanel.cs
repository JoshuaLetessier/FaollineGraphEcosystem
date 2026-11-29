using UnityEditor;
using Faolline.GraphCore;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphQuest.Editor
{
    /// <summary>
    /// Editor panel for <see cref="QuestGraph"/> assets, hosted by the unified Graph Editor window
    /// (<c>Window ▸ Faolline ▸ Graph Editor</c>, or double-click a quest asset). Authoring only — a quest is evaluated
    /// reactively (no runner), so there is no Run loop; the shared toolbar's Save / Arrange / ↻ Refresh apply.
    /// </summary>
    public sealed class QuestGraphEditorPanel : GraphEditorPanel
    {
        private QuestNodeInspectorView _inspector;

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
    }
}
