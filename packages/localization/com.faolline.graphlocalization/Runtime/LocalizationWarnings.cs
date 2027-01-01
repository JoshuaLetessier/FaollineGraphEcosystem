using System.Collections.Generic;
using UnityEngine;

namespace Faolline.GraphLocalization
{
    /// <summary>
    /// A warning printed once per key until the next domain reload or play session, for a cause that comes back every
    /// frame, evaluation or input and would otherwise flood the console.
    /// </summary>
    public static class LocalizationWarnings
    {
        private static readonly HashSet<string> Warned = new HashSet<string>();

        /// <summary>Prints <paramref name="message"/> unless <paramref name="key"/> already did. Returns true when it printed.</summary>
        public static bool Once(string key, string message, Object context = null)
        {
            if (!Warned.Add(key ?? message)) return false;
            Debug.LogWarning(message, context);
            return true;
        }

        /// <summary>Forgets which keys were printed: each warns again.</summary>
        public static void Reset() => Warned.Clear();

#if UNITY_EDITOR
        // Play mode with domain reload off keeps statics: warn again in each play session.
        [UnityEditor.InitializeOnEnterPlayMode]
        private static void OnEnterPlayMode() => Reset();
#endif
    }
}
