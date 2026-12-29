using System;

namespace Faolline.Accessibility
{
    /// <summary>The volume the player chose for one category, as saved.</summary>
    [Serializable]
    public sealed class VolumeSetting
    {
        /// <summary>The category's id.</summary>
        public string id;
        /// <summary>0 to 1.</summary>
        public float volume = 1f;
    }
}
