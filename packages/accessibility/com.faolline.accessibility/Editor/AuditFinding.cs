using UnityEditor;

namespace Faolline.Accessibility.Editor
{
    /// <summary>One thing missing, where it is and what to do.</summary>
    public sealed class AuditFinding
    {
        /// <summary>What is missing.</summary>
        public string Message { get; }

        // What the record keeps: it does not change with the language.
        internal string Label { get; private set; }

        /// <summary>What to do about it.</summary>
        public string Advice { get; }

        /// <summary>The asset concerned.</summary>
        public string AssetPath { get; }

        /// <summary>Which part of the asset: a path of objects or elements. Empty: the asset itself.</summary>
        public string Place { get; }

        // Set by the audit: the check, the asset's GUID and the place, so that moving the asset keeps it.
        internal string Key { get; set; }

        /// <summary>A finding in <paramref name="assetPath"/>.</summary>
        public AuditFinding(string assetPath, string message, string advice, string place = "")
        {
            AssetPath = assetPath;
            Message = message;
            Label = message;
            Advice = advice;
            Place = place ?? string.Empty;
        }

        /// <summary>A finding shown in the chosen language and saved in English.</summary>
        public AuditFinding(string assetPath, Phrase message, string advice, string place = "")
            : this(assetPath, message.Text, advice, place) => Label = message.English;

        internal string KeyFor(IAccessibilityCheck check)
            => $"{check.GetType().FullName}|{AssetDatabase.AssetPathToGUID(AssetPath)}|{Place}";
    }
}
