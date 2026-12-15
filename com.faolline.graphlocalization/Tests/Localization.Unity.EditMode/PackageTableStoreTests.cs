using Faolline.GraphLocalization.Editor;
using Faolline.GraphLocalization.Tests;
using Faolline.GraphLocalization.Unity.Editor;
using UnityEditor;

namespace Faolline.GraphLocalization.Unity.Tests
{
    public class PackageTableStoreTests : TableStoreContract
    {
        internal override ITableStore CreateStore() => new PackageTableStore();
        protected override void DeleteCollection(string assetPath) => AssetDatabase.DeleteAsset(assetPath);
    }
}
