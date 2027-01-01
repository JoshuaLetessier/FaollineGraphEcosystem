using Faolline.Graph.Localization.Editor;
using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;
using UnityEngine;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>How the dialogue editor shows what a line lacks in a language: a sign, a colour and words.</summary>
    internal static class LineStatusStyle
    {
        public static string Sign(LocalizedLineStatus status) => status switch
        {
            LocalizedLineStatus.MissingText => "✎",
            LocalizedLineStatus.MissingVoice => "♪",
            LocalizedLineStatus.VoiceToRedo => "↻",
            _ => "✓"
        };

        public static Color Color(LocalizedLineStatus status) => status switch
        {
            LocalizedLineStatus.MissingText => new Color(0.93f, 0.45f, 0.4f),
            LocalizedLineStatus.MissingVoice => new Color(1f, 0.75f, 0.3f),
            LocalizedLineStatus.VoiceToRedo => new Color(1f, 0.75f, 0.3f),
            _ => new Color(0.45f, 0.8f, 0.45f)
        };

        public static string Describe(LocalizedLineStatus status) => status switch
        {
            LocalizedLineStatus.MissingText => "no text yet",
            LocalizedLineStatus.MissingVoice => "no voice yet",
            LocalizedLineStatus.VoiceToRedo => "voice to redo",
            _ => "complete"
        };

        public static string Describe(VoiceTakeState state) => state switch
        {
            VoiceTakeState.Provisional => "Provisional",
            VoiceTakeState.Final => "Final",
            VoiceTakeState.ToRedo => "To redo",
            _ => "Not set"
        };
    }
}
