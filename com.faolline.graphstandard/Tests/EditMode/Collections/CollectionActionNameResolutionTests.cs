using NUnit.Framework;
using UnityEngine;
using Faolline.GraphCore;
using Faolline.GraphStandard;

// Deliberately OUTSIDE namespace Faolline.GraphStandard: this is a consumer file importing both namespaces (the
// normal case — GraphBuilder lives in GraphStandard, the actions in GraphCore). It only compiles if each simple
// name below resolves to exactly one type: before the back-compat subclasses moved to
// Faolline.GraphStandard.Legacy, all three were CS0104 ambiguities.
namespace ConsumerCompile.Tests
{
    public class CollectionActionNameResolutionTests
    {
        [Test]
        public void BothNamespacesImported_CollectionActionsResolveToGraphCore()
        {
            var add = ScriptableObject.CreateInstance<AddToCollectionAction>();
            var clear = ScriptableObject.CreateInstance<ClearCollectionAction>();
            var remove = ScriptableObject.CreateInstance<RemoveFromCollectionAction>();
            try
            {
                Assert.AreEqual(typeof(Faolline.GraphCore.AddToCollectionAction), add.GetType());
                Assert.AreEqual(typeof(Faolline.GraphCore.ClearCollectionAction), clear.GetType());
                Assert.AreEqual(typeof(Faolline.GraphCore.RemoveFromCollectionAction), remove.GetType());
            }
            finally
            {
                Object.DestroyImmediate(add);
                Object.DestroyImmediate(clear);
                Object.DestroyImmediate(remove);
            }
        }

        [TestCase("AddToCollectionAction")]
        [TestCase("ClearCollectionAction")]
        [TestCase("RemoveFromCollectionAction")]
        public void GraphStandard_NoLongerDuplicatesTheAction(string name)
        {
            var standard = typeof(Faolline.GraphStandard.CollectionContainsCondition).Assembly;
            Assert.IsNull(standard.GetType("Faolline.GraphStandard.Legacy." + name));
        }
    }
}
