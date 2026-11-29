using UnityEditor.Experimental.GraphView;
using UnityEngine;
using Faolline.GraphCore.Editor;

namespace Faolline.GraphQuest.Editor
{
    /// <summary>
    /// Canvas view for <see cref="ObjectiveNodeData"/>: an input "requires" (prerequisites) and an output
    /// "unlocks" (dependents). The body shows the description, how the objective completes (condition or
    /// progress), how it fails, its reward, time limit and prerequisite rule, plus chips for optional / hidden
    /// objectives and the entry / end of the quest DAG.
    /// </summary>
    public sealed class ObjectiveNodeView : BaseNodeView
    {
        private static readonly Color EntryGreen = new Color32(0x4c, 0xaf, 0x6e, 0xff);
        private static readonly Color EndRed = new Color32(0xe0, 0x5c, 0x5c, 0xff);

        private readonly ObjectiveNodeData _data;
        private readonly bool _isEntry;
        private readonly bool _isTerminal;

        public ObjectiveNodeView(ObjectiveNodeData data, bool isEntry = false, bool isTerminal = false)
        {
            _data = data;
            _isEntry = isEntry;
            _isTerminal = isTerminal;
            title = "Objective";
            Initialize(data);
        }

        protected override void OnBuildView()
        {
            var input = Port.Create<QuestEdgeView>(
                Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            input.portName = "requires";
            inputContainer.Add(input);

            var output = Port.Create<QuestEdgeView>(
                Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
            output.portName = "unlocks";
            outputContainer.Add(output);
        }

        protected override void OnBuildContent()
        {
            if (_data != null)
            {
                if (!string.IsNullOrEmpty(_data.Description)) AddPreview(_data.Description, 110);

                if (!string.IsNullOrEmpty(_data.ProgressCollectionKey))
                    AddRow(GraphIcon.List, "count", $"{_data.ProgressCollectionKey} ≥ {Mathf.Max(1, _data.ProgressTarget)}",
                        "Completes when the collection holds this many entries.");
                if (_data.CompletionCondition != null)
                    AddRow(GraphIcon.Check, "done when", NodeContentText.Describe(_data.CompletionCondition));
                if (_data.FailCondition != null)
                    AddRow(GraphIcon.Flag, "fails if", NodeContentText.Describe(_data.FailCondition));
                if (_data.TimeLimitSeconds > 0f)
                    AddRow(GraphIcon.Clock, "time limit", NodeContentText.Seconds(_data.TimeLimitSeconds));
                if (_data.Reward != null)
                    AddRow(GraphIcon.Bolt, "reward", NodeContentText.Describe(_data.Reward));
                var prereqs = PrerequisiteRule(_data.RequiredPrerequisiteCount);
                if (prereqs != null)
                    AddRow(GraphIcon.Branch, "needs", prereqs,
                        "How many prerequisites must be complete to unlock it (k-of-N). Default: all of them.");
            }

            AddDefaultContent();

            if (_data != null && !_data.Required) AddChip("optional", BaseNodeView.ChipGrey, "Not needed to complete the quest.");
            if (_data != null && _data.IsHideObjective) AddChip("hidden", BaseNodeView.ChipGrey, "Hidden from the player (a secret or a surprise).");
            // A quest has no Start/End node: the entry objectives (no prerequisite) and the terminal ones (nothing
            // depends on them) mark the begin/end of the DAG. Refreshes on Save / ↻.
            if (_isEntry) AddChip("entry", EntryGreen, "No prerequisite: available from the start.");
            if (_isTerminal) AddChip("end", EndRed, "Nothing depends on it.");
        }

        /// <summary>
        /// The k-of-N rule as text, or null for the default (-1: all prerequisites). 1 = any one, k &gt; 1 = k of
        /// them, any other value ≤ 0 = prerequisites ignored.
        /// </summary>
        public static string PrerequisiteRule(int k)
        {
            if (k == -1) return null;
            if (k == 1) return "any one prerequisite";
            if (k > 1) return k + " of its prerequisites";
            return "nothing (prerequisites ignored)";
        }
    }
}
