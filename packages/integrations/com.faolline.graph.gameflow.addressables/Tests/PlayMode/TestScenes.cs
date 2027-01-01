#if UNITY_EDITOR
using UnityEditor.PackageManager;

namespace Faolline.Graph.GameFlow.Addressables.Tests.PlayMode
{
    /// <summary>The folder of this package's test scenes, wherever the Package Manager put it.</summary>
    internal static class TestScenes
    {
        public static string Path(string sceneName)
        {
            var root = PackageInfo.FindForAssembly(typeof(TestScenes).Assembly).assetPath;
            return $"{root}/Tests/PlayMode/Scenes/{sceneName}.unity";
        }
    }
}
#endif
