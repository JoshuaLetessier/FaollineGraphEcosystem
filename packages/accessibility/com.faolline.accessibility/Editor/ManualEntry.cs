using System;

namespace Faolline.Accessibility.Editor
{
    /// <summary>The saved state of one manual check.</summary>
    [Serializable]
    internal sealed class ManualEntry
    {
        public string id;
        public bool done;
        public string note;
    }
}
