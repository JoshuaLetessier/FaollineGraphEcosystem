using Faolline.GraphLogging.Editor;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// The node body: what the node does, readable without opening the inspector. Rows (icon · label · value),
    /// chips and a text preview, rebuilt by <see cref="RefreshContent"/>. graphcore fills it from the universal
    /// fields (entry conditions, awaited signals, wait, enter/exit actions, checkpoint) and its own node types
    /// (SubGraph target, conditional Choice branches, End reason); a lib adds its own through
    /// <see cref="OnBuildContent"/>.
    /// </summary>
    public abstract partial class BaseNodeView
    {
        /// <summary>Colour of a chip that marks a state rather than a type (checkpoint, optional…).</summary>
        public static readonly Color ChipGrey = new Color(0.36f, 0.36f, 0.38f);

        private static readonly Color ConditionAmber = new Color32(0xe0, 0xa4, 0x3c, 0xff);

        private VisualElement _content;
        private VisualElement _chips;

        /// <summary>The body container rows are added to (null on a pill, which has no body).</summary>
        protected VisualElement Content => _content;

        /// <summary>
        /// Rebuilds the node body from the data: clears it, then runs <see cref="OnBuildContent"/>. Called at
        /// construction and by <see cref="RefreshVisuals"/> (the canvas runs it after an inspector edit).
        /// </summary>
        public void RefreshContent()
        {
            if (_content == null && !_isPill)
            {
                _content = new VisualElement { name = "fg-node-content", pickingMode = PickingMode.Ignore };
                _content.AddToClassList("fg-node-content");
                extensionContainer.Add(_content);
            }
            _content?.Clear();
            _chips = null;
            foreach (var old in this.Query(className: "fg-header-chip").ToList()) old.RemoveFromHierarchy();
            foreach (var old in this.Query(className: "fg-port-condition").ToList()) old.RemoveFromHierarchy();
            foreach (var port in this.Query<Port>(className: "fg-port--conditional").ToList())
                port.RemoveFromClassList("fg-port--conditional");

            if (_tag != null) _tag.text = HeaderTagText();
            OnBuildContent();

            if (_content != null)
            {
                // Keep the body container last, after anything a view put in the extension container itself.
                if (_content.parent == extensionContainer && extensionContainer.IndexOf(_content) != extensionContainer.childCount - 1)
                    _content.BringToFront();
                _content.style.display = _content.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            RefreshBodyArea();
        }

        // Node.RefreshExpandedState would also run RefreshPorts, which takes EMPTY port containers out of the
        // node: a view that adds its ports after Initialize would then put them outside the node (port.node null,
        // edges not coloured / not found). Only the extension area's visibility is needed here.
        private static readonly System.Reflection.MethodInfo UpdateCollapsibleArea =
            typeof(Node).GetMethod("UpdateCollapsibleAreaVisibility",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        private void RefreshBodyArea()
        {
            if (UpdateCollapsibleArea != null) UpdateCollapsibleArea.Invoke(this, null);
            else if (inputContainer.childCount > 0 && outputContainer.childCount > 0) RefreshExpandedState();
        }

        /// <summary>Rebuilds the body and repaints the colours: what an inspector edit needs.</summary>
        public void RefreshVisuals()
        {
            ApplyTitleFromData();   // the title can be edited, or undone, outside the canvas
            RefreshContent();
            ApplyNodeColor();
        }

        /// <summary>
        /// Fills the node body. The default shows graphcore's content (<see cref="AddDefaultContent"/>); override
        /// to add a lib's own rows, calling <see cref="AddDefaultContent"/> where the universal rows should go.
        /// </summary>
        protected virtual void OnBuildContent() => AddDefaultContent();

        /// <summary>graphcore's content: the node type's own (SubGraph, Choice, End), then the universal rows.</summary>
        protected void AddDefaultContent()
        {
            switch (NodeData)
            {
                case SubGraphNodeData subGraph: AddSubGraphContent(subGraph); break;
                case ChoiceNodeData choice:
                    if (choice.IsRouter)
                        AddRow(GraphIcon.Branch, Tr.T("auto"), Tr.T("first branch whose condition passes"),
                            Tr.T("Router: the run takes a branch by itself; the branch without condition, last, is the default."));
                    AnnotateChoiceBranches(choice);
                    break;
                case EndNodeData end: AddEndContent(end); break;
            }
            AddUniversalRows(NodeData);
        }

        // ── Building blocks ─────────────────────────────────────────────────────

        /// <summary>
        /// Adds a row "icon · label value" to the body. <paramref name="label"/> is a small grey prefix ("if",
        /// "await"); <paramref name="value"/> the text. Returns the row (null on a pill).
        /// </summary>
        protected VisualElement AddRow(GraphIcon icon, string label, string value, string tooltip = null)
        {
            if (_content == null) return null;
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("fg-row");
            if (!string.IsNullOrEmpty(tooltip)) { row.tooltip = tooltip; row.pickingMode = PickingMode.Position; }

            var glyph = new GraphIconElement(icon, 12f);
            glyph.Tint = new Color(1f, 1f, 1f, 0.55f);
            if (icon == GraphIcon.None) glyph.style.visibility = Visibility.Hidden;
            row.Add(glyph);

            if (!string.IsNullOrEmpty(label))
            {
                var l = new Label(label) { pickingMode = PickingMode.Ignore };
                l.AddToClassList("fg-row-label");
                row.Add(l);
            }
            var v = new Label(value ?? string.Empty) { pickingMode = PickingMode.Ignore };
            v.AddToClassList("fg-row-value");
            row.Add(v);

            AddToBody(row);
            return row;
        }

        /// <summary>
        /// Adds a small rounded chip: in the body's chip line on a card, in the header on a pill. Returns it.
        /// </summary>
        protected Label AddChip(string text, Color color, string tooltip = null)
        {
            var chip = new Label(text) { pickingMode = string.IsNullOrEmpty(tooltip) ? PickingMode.Ignore : PickingMode.Position };
            chip.AddToClassList("fg-chip");
            if (!string.IsNullOrEmpty(tooltip)) chip.tooltip = tooltip;
            chip.style.backgroundColor = new Color(color.r, color.g, color.b, 0.28f);
            chip.style.borderTopColor = color;
            chip.style.borderRightColor = color;
            chip.style.borderBottomColor = color;
            chip.style.borderLeftColor = color;

            if (_isPill)
            {
                var header = titleContainer;
                if (header == null) return chip;
                chip.AddToClassList("fg-header-chip");
                header.Add(chip);
                return chip;
            }
            if (_content == null) return chip;
            if (_chips == null)
            {
                _chips = new VisualElement { pickingMode = PickingMode.Ignore };
                _chips.AddToClassList("fg-chips");
                _content.Add(_chips);
            }
            _chips.Add(chip);
            return chip;
        }

        /// <summary>Adds a wrapped, quoted text preview (a dialogue line, a description). Returns it.</summary>
        protected Label AddPreview(string text, int maxLength = 140)
        {
            if (_content == null || string.IsNullOrEmpty(text)) return null;
            var preview = new Label("“" + NodeContentText.Truncate(text.Trim(), maxLength) + "”") { pickingMode = PickingMode.Ignore };
            preview.AddToClassList("fg-preview");
            AddToBody(preview);
            return preview;
        }

        /// <summary>Adds any element to the body, above the chip line.</summary>
        protected void AddToBody(VisualElement element)
        {
            if (_content == null || element == null) return;
            if (_chips != null && _chips.parent == _content) _content.Insert(_content.IndexOf(_chips), element);
            else _content.Add(element);
        }

        /// <summary>The header tag: the type's, or ROUTER for a Choice the run resolves by itself.</summary>
        private string HeaderTagText()
            => NodeData is ChoiceNodeData choice && choice.IsRouter ? Tr.T("ROUTER") : TypeStyle?.Tag ?? string.Empty;

        // ── graphcore content ──────────────────────────────────────────────────

        private void AddUniversalRows(BaseNodeData data)
        {
            if (data == null) return;

            var entry = NodeContentText.DescribeAll(data.EntryConditions);
            if (!string.IsNullOrEmpty(entry)) AddRow(GraphIcon.Check, Tr.T("if"), entry, Tr.T("Entry conditions: checked when the runner arrives."));

            var signals = AwaitedSignals(data);
            if (signals.Count > 0)
            {
                AddRow(GraphIcon.Bolt, Tr.T("await"), NodeContentText.Truncate(string.Join(Tr.T(" or "), signals)),
                    Tr.T("The node waits for this signal before it moves on."));
                var resume = NodeContentText.DescribeAll(data.ResumeConditions);
                if (!string.IsNullOrEmpty(resume)) AddRow(GraphIcon.None, Tr.T("when"), resume, Tr.T("Resume conditions: re-checked on every raise."));
                if (data.ResumeIfSignalAlreadyRaised)
                    AddChip(Tr.T("already raised ok"), ChipGrey, Tr.T("Resumes at once if the signal was raised before the node was reached."));
            }
            else if (data.WaitDuration > 0f)
            {
                AddRow(GraphIcon.Clock, Tr.T("wait"), NodeContentText.Seconds(data.WaitDuration));
            }

            var enter = NodeContentText.DescribeAll(data.OnEnterActions);
            if (!string.IsNullOrEmpty(enter)) AddRow(GraphIcon.Play, Tr.T("enter"), enter, Tr.T("Actions run when the node is entered."));
            var exit = NodeContentText.DescribeAll(data.OnExitActions);
            if (!string.IsNullOrEmpty(exit)) AddRow(GraphIcon.External, Tr.T("exit"), exit, Tr.T("Actions run when the node is left."));

            if (data.IsCheckpoint) AddChip(Tr.T("CHECKPOINT"), ChipGrey, Tr.T("GoBackToCheckpoint and save snapshots can return here."));
        }

        private void AddSubGraphContent(SubGraphNodeData data)
        {
            var target = data.TargetGraph;
            if (target == null)
            {
                AddRow(GraphIcon.Layers, null, Tr.T("(no target graph)"));
                return;
            }
            AddRow(GraphIcon.Layers, null, target.name + "  ↗", Tr.T("Double-click to open it."));
            var kind = NodeContentText.Humanize(target.GetType().Name.Replace("Graph", string.Empty));
            int count = target.Nodes != null ? target.Nodes.Count : 0;
            AddRow(GraphIcon.None, null, (string.IsNullOrEmpty(kind) ? Tr.T("graph") : Tr.F("{0} graph", kind.ToLowerInvariant()))
                                          + " · " + count + (count == 1 ? " node" : " nodes"));
            if (data.InheritParentContext) AddChip(Tr.T("shares context"), ChipGrey, Tr.T("Runs on the parent graph's context."));
        }

        /// <summary>
        /// A conditional branch gets a small "if …" after its port label and is drawn greyed (it may not be
        /// offered). Ports are matched by <c>portName</c> == choice id.
        /// </summary>
        private void AnnotateChoiceBranches(ChoiceNodeData data)
        {
            if (data.Choices == null) return;
            foreach (var choice in data.Choices)
            {
                if (choice == null || choice.Condition == null || string.IsNullOrEmpty(choice.Id)) continue;
                foreach (var port in outputContainer.Query<Port>().ToList())
                {
                    if (port.portName != choice.Id) continue;
                    port.AddToClassList("fg-port--conditional");
                    var cond = new Label("if " + NodeContentText.Describe(choice.Condition)) { pickingMode = PickingMode.Ignore };
                    cond.AddToClassList("fg-port-condition");
                    cond.style.color = ConditionAmber;
                    // Right after the connector: an output port lays its children out right to left, so this
                    // reads "label  if …  ●".
                    port.Insert(Mathf.Min(1, port.childCount), cond);
                }
            }
        }

        private void AddEndContent(EndNodeData data)
        {
            if (data.EndReason == EndReason.Cancelled) AddChip(Tr.T("cancelled"), ConditionAmber);
            else if (data.EndReason == EndReason.Error) AddChip(Tr.T("error"), new Color32(0xe0, 0x5c, 0x5c, 0xff));
            if (!string.IsNullOrEmpty(data.OutcomeLabel)) AddChip(NodeContentText.Truncate(data.OutcomeLabel, 24), ChipGrey, Tr.T("Outcome label"));
        }
    }
}
