using System;
using UnityEditor;

namespace Faolline.Graph.Dialogue.Editor
{
    /// <summary>
    /// The language the dialogue editor shows texts and voices in: one for every view, kept between lines, dialogues and
    /// editor sessions.
    /// </summary>
    internal static class LineLanguage
    {
        private const string PrefKey = "Faolline.GraphDialogue.Editor.LineLanguage";

        public static event Action Changed;

        /// <summary>The chosen locale code, or empty: the source language.</summary>
        public static string Current
        {
            get => EditorPrefs.GetString(PrefKey, string.Empty);
            set
            {
                if (Current == (value ?? string.Empty)) return;
                EditorPrefs.SetString(PrefKey, value ?? string.Empty);
                Changed?.Invoke();
            }
        }
    }
}
