using System;
using System.Linq;
using NUnit.Framework;

namespace Faolline.Save.Tests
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

        private static (SaveService service, SaveManager<SettingsPayload> settings, SaveManager<ProgressPayload> progress) BuildServiceWithTwoManagers()
        {
            var service = new SaveService();
            var settingsManager = new SaveManager<SettingsPayload>();
            var progressManager = new SaveManager<ProgressPayload>();
            settingsManager.Register(new FakeSaveSystemA<SettingsPayload>());
            progressManager.Register(new FakeSaveSystemA<ProgressPayload>());
            service.Register(settingsManager);
            service.Register(progressManager);
            return (service, settingsManager, progressManager);
        }

        [Test]
        public void DeleteSlot_DeletesFromEveryRegisteredManager()
        {
            var (service, settingsManager, progressManager) = BuildServiceWithTwoManagers();
            settingsManager.Save("slot1", new SettingsPayload());
            progressManager.Save("slot1", new ProgressPayload());

            service.DeleteSlot("slot1");

            Assert.IsFalse(settingsManager.Exists("slot1"));
            Assert.IsFalse(progressManager.Exists("slot1"));
        }

        [Test]
        public void SlotExists_TrueIfAnyRegisteredManagerHasIt()
        {
            var (service, _, progressManager) = BuildServiceWithTwoManagers();
            progressManager.Save("slot1", new ProgressPayload());

            Assert.IsTrue(service.SlotExists("slot1"));
            Assert.IsFalse(service.SlotExists("slot2"));
        }

        [Test]
        public void GetAllSlotKeys_ReturnsUnionAcrossRegisteredManagers()
        {
            var (service, settingsManager, progressManager) = BuildServiceWithTwoManagers();
            settingsManager.Save("shared", new SettingsPayload());
            settingsManager.Save("settingsOnly", new SettingsPayload());
            progressManager.Save("shared", new ProgressPayload());
            progressManager.Save("progressOnly", new ProgressPayload());

            var keys = service.GetAllSlotKeys().ToList();

            CollectionAssert.AreEquivalent(new[] { "shared", "settingsOnly", "progressOnly" }, keys);
        }
    }
}
