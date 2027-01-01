using Faolline.Localization.Editor;
using Faolline.Localization.Unity.Editor;
using UnityEditor;

namespace Faolline.Graph.Localization.Unity.Tests
{
    public class PackageLineTableTests : Faolline.Graph.Localization.Tests.LineTableContract
    {
        internal override ITableStore CreateStore() => new PackageTableStore();
        protected override void DeleteCollection(string assetPath) => AssetDatabase.DeleteAsset(assetPath);
    }
}
