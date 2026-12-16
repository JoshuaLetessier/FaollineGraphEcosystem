#if UNITY_EDITOR
using UnityEditor.PackageManager;

namespace Faolline.GraphGameFlow.Addressables.Tests.PlayMode
{
    /// <summary>The folder of this package's test scenes, whether it is installed as a package or sits under Assets.</summary>
    internal static class TestScenes
    {
        private const string Package = "com.faolline.graphgameflow.addressables";

        public static string Path(string sceneName)
        {
            var package = PackageInfo.FindForAssembly(typeof(TestScenes).Assembly);
            var root = package != null ? package.assetPath : "Assets/FaollineGraphEcosystem/" + Package;
            return $"{root}/Tests/PlayMode/Scenes/{sceneName}.unity";
        }
    }
}
#endif
