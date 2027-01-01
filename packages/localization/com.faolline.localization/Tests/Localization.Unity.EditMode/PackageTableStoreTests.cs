using Faolline.Localization.Editor;
using Faolline.Localization.Tests;
using Faolline.Localization.Unity.Editor;
using UnityEditor;

namespace Faolline.Localization.Unity.Tests
{
    public class PackageTableStoreTests : TableStoreContract
    {
        internal override ITableStore CreateStore() => new PackageTableStore();
        protected override void DeleteCollection(string assetPath) => AssetDatabase.DeleteAsset(assetPath);
    }
}
