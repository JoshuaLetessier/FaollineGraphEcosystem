#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine.TestTools;

namespace Faolline.Graph.GameFlow.Addressables.Tests.PlayMode
{
    /// <summary>
    /// Creates the project's Addressables settings before Play mode is entered. Created from inside a test, they come
    /// too late for the first run of a project that has never used Addressables.
    /// </summary>
    internal sealed class AddressablesProjectSetup : IPrebuildSetup
    {
        public void Setup()
        {
            if (AddressableAssetSettingsDefaultObject.Settings != null) return;
            AddressableAssetSettingsDefaultObject.GetSettings(true);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
