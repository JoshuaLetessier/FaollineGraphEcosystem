using System;
using System.Linq;
using Faolline.Graph.Quest;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Scripting.APIUpdating;

namespace Faolline.Graph.Quest.Tests
{
    /// <summary>
    /// A graph asset records the class, namespace and assembly of each node: those of this package moved in v2, so each
    /// must say where it came from, or a v1 quest loses it.
    /// </summary>
    public class QuestMovedFromTests
    {
        [Test]
        public void EveryNodeAQuestStores_SaysWhereItCameFrom()
        {
            var missing = TypeCache.GetTypesDerivedFrom<BaseNodeData>()
                .Where(t => !t.IsAbstract && t.Assembly == typeof(ObjectiveNodeData).Assembly)
                .Where(t => !Attribute.IsDefined(t, typeof(MovedFromAttribute), false))
                .Select(t => t.Name).ToList();
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }
    }
}
