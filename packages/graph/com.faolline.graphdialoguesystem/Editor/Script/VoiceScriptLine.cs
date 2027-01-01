using Faolline.Graph.Localization.Editor;
using System.Collections.Generic;
using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>One line as exported for voice actors, in one language.</summary>
    internal sealed class VoiceScriptLine
    {
        public string LineId = string.Empty;
        public string Dialogue = string.Empty;
        /// <summary>Empty when the line has no speaker.</summary>
        public string SpeakerId = string.Empty;
        /// <summary>Empty when the line has no text in the language.</summary>
        public string Text = string.Empty;
        public string SourceText = string.Empty;
        public bool Voiced;
        public LocalizedLineStatus Status;
        public VoiceTakeState Take;
        public string Note = string.Empty;
        /// <summary>The text the voice was recorded from, when it is no longer the line's one; empty otherwise.</summary>
        public string RecordedText = string.Empty;
        /// <summary>The name expected for the recording, without extension.</summary>
        public string FileName = string.Empty;
        public readonly List<VoiceLeadIn> LeadIns = new List<VoiceLeadIn>();

        public bool LeftToRecord => Voiced && Status != LocalizedLineStatus.Complete;
    }
}
