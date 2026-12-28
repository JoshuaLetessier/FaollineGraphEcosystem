using System.Collections.Generic;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// One thing the audit looks for. Any non-nested class implementing this, with a parameterless constructor, is
    /// found and run: a library or a game adds its own without changing this one.
    /// </summary>
    public interface IAccessibilityCheck
    {
        /// <summary>What is looked for, as the group is titled.</summary>
        string Title { get; }

        /// <summary>The published recommendation that asks for it.</summary>
        string Guideline { get; }

        /// <summary>Who is hindered when it is missing.</summary>
        string Hinders { get; }

        /// <summary>Adds what is missing to <paramref name="findings"/>. Must not change any asset.</summary>
        void Run(AuditContext context, List<AuditFinding> findings);
    }
}
