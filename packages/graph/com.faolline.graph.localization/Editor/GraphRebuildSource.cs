using Faolline.GraphLocalization.Editor;
using UnityEditor;

namespace Faolline.Graph.Localization.Editor
{
    /// <summary>A localizable graph carries its flags inline, so saving a graph rebuilds the tables.</summary>
    internal static class GraphRebuildSource
    {
        [InitializeOnLoadMethod]
        private static void Register() => LocalizationAutoBuilder.RebuildWhenSaved(asset => asset is BaseGraph);
    }
}
