using UnityEngine.Scripting.APIUpdating;
using System;

namespace Faolline.Graph
{
    /// <summary>
    /// Represents a single intermediate statement in the graph.
    /// </summary>
    [Serializable]
    [MovedFrom(false, "Faolline.GraphCore", "com.faolline.graphcore.Runtime", null)]
    public class StatementNodeData : BaseNodeData
    {
        /// <summary>Canonical type identifier for statement nodes.</summary>
        public const string NodeTypeId = "graphcore/statement";
    }
}
