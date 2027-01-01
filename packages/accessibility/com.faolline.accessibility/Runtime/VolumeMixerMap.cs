using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>Which mixer group carries each category. Categories left out keep working without a mixer.</summary>
    [CreateAssetMenu(menuName = "Faolline/Accessibility/Volume Mixer Map", fileName = "VolumeMixerMap")]
    public sealed class VolumeMixerMap : ScriptableObject
    {
        /// <summary>One entry per category carried by a mixer.</summary>
        public List<VolumeMixerChannel> channels = new List<VolumeMixerChannel>();
    }
}
