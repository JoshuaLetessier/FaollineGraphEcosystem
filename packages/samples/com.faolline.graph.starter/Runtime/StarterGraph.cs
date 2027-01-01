using UnityEngine;
using Faolline.Graph;

namespace Faolline.Graph.Starter
{
    /// <summary>
    /// Concrete graph asset of the StarterGraph template.
    /// Serves as the root asset opened by <see cref="Faolline.Graph.Starter.Editor.StarterGraphEditorWindow"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "StarterGraph/Starter Graph", fileName = "NewStarterGraph")]
    [Icon("Packages/com.faolline.graph.core/Editor/Icons/ico_graph_starter.png")]
    public class StarterGraph : BaseGraph { }
}
