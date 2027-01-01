using System;
using UnityEngine.Audio;

namespace Faolline.Accessibility
{
    /// <summary>The mixer group carrying the player's volume of one category.</summary>
    [Serializable]
    public sealed class VolumeMixerChannel
    {
        /// <summary>The category.</summary>
        public VolumeCategory category;
        /// <summary>Its group. The game must not set this group's volume: it is the player's.</summary>
        public AudioMixerGroup group;
        /// <summary>The name under which the group's volume is exposed.</summary>
        public string parameter;
    }
}
