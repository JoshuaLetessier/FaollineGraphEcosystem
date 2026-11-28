using System;
using System.Collections.Generic;
using UnityEngine;
using Faolline.GraphCore;

namespace Faolline.GraphQuest
{
    /// <summary>
    /// Fluent, code-first authoring for a <see cref="QuestGraph"/>. Declare objectives, their completion/fail
    /// conditions, prerequisites (a single id for a chain, several for a DAG join), optional flags, and reward
    /// hooks, then <see cref="Build"/>. <see cref="Build"/> rejects an empty quest, an unknown prerequisite, and a
    /// cyclic prerequisite topology (with a <c>[GraphQuest]</c> diagnostic) before returning a graph.
    /// </summary>
    public sealed class QuestBuilder
    {
        private readonly string _questId;
        private string _displayName = string.Empty;
        private string _description = string.Empty;
        private BaseCondition _unlock;
        private BaseAction _questReward;
        private QuestCompletionRule _completionRule = QuestCompletionRule.AllRequired;
        private int _completionThreshold;
        private readonly List<ObjectiveSpec> _objectives = new List<ObjectiveSpec>();

        private QuestBuilder(string questId) => _questId = questId ?? string.Empty;

        /// <summary>Starts a quest with a stable logical id (scopes the quest's context collections).</summary>
        public static QuestBuilder Create(string questId) => new QuestBuilder(questId);

        /// <summary>Sets the quest's display title for a journal UI (falls back to the id when unset).</summary>
        public QuestBuilder Named(string displayName) { _displayName = displayName ?? string.Empty; return this; }

        /// <summary>Sets the quest's longer description for a journal UI.</summary>
        public QuestBuilder Describe(string description) { _description = description ?? string.Empty; return this; }

        /// <summary>Sets the quest-level unlock condition (the whole quest stays Locked until it holds).</summary>
        public QuestBuilder UnlockWhen(BaseCondition condition) { _unlock = condition; return this; }

        /// <summary>
        /// Chains this quest after others: it stays Locked until ALL of <paramref name="prerequisiteQuestIds"/> are
        /// Completed (a convenience for <c>UnlockWhen(QuestCompletedCondition.For(...))</c>). Quests evaluate against
        /// the same shared context, so evaluate the prerequisite quests before (or alongside) this one.
        /// </summary>
        public QuestBuilder UnlockAfter(params string[] prerequisiteQuestIds)
            => UnlockWhen(QuestCompletedCondition.For(prerequisiteQuestIds));

        /// <summary>Declares an objective and returns its sub-builder.</summary>
        public ObjectiveBuilder AddObjective(string objectiveId)
        {
            var spec = new ObjectiveSpec(objectiveId);
            _objectives.Add(spec);
            return new ObjectiveBuilder(this, spec);
        }

        /// <summary>Sets the completion rule to <see cref="QuestCompletionRule.AnyRequired"/>: the quest completes when at least one required objective is done.</summary>
        public QuestBuilder CompleteOnAny() { _completionRule = QuestCompletionRule.AnyRequired; return this; }

        /// <summary>Sets the completion rule to <see cref="QuestCompletionRule.Threshold"/>: the quest completes when at least <paramref name="count"/> required objectives are done.</summary>
        public QuestBuilder CompleteOnThreshold(int count) { _completionRule = QuestCompletionRule.Threshold; _completionThreshold = count; return this; }

        /// <summary>Sets the reward fired once when the quest completes.</summary>
        public QuestBuilder RewardQuestWith(BaseAction reward) { _questReward = reward; return this; }

        /// <summary>
        /// Validates and constructs the <see cref="QuestGraph"/>: objectives become <see cref="ObjectiveNodeData"/>
        /// nodes, prerequisites become <c>From→To</c> edges. Throws an <see cref="InvalidOperationException"/> with
        /// a <c>[GraphQuest]</c> message on an empty quest, a duplicate/unknown objective id, or a cycle.
        /// </summary>
        public QuestGraph Build()
        {
            if (_objectives.Count == 0)
                throw new InvalidOperationException($"[GraphQuest] Quest '{_questId}' has no objectives.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var o in _objectives)
            {
                if (string.IsNullOrEmpty(o.Id))
                    throw new InvalidOperationException($"[GraphQuest] Quest '{_questId}' has an objective with an empty id.");
                if (!ids.Add(o.Id))
                    throw new InvalidOperationException($"[GraphQuest] Quest '{_questId}' has a duplicate objective id '{o.Id}'.");
            }
            foreach (var o in _objectives)
                foreach (var p in o.Requires)
                    if (!ids.Contains(p))
                        throw new InvalidOperationException(
                            $"[GraphQuest] Quest '{_questId}' objective '{o.Id}' requires unknown objective '{p}'.");

            DetectCycle();

            var quest = ScriptableObject.CreateInstance<QuestGraph>();
            quest.name = _questId;
            quest.QuestId = _questId;
            quest.DisplayName = _displayName;
            quest.Description = _description;
            quest.UnlockCondition = _unlock;
            quest.CompletionReward = _questReward;
            quest.CompletionRule = _completionRule;
            quest.CompletionThreshold = _completionThreshold;

            var positions = Layout();
            foreach (var o in _objectives)
            {
                quest.AddNode(new ObjectiveNodeData
                {
                    Id = o.Id,
                    Position = positions[o.Id],
                    NodeType = ObjectiveNodeData.NodeTypeId,
                    Title = o.Title,
                    Description = o.Description,
                    CompletionCondition = o.Completion,
                    FailCondition = o.Fail,
                    Required = o.Required,
                    Reward = o.Reward,
                    RequiredPrerequisiteCount = o.RequiredPrerequisiteCount,
                    TimeLimitSeconds = o.TimeLimitSeconds
                });
            }

            // An objective requires its prerequisite, so the edge runs prerequisite → objective.
            foreach (var o in _objectives)
                foreach (var p in o.Requires)
                    quest.AddEdge(new BaseEdgeData
                    {
                        Id = Guid.NewGuid().ToString("D"),
                        FromNodeId = p,
                        ToNodeId = o.Id,
                        PortName = "unlocks"
                    });

            return quest;
        }

        // Editor layout, so a built quest opens readable: column = longest prerequisite chain (an objective sits
        // right of everything it requires), row = declaration order within the column. Runs after DetectCycle.
        private const float ColumnWidth = 320f;
        private const float RowHeight = 180f;

        private Dictionary<string, Vector2> Layout()
        {
            var specs = new Dictionary<string, ObjectiveSpec>(StringComparer.Ordinal);
            foreach (var o in _objectives) specs[o.Id] = o;

            var depth = new Dictionary<string, int>(StringComparer.Ordinal);
            int Depth(string id)
            {
                if (depth.TryGetValue(id, out var d)) return d;
                d = 0;
                foreach (var req in specs[id].Requires) d = Math.Max(d, Depth(req) + 1);
                return depth[id] = d;
            }

            var rows = new Dictionary<int, int>();
            var positions = new Dictionary<string, Vector2>(StringComparer.Ordinal);
            foreach (var o in _objectives)
            {
                int column = Depth(o.Id);
                rows.TryGetValue(column, out var row);
                rows[column] = row + 1;
                positions[o.Id] = new Vector2(column * ColumnWidth, row * RowHeight);
            }
            return positions;
        }

        // DFS over the "requires" relation; throws naming the first cycle found.
        private void DetectCycle()
        {
            var deps = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var o in _objectives) deps[o.Id] = o.Requires;

            var state = new Dictionary<string, int>(StringComparer.Ordinal); // 0 unvisited, 1 visiting, 2 done
            var path = new List<string>();

            foreach (var o in _objectives)
                if (!state.ContainsKey(o.Id) && Visit(o.Id, deps, state, path, out var cycle))
                    throw new InvalidOperationException(
                        $"[GraphQuest] Quest '{_questId}' has a cyclic prerequisite: {cycle}.");
        }

        private static bool Visit(string id, Dictionary<string, List<string>> deps,
            Dictionary<string, int> state, List<string> path, out string cycle)
        {
            state[id] = 1;
            path.Add(id);
            if (deps.TryGetValue(id, out var reqs))
            {
                foreach (var next in reqs)
                {
                    state.TryGetValue(next, out var s);
                    if (s == 1)
                    {
                        int from = path.IndexOf(next);
                        var loop = path.GetRange(from, path.Count - from);
                        loop.Add(next);
                        cycle = string.Join(" → ", loop);
                        return true;
                    }
                    if (s == 0 && Visit(next, deps, state, path, out cycle))
                        return true;
                }
            }
            path.RemoveAt(path.Count - 1);
            state[id] = 2;
            cycle = null;
            return false;
        }

        /// <summary>Mutable authoring record for one objective; consumed by <see cref="Build"/>.</summary>
        internal sealed class ObjectiveSpec
        {
            public readonly string Id;
            public string Title = string.Empty;
            public string Description = string.Empty;
            public BaseCondition Completion;
            public BaseCondition Fail;
            public bool Required = true;
            public BaseAction Reward;
            public readonly List<string> Requires = new List<string>();
            public int RequiredPrerequisiteCount = -1; // -1 = all (AND); k = k-of-N
            public float TimeLimitSeconds; // 0 = no limit
            public ObjectiveSpec(string id) => Id = id;
        }
    }
}
