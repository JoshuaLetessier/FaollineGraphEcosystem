using System.Collections.Generic;

namespace Faolline.Accessibility.Editor
{
    /// <summary>What one check found.</summary>
    public sealed class AuditGroup
    {
        /// <summary>The check.</summary>
        public IAccessibilityCheck Check { get; }

        /// <summary>What it found and nobody set aside.</summary>
        public List<AuditFinding> Findings { get; } = new List<AuditFinding>();

        /// <summary>How many of its findings are set aside.</summary>
        public int SetAside { get; internal set; }

        /// <summary>Why the check could not finish; null when it did.</summary>
        public string Error { get; internal set; }

        internal AuditGroup(IAccessibilityCheck check) => Check = check;
    }
}
