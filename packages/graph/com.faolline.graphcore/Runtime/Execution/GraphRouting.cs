namespace Faolline.GraphCore
{
    /// <summary>
    /// How a graph branches by itself: a <see cref="ChoiceNodeData"/> marked <see cref="ChoiceNodeData.IsRouter"/>
    /// takes the first branch whose condition passes. A branch without condition always passes, so the
    /// unconditional branch placed last is the default ("else"). Shared by every runner (linear, dialogue, flow).
    /// </summary>
    public static class GraphRouting
    {
        /// <summary>
        /// The id of the branch a router takes in <paramref name="context"/>: the first branch whose condition passes
        /// (a null condition passes). Null when no branch passes (the run is stuck there).
        /// <paramref name="passing"/> counts the branches that pass — more than one conditional branch passing at
        /// once usually means overlapping conditions.
        /// </summary>
        public static string ResolveRouterBranch(ChoiceNodeData router, BaseContext context, out int passing)
        {
            passing = 0;
            string first = null;
            if (router?.Choices == null) return null;
            foreach (var choice in router.Choices)
            {
                if (choice == null) continue;
                if (choice.Condition == null || choice.Condition.Evaluate(context))
                {
                    first ??= choice.Id;
                    passing++;
                }
            }
            return first;
        }

        /// <summary>As <see cref="ResolveRouterBranch(ChoiceNodeData, BaseContext, out int)"/>, without the count.</summary>
        public static string ResolveRouterBranch(ChoiceNodeData router, BaseContext context)
            => ResolveRouterBranch(router, context, out _);

        /// <summary>
        /// True when the choice <paramref name="choiceId"/> of <paramref name="node"/> passes its condition in
        /// <paramref name="context"/> (no condition, or a condition that holds). False for an unknown id.
        /// </summary>
        public static bool BranchPasses(ChoiceNodeData node, string choiceId, BaseContext context)
        {
            if (node?.Choices == null) return false;
            foreach (var choice in node.Choices)
                if (choice != null && choice.Id == choiceId)
                    return choice.Condition == null || choice.Condition.Evaluate(context);
            return false;
        }
    }
}
