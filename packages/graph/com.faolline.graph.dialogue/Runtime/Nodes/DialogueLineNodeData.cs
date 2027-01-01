using UnityEngine.Scripting.APIUpdating;
using System;
using UnityEngine;
using Faolline.Graph;

namespace Faolline.Graph.Dialogue
{
    /// <summary>
    /// A spoken line in a dialogue: one speaker says one localized line of text. Extends the generic
    /// <see cref="StatementNodeData"/> with a speaker reference, a localized text key, and an optional
    /// expression key. Entry conditions and enter/exit effects are inherited from
    /// <see cref="BaseNodeData"/> (inline reactivity — no condition/effect node types).
    /// </summary>
    [MovedFrom(false, "Faolline.GraphDialogue", "com.faolline.graphdialoguesystem.Runtime", null)]
    [Serializable]
    public class DialogueLineNodeData : StatementNodeData
    {
        /// <summary>Canonical type identifier for dialogue line nodes.</summary>
        public new const string NodeTypeId = "graphdialogue/line";

        [SerializeField, Tooltip("Logical speaker id matching a Speaker asset's SpeakerId. Not translated — used to look up the speaker at runtime.")]
        private string _speakerKey = string.Empty;
        [SerializeField, Tooltip("Speaker expression key selecting a visual expression (e.g. happy, angry). Defaults to neutral. Maps to a SpeakerExpression entry on the Speaker asset.")]
        private string _expressionKey = "neutral";

        // The line's localization key is NOT stored as a field — it is derived from this node's Id via
        // DialogueLocalizationKeys.ForLine(node), so it can never be mistyped or drift. The editable
        // Title (inherited from BaseNodeData) is the source text used to pre-fill the table entry.

        /// <summary>Logical speaker id (matches a <see cref="Speaker.SpeakerId"/>). Not translated.</summary>
        public string SpeakerKey
        {
            get => _speakerKey;
            set => _speakerKey = value ?? string.Empty;
        }

        /// <summary>Speaker expression key used to pick a visual expression. Defaults to "neutral".</summary>
        public string ExpressionKey
        {
            get => _expressionKey;
            set => _expressionKey = string.IsNullOrEmpty(value) ? "neutral" : value;
        }
    }
}
