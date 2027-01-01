using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace Faolline.Accessibility.Editor
{
    /// <summary>Runs the checks and leaves out what was set aside.</summary>
    public static class Auditor
    {
        /// <summary>Every check of the project, by title.</summary>
        public static IReadOnlyList<IAccessibilityCheck> Checks()
            => Found<IAccessibilityCheck>().OrderBy(c => c.Title, StringComparer.Ordinal).ToList();

        /// <summary>One of each class implementing <typeparamref name="T"/>; nested ones are left out, so that test doubles stay out.</summary>
        public static IEnumerable<T> Found<T>()
        {
            foreach (var type in TypeCache.GetTypesDerivedFrom<T>())
                if (!type.IsAbstract && !type.IsNested && type.GetConstructor(Type.EmptyTypes) != null)
                    yield return (T)Activator.CreateInstance(type);
        }

        /// <summary>
        /// Runs <paramref name="checks"/>. <paramref name="cancelled"/> is told what comes next and answers whether to
        /// stop there.
        /// </summary>
        public static IReadOnlyList<AuditGroup> Run(AuditContext context, AuditRecord record,
            IReadOnlyList<IAccessibilityCheck> checks, Func<string, float, bool> cancelled = null)
        {
            context.Record = record;
            var groups = new List<AuditGroup>();
            for (int i = 0; i < checks.Count; i++)
            {
                if (cancelled != null && cancelled(checks[i].Title, (float)i / checks.Count)) break;
                var group = new AuditGroup(checks[i]);
                var found = new List<AuditFinding>();
                try { checks[i].Run(context, found); }
                catch (Exception e) { group.Error = Tr.F("This check stopped: {0}", e.Message); }
                foreach (var finding in found)
                {
                    finding.Key = finding.KeyFor(checks[i]);
                    if (record.IsSetAside(finding.Key)) group.SetAside++;
                    else group.Findings.Add(finding);
                }
                groups.Add(group);
            }
            return groups;
        }
    }
}
