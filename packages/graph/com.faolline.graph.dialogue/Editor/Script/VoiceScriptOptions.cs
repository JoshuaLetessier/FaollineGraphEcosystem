namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>What to export.</summary>
    internal sealed class VoiceScriptOptions
    {
        public string Locale = string.Empty;
        /// <summary>One dialogue only; null for all of them.</summary>
        public DialogueGraph Dialogue;
        /// <summary>One character's id only ("" for lines without speaker); null for all.</summary>
        public string Speaker;
        /// <summary>Only the voiced lines still to record or to redo.</summary>
        public bool OnlyLeft;
    }
}
