using System;
using System.Collections.Generic;
using System.Text;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Short, human text for what a node shows in its body: a condition, an action, a signal. A condition or
    /// action shows its own <c>ToString()</c> when its type overrides it (the way to give a custom condition a
    /// readable summary on the canvas), else the asset's name, else its type name made readable
    /// ("HasItemCondition" → "Has item").
    /// </summary>
    public static class NodeContentText
    {
        /// <summary>Longest text a row shows before it is cut with "…".</summary>
        public const int MaxLength = 48;

        /// <summary>The summary of <paramref name="item"/>; empty for null.</summary>
        public static string Describe(UnityEngine.Object item)
        {
            if (item == null) return string.Empty;
            var type = item.GetType();
            var toString = type.GetMethod("ToString", Type.EmptyTypes);
            if (toString != null && toString.DeclaringType != typeof(object)
                && toString.DeclaringType != typeof(UnityEngine.Object)
                && toString.DeclaringType != typeof(UnityEngine.ScriptableObject))
                return Truncate(item.ToString());
            if (!string.IsNullOrEmpty(item.name)) return Truncate(item.name);
            return Truncate(Humanize(type.Name));
        }

        /// <summary>The summaries of the non-null <paramref name="items"/>, joined with " · ".</summary>
        public static string DescribeAll<T>(IEnumerable<T> items) where T : UnityEngine.Object
        {
            if (items == null) return string.Empty;
            var parts = new List<string>();
            foreach (var item in items)
                if (item != null) parts.Add(Describe(item));
            return Truncate(string.Join(" · ", parts));
        }

        /// <summary>
        /// "HasItemCondition" → "Has item": drops a trailing Condition / Action / Node, splits the words and
        /// lower-cases all but the first.
        /// </summary>
        public static string Humanize(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) return string.Empty;
            foreach (var suffix in new[] { "Condition", "Action", "Node" })
                if (typeName.Length > suffix.Length && typeName.EndsWith(suffix, StringComparison.Ordinal))
                {
                    typeName = typeName.Substring(0, typeName.Length - suffix.Length);
                    break;
                }

            var sb = new StringBuilder(typeName.Length + 8);
            for (int i = 0; i < typeName.Length; i++)
            {
                char c = typeName[i];
                if (c == '_') { sb.Append(' '); continue; }
                bool wordStart = i > 0 && char.IsUpper(c)
                    && (char.IsLower(typeName[i - 1]) || (i + 1 < typeName.Length && char.IsLower(typeName[i + 1])));
                if (wordStart) sb.Append(' ');
                sb.Append(i == 0 ? char.ToUpperInvariant(c) : (wordStart && NextIsLower(typeName, i) ? char.ToLowerInvariant(c) : c));
            }
            return sb.ToString();
        }

        private static bool NextIsLower(string s, int i) => i + 1 < s.Length && char.IsLower(s[i + 1]);

        /// <summary>Cuts <paramref name="text"/> to <paramref name="max"/> characters with a trailing "…".</summary>
        public static string Truncate(string text, int max = MaxLength)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= max) return text ?? string.Empty;
            return text.Substring(0, Math.Max(1, max - 1)).TrimEnd() + "…";
        }

        /// <summary>"2 s", "1.5 s", "2 min 30 s".</summary>
        public static string Seconds(float seconds)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (seconds >= 60f)
            {
                int m = (int)(seconds / 60f);
                float s = seconds - m * 60f;
                return s > 0.05f ? m + " min " + s.ToString("0.#", inv) + " s" : m + " min";
            }
            return seconds.ToString("0.##", inv) + " s";
        }
    }
}
