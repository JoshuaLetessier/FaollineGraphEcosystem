using NUnit.Framework;

namespace Faolline.Save.Json.Tests
{
    [TestFixture]
    public class JsonSaveSystemExtensionsTests
    {
        private class Payload
        {
            public int Value;
        }

        [Test]
        public void WithJson_RegistersJsonSaveSystem()
        {
            var manager = new SaveManager<Payload>().WithJson();

            Assert.IsTrue(manager.IsSystemRegistered<JsonSaveSystem<Payload>>());
        }

        [Test]
        public void WithJson_ReturnsSameManagerInstance_ForChaining()
        {
            var manager = new SaveManager<Payload>();

            var result = manager.WithJson();

            Assert.AreSame(manager, result);
        }
    }
}
