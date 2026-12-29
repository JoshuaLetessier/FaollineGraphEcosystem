using UnityEditor;

namespace Faolline.Accessibility.Editor
{
    /// <summary>The minimum text sizes of Xbox Accessibility Guideline 101.</summary>
    public static class AuditScreens
    {
        /// <summary>The screen a build target is played on.</summary>
        public static AuditScreen For(BuildTarget target)
        {
            if (target == BuildTarget.Android || target == BuildTarget.iOS) return AuditScreen.Mobile;
            var name = target.ToString();
            return name.Contains("PS4") || name.Contains("PS5") || name.Contains("Xbox") || name.Contains("Switch")
                ? AuditScreen.Console
                : AuditScreen.Pc;
        }

        /// <summary>The smallest body height, in pixels of a 1080p screen. The DPI only counts on mobile.</summary>
        public static float Minimum(AuditScreen screen, float mobileDpi)
            => screen == AuditScreen.Console ? 26f : screen == AuditScreen.Pc ? 18f : 18f * mobileDpi / 100f;
    }
}
