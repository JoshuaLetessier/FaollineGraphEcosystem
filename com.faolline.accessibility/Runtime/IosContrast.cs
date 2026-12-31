#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace Faolline.Accessibility
{
    /// <summary>Whether iOS "Increase Contrast" is on.</summary>
    internal static class IosContrast
    {
        [DllImport("__Internal")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool UIAccessibilityDarkerSystemColorsEnabled();

        public static bool Requested() => UIAccessibilityDarkerSystemColorsEnabled();
    }
}
#endif
