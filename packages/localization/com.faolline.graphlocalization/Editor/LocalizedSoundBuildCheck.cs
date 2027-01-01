using UnityEngine;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Faolline.GraphLocalization.Editor
{
    /// <summary>Logs <see cref="LocalizedSoundLoading"/>'s warning before a build. Never blocks it.</summary>
    internal sealed class LocalizedSoundBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var warning = LocalizedSoundLoading.Warning();
            if (warning != null) Debug.LogWarning($"[GraphLocalization] {warning}");
        }
    }
}
