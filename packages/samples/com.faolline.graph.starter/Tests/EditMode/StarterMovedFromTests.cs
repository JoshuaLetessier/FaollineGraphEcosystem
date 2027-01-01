using System;
using System.Linq;
using Faolline.Graph.Starter;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Scripting.APIUpdating;

namespace Faolline.Graph.Starter.Tests
{
    /// <summary>
    /// A graph asset records the class, namespace and assembly of each node and choice: those of this package moved in
    /// v2, so each must say where it came from, or a v1 graph loses it.
    /// </summary>
    public class StarterMovedFromTests
    {
        [TestCase(typeof(BaseNodeData))]
        [TestCase(typeof(BaseChoice))]
        public void EveryTypeAStarterGraphStores_SaysWhereItCameFrom(Type stored)
        {
            var types = TypeCache.GetTypesDerivedFrom(stored)
                .Where(t => !t.IsAbstract && t.Assembly == typeof(StarterStatementNodeData).Assembly).ToList();
            Assert.IsNotEmpty(types);
            var missing = types.Where(t => !Attribute.IsDefined(t, typeof(MovedFromAttribute), false))
                .Select(t => t.Name).ToList();
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }
    }
}
