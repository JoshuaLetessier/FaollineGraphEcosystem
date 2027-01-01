using UnityEngine;

namespace Faolline.Save
{
    /// <summary>
    /// Thin logging gate used by the save backends instead of calling Debug.Log directly, so
    /// consumers can silence routine "saved/loaded/deleted" noise without touching the
    /// backends' source. Error-level logs always fire - they signal an actual failure
    /// (missing file, corrupted data, invalid key...) and shouldn't be silenceable.
    /// </summary>
    public static class SaveSystemLog
    {
        /// <summary>
        /// When false, <see cref="Info"/> calls are skipped. Defaults to true, matching prior
        /// behavior. Errors are unaffected by this flag.
        /// </summary>
        public static bool Verbose = true;

        public static void Info(string message)
        {
            if (Verbose)
            {
                Debug.Log(message);
            }
        }

        public static void Error(string message)
        {
            Debug.LogError(message);
        }
    }
}
