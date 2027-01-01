using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Sound sources that need no <see cref="VolumedSource"/> because something gives them their volume.</summary>
    public interface IVolumeExclusion
    {
        /// <summary>Those sources, in the project being audited.</summary>
        IEnumerable<AudioSource> Excluded(AuditContext context);
    }
}
