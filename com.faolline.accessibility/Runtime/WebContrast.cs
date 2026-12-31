#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace Faolline.Accessibility
{
    /// <summary>Whether the browser asks for more contrast.</summary>
    internal static class WebContrast
    {
        [DllImport("__Internal")]
        private static extern int FaollineAccessibilityPrefersContrast();

        public static bool Requested() => FaollineAccessibilityPrefersContrast() != 0;
    }
}
#endif
