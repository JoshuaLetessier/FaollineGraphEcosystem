using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Scripting.APIUpdating;

namespace Faolline.Graph.Tests
{
    /// <summary>
    /// A graph asset records the class, namespace and assembly of each node, edge and choice: every such type of this
    /// package moved in v2, so each must say where it came from, or a v1 graph loses it.
    /// </summary>
    public class MovedFromTests
    {
        [TestCase(typeof(BaseNodeData))]
        [TestCase(typeof(BaseEdgeData))]
        [TestCase(typeof(BaseChoice))]
        public void EveryTypeAGraphStores_SaysWhereItCameFrom(Type stored)
        {
            var types = TypeCache.GetTypesDerivedFrom(stored).Append(stored)
                .Where(t => !t.IsAbstract && t.Assembly == stored.Assembly).ToList();
            var missing = types.Where(t => !Attribute.IsDefined(t, typeof(MovedFromAttribute), false))
                .Select(t => t.Name).ToList();
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }
    }
}
