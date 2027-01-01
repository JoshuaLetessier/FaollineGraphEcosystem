using Faolline.GraphLocalization.Editor;
using Faolline.Graph.Localization.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Faolline.Graph.Localization.Tests
{
    /// <summary>What ties graphs to the localization tools, which know nothing about graphs.</summary>
    public class GraphLinksTests
    {
        [Test]
        public void SavingAGraph_RebuildsTheTables_ButNotAnyOtherAsset()
        {
            var graph = ScriptableObject.CreateInstance<LocalizedTestGraph>();
            var other = ScriptableObject.CreateInstance<ScriptableObject>();
            try
            {
                Assert.IsTrue(LocalizationAutoBuilder.IsRebuildSource(graph));
                Assert.IsFalse(LocalizationAutoBuilder.IsRebuildSource(other));
            }
            finally
            {
                Object.DestroyImmediate(graph);
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void ABuild_TellsTheLineTablesToRefresh()
        {
            bool told = false;
            void OnChanged(BaseGraph graph) => told |= graph == null;
            LocalizedLineTable.Changed += OnChanged;
            try { LocalizationBuilderCore.NotifyTablesBuilt(); }
            finally { LocalizedLineTable.Changed -= OnChanged; }
            Assert.IsTrue(told);
        }
    }
}
