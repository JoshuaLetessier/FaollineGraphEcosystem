#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Whether Android's contrast level is raised (Android 14) or high contrast text is on (Android 16). Earlier
    /// versions offer no supported way to ask.
    /// </summary>
    internal static class AndroidContrast
    {
        public static bool Requested()
        {
            int version;
            using (var build = new AndroidJavaClass("android.os.Build$VERSION")) version = build.GetStatic<int>("SDK_INT");
            if (version < 34) return false;
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using (var mode = activity.Call<AndroidJavaObject>("getSystemService", "uimode"))
                if (mode.Call<float>("getContrast") > 0f) return true;
            if (version < 36) return false;
            using var accessibility = activity.Call<AndroidJavaObject>("getSystemService", "accessibility");
            return accessibility.Call<bool>("isHighContrastTextEnabled");
        }
    }
}
#endif
