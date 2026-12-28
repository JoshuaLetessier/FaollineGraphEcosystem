using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Sounds that need no caption because something else tells them, such as recorded dialogue.</summary>
    public interface ICaptionExclusion
    {
        /// <summary>Those sounds, in the project being audited.</summary>
        IEnumerable<AudioClip> Excluded(AuditContext context);
    }
}
