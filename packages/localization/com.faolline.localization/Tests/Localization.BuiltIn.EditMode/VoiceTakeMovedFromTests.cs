using System;
using Faolline.Localization.BuiltIn;
using NUnit.Framework;
using UnityEngine.Scripting.APIUpdating;

namespace Faolline.Localization.BuiltIn.Tests
{
    /// <summary>
    /// Unity's tables record the class, namespace and assembly of each entry's metadata: the takes of a v1 project are
    /// lost unless the type, moved in v2, says where it came from.
    /// </summary>
    public class VoiceTakeMovedFromTests
    {
        [Test]
        public void TheTakeATableStores_SaysWhereItCameFrom()
            => Assert.IsTrue(Attribute.IsDefined(typeof(VoiceTakeMetadata), typeof(MovedFromAttribute), false));
    }
}
