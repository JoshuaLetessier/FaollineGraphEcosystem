using System;
using System.Collections.Generic;
using UnityEditor;

namespace Faolline.Accessibility.Editor
{
    /// <summary>
    /// The language of the editor windows, a choice of each developer. English is what the code says, and the key of
    /// its French.
    /// </summary>
    public static class Tr
    {
        /// <summary>The EditorPrefs key of the choice, shared by the Faolline packages.</summary>
        public const string PreferenceKey = "Faolline.EditorLanguage";

        private static Dictionary<string, string> _french;

        /// <summary>Fixes the language whatever the preference, for tests; null to follow the preference.</summary>
        public static bool? Override { get; set; }

        /// <summary>Whether French is chosen.</summary>
        public static bool French
        {
            get => Override ?? EditorPrefs.GetString(PreferenceKey) == "fr";
            set => EditorPrefs.SetString(PreferenceKey, value ? "fr" : "en");
        }

        /// <summary><paramref name="english"/> in the chosen language; in English when it has no French.</summary>
        public static string T(string english)
            => english != null && French && Table.TryGetValue(english, out var french) ? french : english;

        /// <summary>A sentence with values: <paramref name="english"/> is a format, translated whole.</summary>
        public static string F(string english, params object[] args) => string.Format(T(english), args);

        /// <summary>The same sentence both in English, to be saved, and in the chosen language, to be shown.</summary>
        public static Phrase P(string english, params object[] args)
            => new Phrase(string.Format(english, args), F(english, args));

        /// <summary>Every French text provided.</summary>
        public static IReadOnlyDictionary<string, string> Table
        {
            get
            {
                if (_french != null) return _french;
                _french = new Dictionary<string, string>();
                foreach (var type in TypeCache.GetTypesDerivedFrom<IFrenchTexts>())
                {
                    if (type.IsAbstract) continue;
                    foreach (var pair in ((IFrenchTexts)Activator.CreateInstance(type, true)).French)
                        _french[pair.Key] = pair.Value;
                }
                return _french;
            }
        }
    }
}
