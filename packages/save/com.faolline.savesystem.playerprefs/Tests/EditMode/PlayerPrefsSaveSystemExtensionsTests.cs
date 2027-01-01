using NUnit.Framework;

namespace SaveSystem.SSPlayerPrefs.Tests
{
    [TestFixture]
    public class PlayerPrefsSaveSystemExtensionsTests
    {
        private class Payload
        {
            public int Value;
        }

        [Test]
        public void WithPlayerPrefs_RegistersPlayerPrefsSaveSystem()
        {
            var manager = new SaveManager<Payload>().WithPlayerPrefs();

            Assert.IsTrue(manager.IsSystemRegistered<PlayerPrefsSaveSystem<Payload>>());
        }

        [Test]
        public void WithPlayerPrefs_ReturnsSameManagerInstance_ForChaining()
        {
            var manager = new SaveManager<Payload>();

            var result = manager.WithPlayerPrefs();

            Assert.AreSame(manager, result);
        }
    }
}
