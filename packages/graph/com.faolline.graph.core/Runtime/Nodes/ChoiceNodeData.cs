using UnityEngine.Scripting.APIUpdating;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Graph
{
    /// <summary>
    /// A branching point that presents one or more choices to the runtime.
    /// Each choice may carry an optional <see cref="BaseCondition"/>. The
    /// <see cref="Choices"/> list is extensible — downstream libs subclass
    /// <see cref="BaseChoice"/> to add domain-specific fields.
    /// </summary>
    [Serializable]
    [MovedFrom(false, "Faolline.GraphCore", "com.faolline.graphcore.Runtime", null)]
    public class ChoiceNodeData : BaseNodeData
    {
        /// <summary>Canonical type identifier for choice nodes.</summary>
        public const string NodeTypeId = "graphcore/choice";

        [SerializeReference, Tooltip("Branching options presented at this node. Each choice has a title, an optional condition gate, and a unique id used by ChooseById.")]
        private List<BaseChoice> _choices = new List<BaseChoice>();

        [SerializeField, Tooltip("Router: the run takes a branch by itself — the first one whose condition passes " +
            "(a branch without condition always passes: put it last as the default) — instead of waiting for a " +
            "ChooseById. Off: the branches are offered (a player choice).")]
        private bool _isRouter;

        /// <summary>The available choices at this node. Never null. Extensible via subclasses.</summary>
        public List<BaseChoice> Choices => _choices;

        /// <summary>
        /// True for a router: the runner takes the first branch whose <see cref="BaseChoice.Condition"/> passes
        /// (<see cref="GraphRouting.ResolveRouterBranch"/>) instead of waiting for <c>ChooseById</c>. This is how a
        /// graph branches by itself ("quest done → ending A, otherwise → ending B").
        /// </summary>
        public bool IsRouter
        {
            get => _isRouter;
            set => _isRouter = value;
        }
    }
}
