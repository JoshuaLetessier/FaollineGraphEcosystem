using System;
using NUnit.Framework;

namespace SaveSystem.Tests
{
    [TestFixture]
    public class SaveServiceTests
    {
        private class SettingsPayload
        {
            public int Value;
        }

        private class ProgressPayload
        {
            public int Value;
        }

        [Test]
        public void Register_ThenFor_ReturnsSameManager()
        {
            var service = new SaveService();
            var manager = new SaveManager<SettingsPayload>();

            service.Register(manager);

            Assert.AreSame(manager, service.For<SettingsPayload>());
        }

        [Test]
        public void For_UnregisteredType_Throws()
        {
            var service = new SaveService();

            Assert.Throws<InvalidOperationException>(() => service.For<SettingsPayload>());
        }

        [Test]
        public void TryFor_ReturnsFalseWhenUnregistered()
        {
            var service = new SaveService();

            bool found = service.TryFor<SettingsPayload>(out var manager);

            Assert.IsFalse(found);
            Assert.IsNull(manager);
        }

        [Test]
        public void TryFor_ReturnsTrueAndManagerWhenRegistered()
        {
            var service = new SaveService();
            var manager = new SaveManager<SettingsPayload>();
            service.Register(manager);

            bool found = service.TryFor<SettingsPayload>(out var foundManager);

            Assert.IsTrue(found);
            Assert.AreSame(manager, foundManager);
        }

        [Test]
        public void IsRegistered_ReflectsRegistrationState()
        {
            var service = new SaveService();
            Assert.IsFalse(service.IsRegistered<SettingsPayload>());

            service.Register(new SaveManager<SettingsPayload>());
            Assert.IsTrue(service.IsRegistered<SettingsPayload>());
        }

        [Test]
        public void Unregister_RemovesManager()
        {
            var service = new SaveService();
            service.Register(new SaveManager<SettingsPayload>());

            service.Unregister<SettingsPayload>();

            Assert.IsFalse(service.IsRegistered<SettingsPayload>());
        }

        [Test]
        public void DifferentTypes_AreIndependentlyRegistered()
        {
            var service = new SaveService();
            var settingsManager = new SaveManager<SettingsPayload>();
            var progressManager = new SaveManager<ProgressPayload>();

            service.Register(settingsManager);
            service.Register(progressManager);

            Assert.AreSame(settingsManager, service.For<SettingsPayload>());
            Assert.AreSame(progressManager, service.For<ProgressPayload>());
        }
    }
}
