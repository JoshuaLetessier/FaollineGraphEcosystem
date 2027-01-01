using UnityEngine.Scripting.APIUpdating;
using System;

namespace Faolline.Graph
{
    /// <summary>
    /// Marks the entry point of a graph. Every graph must have exactly one start node.
    /// </summary>
    [Serializable]
    [MovedFrom(false, "Faolline.GraphCore", "com.faolline.graphcore.Runtime", null)]
    public class StartNodeData : BaseNodeData
    {
        /// <summary>Canonical type identifier for start nodes.</summary>
        public const string NodeTypeId = "graphcore/start";
    }
}
