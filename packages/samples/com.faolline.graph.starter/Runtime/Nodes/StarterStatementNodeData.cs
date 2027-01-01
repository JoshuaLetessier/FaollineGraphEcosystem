using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using Faolline.Graph;

namespace Faolline.Graph.Starter
{
    /// <summary>
    /// A statement node with an editable <see cref="Label"/> field.
    /// Used in the StarterGraph verification package to exercise the inspector and runtime.
    /// </summary>
    [MovedFrom(false, "Faolline.StarterGraph", "com.faolline.starterGraph.Runtime", null)]
    [Serializable]
    public class StarterStatementNodeData : StatementNodeData
    {
        /// <summary>Canonical type identifier for StarterGraph statement nodes.</summary>
        public new const string NodeTypeId = "startergraph/statement";

        [SerializeField] private string _label = string.Empty;

        /// <summary>Editable display text for this statement node.</summary>
        public string Label
        {
            get => _label;
            set => _label = value ?? string.Empty;
        }
    }
}
