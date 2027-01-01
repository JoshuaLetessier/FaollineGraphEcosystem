using System;
using Unity.Localization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace Faolline.Localization.BuiltIn
{
    /// <summary>
    /// What the editor remembers of a recording, on its cell of the voice table: where it stands, and the text it was
    /// recorded from. Not an editor type: the tables ship with the game, and a player could not load them without it.
    /// </summary>
    [Serializable]
    [MovedFrom(false, "Faolline.GraphLocalization.BuiltIn", "com.faolline.graphlocalization.Localization.BuiltIn", null)]
    [Metadata(AllowedTypes = MetadataType.ResourceEntry, MenuItem = "Voice Take", AllowMultiple = false)]
    public sealed class VoiceTakeMetadata : IMetadata
    {
        [SerializeField] private VoiceTakeState _state = VoiceTakeState.None;
        [SerializeField, TextArea] private string _recordedText;

        public VoiceTakeState State
        {
            get => _state;
            set => _state = value;
        }

        /// <summary>The line's text, in the recording's language, when it was recorded.</summary>
        public string RecordedText
        {
            get => _recordedText;
            set => _recordedText = value;
        }
    }
}
