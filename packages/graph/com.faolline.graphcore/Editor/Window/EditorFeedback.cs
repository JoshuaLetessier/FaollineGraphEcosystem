using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Faolline.GraphLogging;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Feedback for something the user just did in an editor window (an action refused, a hint), shown where they
    /// are looking — a notification over the window — instead of a console line. Also logged as Info (off by
    /// default) for traceability.
    /// </summary>
    public static class EditorFeedback
    {
        /// <summary>The last message shown (tests read it; also set when no window hosts the element).</summary>
        public static string LastMessage { get; private set; }

        /// <summary>
        /// Shows <paramref name="message"/> over the editor window that hosts <paramref name="source"/> (any element
        /// of it). Returns false when no window hosts it (a canvas built by a test).
        /// </summary>
        public static bool Notify(VisualElement source, string message, string category = "GraphCore.Editor")
        {
            LastMessage = message;
            Logging.Info(category, message);
            var window = HostWindow(source);
            if (window == null) return false;
            window.ShowNotification(new GUIContent(message), 2.5);
            return true;
        }

        /// <summary>The editor window whose UI contains <paramref name="element"/>, or null.</summary>
        public static EditorWindow HostWindow(VisualElement element)
        {
            if (element?.panel == null) return null;
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                var windowRoot = window.rootVisualElement;
                if (windowRoot != null && windowRoot.panel == element.panel && windowRoot.Contains(element))
                    return window;
            }
            return null;
        }
    }
}
