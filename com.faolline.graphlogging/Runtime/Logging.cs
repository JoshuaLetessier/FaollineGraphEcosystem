using System.Collections.Generic;
using UnityEngine;

namespace Faolline.GraphLogging
{
    /// <summary>
    /// Shared logging facade for the whole ecosystem: any package logs under its own category
    /// (<c>"&lt;Lib&gt;.Runtime"</c>, <c>"&lt;Lib&gt;.Editor"</c>, or a functional area like
    /// <c>"GraphLocalization.AutoBuild"</c>) instead of calling <c>Debug.Log</c> directly, and the user tunes the
    /// noise per lib from <c>Faolline ▸ Diagnostics ▸ Log Settings</c> without touching lib source.
    /// <list type="bullet">
    /// <item><see cref="Info"/> — diagnostic chatter. <b>Off by default</b> (no settings asset, a new group): turn a
    /// lib's Info on in the settings when you need it.</item>
    /// <item><see cref="Report"/> — the result of something the user asked for (a Validate button, a menu command,
    /// a Log action placed in a graph): always printed.</item>
    /// <item><see cref="Warning"/> — something probably wrong; on by default, can be silenced per lib.
    /// <see cref="WarningOnce"/> prints a given warning once per session (a condition evaluated every frame).</item>
    /// <item><see cref="Error"/> — never gated: a real problem must always be visible.</item>
    /// </list>
    /// Every message is prefixed with its lib, <c>[GraphCore] …</c> (the category's group), unless it already starts
    /// with it: callers write the message only.
    /// The optional <paramref name="context"/> mirrors <c>Debug.Log(message, context)</c> — pass a
    /// <c>UnityEngine.Object</c> (typically <c>this</c>) to keep click-to-ping working in the console.
    /// </summary>
    public static class Logging
    {
        /// <summary>Diagnostic chatter: printed only when the category's Info is enabled (off by default).</summary>
        public static void Info(string category, string message, Object context = null)
        {
            var settings = GraphLoggingSettingsLoader.Load();
#if UNITY_EDITOR
            settings?.EnsureCategoryKnown(category);
#endif
            if (settings != null && settings.IsInfoEnabled(category))
                Debug.Log(Format(category, message), context);
        }

        /// <summary>
        /// The result of something the user explicitly asked for — a Validate button, a menu command, a Log action
        /// in a graph: always printed (as an Info line).
        /// </summary>
        public static void Report(string category, string message, Object context = null)
        {
#if UNITY_EDITOR
            GraphLoggingSettingsLoader.Load()?.EnsureCategoryKnown(category);
#endif
            Debug.Log(Format(category, message), context);
        }

        /// <summary>Something probably wrong: printed unless the category's Warning is turned off.</summary>
        public static void Warning(string category, string message, Object context = null)
        {
            var settings = GraphLoggingSettingsLoader.Load();
#if UNITY_EDITOR
            settings?.EnsureCategoryKnown(category);
#endif
            if (settings == null || settings.IsWarningEnabled(category))
                Debug.LogWarning(Format(category, message), context);
        }

        private static readonly HashSet<string> WarnedOnce = new HashSet<string>();

        /// <summary>
        /// A <see cref="Warning"/> printed once per <paramref name="key"/> until the next domain reload / play
        /// session — for checks that run every frame or every evaluation (a condition on a missing variable, a
        /// missing localization key) and would otherwise flood the console. Returns true when it printed.
        /// </summary>
        public static bool WarningOnce(string category, string key, string message, Object context = null)
        {
            if (!WarnedOnce.Add(category + "\n" + (key ?? message))) return false;
            Warning(category, message, context);
            return true;
        }

        /// <summary>Forgets which <see cref="WarningOnce"/> keys were printed (each warns again). Tests use it.</summary>
        public static void ResetWarningsOnce() => WarnedOnce.Clear();

        /// <summary>A real problem: always printed.</summary>
        public static void Error(string category, string message, Object context = null)
        {
#if UNITY_EDITOR
            GraphLoggingSettingsLoader.Load()?.EnsureCategoryKnown(category);
#endif
            Debug.LogError(Format(category, message), context);
        }

        /// <summary>
        /// <c>[Group] message</c>: the category's group (its part before the first '.') as a prefix, unless the
        /// message already starts with it (messages from code that cannot depend on this package carry their own).
        /// </summary>
        public static string Format(string category, string message)
        {
            message ??= string.Empty;
            var group = GraphLoggingSettings.GroupPrefixOf(category);
            if (string.IsNullOrEmpty(group)) return message;
            var prefix = "[" + group + "]";
            return message.StartsWith(prefix) ? message : prefix + " " + message;
        }

#if UNITY_EDITOR
        // Play mode with domain reload off keeps statics: warn again in each play session.
        [UnityEditor.InitializeOnEnterPlayMode]
        private static void OnEnterPlayMode() => WarnedOnce.Clear();
#endif
    }
}
