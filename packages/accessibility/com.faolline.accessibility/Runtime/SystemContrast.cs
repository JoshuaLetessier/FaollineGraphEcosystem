using System;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Whether the player's system asks for more contrast: a contrast theme on Windows, "Increase contrast" on iOS
    /// and macOS, high contrast text or a raised contrast level on Android, the browser's preference on the web.
    /// Unity does not give it. It is read when first asked and when the game gets the focus back.
    /// </summary>
    public static class SystemContrast
    {
        private static bool? _read;

        /// <summary>
        /// The game's own answer, which wins over the platform's: for consoles and other platforms the library
        /// cannot read. Set it at startup, from <c>BeforeSceneLoad</c> or later.
        /// </summary>
        public static Func<bool> Supplied { get; set; }

        /// <summary>What the system asks for. False when it cannot be read.</summary>
        public static bool Requested => Supplied?.Invoke() ?? (_read ?? (_read = Read())).Value;

        /// <summary>
        /// Reads again, and tells <see cref="ReadingSettings.Current"/> when the answer differs. Call it after what
        /// <see cref="Supplied"/> answers has changed.
        /// </summary>
        public static void Refresh()
        {
            var before = _read;
            _read = Read();
            if (Supplied != null || (before.HasValue && before != _read)) ReadingSettings.Current.SystemContrastChanged();
        }

        private static bool Read()
        {
            try
            {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
                return WindowsContrast.Requested();
#elif UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
                return MacContrast.Requested();
#elif UNITY_ANDROID && !UNITY_EDITOR
                return AndroidContrast.Requested();
#elif UNITY_IOS && !UNITY_EDITOR
                return IosContrast.Requested();
#elif UNITY_WEBGL && !UNITY_EDITOR
                return WebContrast.Requested();
#else
                return false;
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Accessibility] The system's contrast preference could not be read: {e.Message}");
                return false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Listen()
        {
            _read = null;
            Supplied = null;
            Application.focusChanged -= OnFocus;
            Application.focusChanged += OnFocus;
        }

        private static void OnFocus(bool focused)
        {
            if (focused) Refresh();
        }
    }
}
