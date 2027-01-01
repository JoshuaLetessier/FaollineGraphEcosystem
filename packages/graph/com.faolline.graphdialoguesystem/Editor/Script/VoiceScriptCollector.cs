using Faolline.Graph.Localization.Editor;
using System;
using System.Collections.Generic;
using System.Linq;
using Faolline.Graph;
using Faolline.GraphLocalization.Editor;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>Reads the lines of a dialogue, with their recordings, as they are told. Changes nothing.</summary>
    internal static class VoiceScriptCollector
    {
        /// <param name="table">Opens the tables of a graph, for the keys given.</param>
        public static List<VoiceScriptLine> Collect(DialogueGraph graph,
            Func<DialogueGraph, Func<BaseNodeData, string>, LocalizedLineTable> table, string locale)
        {
            var lines = table(graph, DialogueLocalizationKeys.ForLine);
            // A choice is not a node: its label is read through a stand-in carrying its id and title.
            var choices = table(graph, node => DialogueLocalizationKeys.ChoicePrefix + node.Id);

            var byId = new Dictionary<string, BaseNodeData>();
            foreach (var node in graph.Nodes)
                if (node != null && !string.IsNullOrEmpty(node.Id)) byId[node.Id] = node;
            var previous = graph.Edges.Where(e => e != null && !string.IsNullOrEmpty(e.ToNodeId)).ToLookup(e => e.ToNodeId);

            var result = new List<VoiceScriptLine>();
            foreach (var node in DialogueVoicesPanel.InReadingOrder(graph))
            {
                var line = new VoiceScriptLine
                {
                    LineId = node.Id,
                    Dialogue = graph.name,
                    SpeakerId = node.SpeakerKey ?? string.Empty,
                    Text = lines.GetText(locale, node),
                    SourceText = lines.GetText(lines.SourceLocale, node),
                    Voiced = lines.IsVoiced(node),
                    Status = lines.GetStatus(locale, node),
                    Take = lines.GetTakeState(locale, node),
                    Note = lines.GetNote(node),
                    RecordedText = lines.OutdatedRecordedText(locale, node) ?? string.Empty
                };
                AddLeadIns(line.LeadIns, node);
                result.Add(line);
            }
            return result;

            // Back through the nodes that say nothing, to the lines, choices and starts before them.
            void AddLeadIns(List<VoiceLeadIn> leadIns, BaseNodeData target)
            {
                var seen = new HashSet<string>();
                var toVisit = new Queue<BaseNodeData>();
                toVisit.Enqueue(target);
                while (toVisit.Count > 0)
                {
                    var current = toVisit.Dequeue();
                    if (current.Id == graph.EntryNodeId) Add(leadIns, new VoiceLeadIn(VoiceLeadInKind.Start, null, null));
                    foreach (var edge in previous[current.Id])
                    {
                        if (string.IsNullOrEmpty(edge.FromNodeId) || !byId.TryGetValue(edge.FromNodeId, out var from)) continue;
                        if (from is DialogueLineNodeData said)
                            Add(leadIns, new VoiceLeadIn(VoiceLeadInKind.Line, said.SpeakerKey, Said(lines, said)));
                        else if (from is ChoiceNodeData choice && !choice.IsRouter)
                        {
                            var option = choice.Choices.Find(c => c != null && c.Id == edge.PortName);
                            if (option == null) continue;
                            var probe = new StatementNodeData { Id = option.Id, Title = option.Title };
                            Add(leadIns, new VoiceLeadIn(VoiceLeadInKind.Choice, null, Said(choices, probe)));
                        }
                        else if (from is SubGraphNodeData sub)
                            Add(leadIns, new VoiceLeadIn(VoiceLeadInKind.SubDialogue, null,
                                sub.TargetGraph != null ? sub.TargetGraph.name : sub.Title));
                        else if (seen.Add(from.Id)) toVisit.Enqueue(from);
                    }
                }
            }

            // What leads to a line is context: in the source language rather than missing.
            string Said(LocalizedLineTable source, BaseNodeData node)
            {
                var text = source.GetText(locale, node);
                return text.Length > 0 ? text : source.GetText(source.SourceLocale, node);
            }
        }

        private static void Add(List<VoiceLeadIn> leadIns, VoiceLeadIn added)
        {
            if (!leadIns.Exists(l => l.Kind == added.Kind && l.SpeakerId == added.SpeakerId && l.Text == added.Text))
                leadIns.Add(added);
        }
    }
}
