using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using Faolline.Graph;
using Faolline.Graph.Editor;

namespace Faolline.Graph.Starter.Editor
{
    /// <summary>
    /// Canvas view for <see cref="Faolline.Graph.StartNodeData"/>. One output port named "out".
    /// </summary>
    public class StartNodeView : BaseNodeView
    {
        public StartNodeView(StartNodeData data)
        {
            title = "Start";
            Initialize(data);
        }

        protected override void OnBuildView()
        {
            var output = Port.Create<StarterEdgeView>(
                Orientation.Horizontal,
                Direction.Output,
                Port.Capacity.Single,
                typeof(bool));
            output.portName = "out";
            outputContainer.Add(output);
        }
    }
}
