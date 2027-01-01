using Faolline.GraphLocalization.Editor;
using Faolline.GraphLocalization.Unity.Editor;
using UnityEditor;

namespace Faolline.Graph.Localization.Unity.Tests
{
    public class PackageLineTableTests : Faolline.Graph.Localization.Tests.LineTableContract
    {
        internal override ITableStore CreateStore() => new PackageTableStore();
        protected override void DeleteCollection(string assetPath) => AssetDatabase.DeleteAsset(assetPath);
    }
}
