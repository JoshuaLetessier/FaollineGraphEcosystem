using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Faolline.Save.Tests
{
    [TestFixture]
    public class LoadResultTests
    {
        private class Payload
        {
            public int Value;
        }

        [Test]
        public void TryGet_ReturnsTrueAndValue_WhenSystemPresent()
        {
            var data = new Dictionary<Type, Payload>
            {
                [typeof(FakeSaveSystemA<Payload>)] = new Payload { Value = 5 }
            };
            var result = new LoadResult<Payload>(data);

            bool found = result.TryGet<FakeSaveSystemA<Payload>>(out var value);

            Assert.IsTrue(found);
            Assert.AreEqual(5, value.Value);
        }

        [Test]
        public void TryGet_ReturnsFalse_WhenSystemAbsent()
        {
            var result = new LoadResult<Payload>(new Dictionary<Type, Payload>());

            bool found = result.TryGet<FakeSaveSystemA<Payload>>(out _);

            Assert.IsFalse(found);
        }

        [Test]
        public void Has_ReflectsPresenceOfSystem()
        {
            var data = new Dictionary<Type, Payload>
            {
                [typeof(FakeSaveSystemA<Payload>)] = new Payload()
            };
            var result = new LoadResult<Payload>(data);

            Assert.IsTrue(result.Has<FakeSaveSystemA<Payload>>());
            Assert.IsFalse(result.Has<FakeSaveSystemB<Payload>>());
        }
    }
}
