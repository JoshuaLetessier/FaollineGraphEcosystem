namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>What a reader meets just before a line.</summary>
    internal enum VoiceLeadInKind { Start, Line, Choice, SubDialogue }

    /// <summary>One of the things that lead to a line, for the actor to play from.</summary>
    internal sealed class VoiceLeadIn
    {
        public VoiceLeadIn(VoiceLeadInKind kind, string speakerId, string text)
        {
            Kind = kind;
            SpeakerId = speakerId ?? string.Empty;
            Text = text ?? string.Empty;
        }

        public VoiceLeadInKind Kind { get; }

        /// <summary>Who says it, for a line; empty otherwise.</summary>
        public string SpeakerId { get; }

        /// <summary>The line, the choice or the sub-dialogue's name; empty for the start.</summary>
        public string Text { get; }
    }
}
