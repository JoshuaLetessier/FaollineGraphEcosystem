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

        [Test]
        public void LegacySubclasses_StillExist_ForOldAssets_AndAreObsolete()
        {
#pragma warning disable CS0618 // the point is to reach the obsolete back-compat types
            var legacy = new[]
            {
                (typeof(Faolline.GraphStandard.Legacy.AddToCollectionAction), typeof(Faolline.GraphCore.AddToCollectionAction)),
                (typeof(Faolline.GraphStandard.Legacy.ClearCollectionAction), typeof(Faolline.GraphCore.ClearCollectionAction)),
                (typeof(Faolline.GraphStandard.Legacy.RemoveFromCollectionAction), typeof(Faolline.GraphCore.RemoveFromCollectionAction)),
            };
#pragma warning restore CS0618
            foreach (var (old, canonical) in legacy)
            {
                Assert.IsTrue(canonical.IsAssignableFrom(old), $"{old.Name} still behaves as the GraphCore action");
                Assert.IsTrue(old.IsDefined(typeof(System.ObsoleteAttribute), false), $"{old.FullName} is [Obsolete]");
            }
        }
    }
}
