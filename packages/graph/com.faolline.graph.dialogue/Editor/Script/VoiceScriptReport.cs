using System.Collections.Generic;

namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>What an export wrote, and what the developer should know about it.</summary>
    internal sealed class VoiceScriptReport
    {
        public int Lines;
        public int Scripts;
        /// <summary>Lines exported that are not marked as voiced, so are in no script.</summary>
        public int Unvoiced;
        /// <summary>Lines whose file name needed the whole id to stay unique.</summary>
        public int LongNames;
        /// <summary>Scripts of this language already in the folder that this export did not write.</summary>
        public readonly List<string> OldScripts = new List<string>();
        /// <summary>Dialogues with no localization table yet: exported from their source texts.</summary>
        public readonly List<string> WithoutTable = new List<string>();
    }
}
