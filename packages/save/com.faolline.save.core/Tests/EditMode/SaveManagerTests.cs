using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Faolline.Save.Tests
{
    [TestFixture]
    public class SaveManagerTests
    {
        private class Payload
        {
            public int Value;
        }

        [Test]
        public void Register_MakesSystemRegistered()
        {
            var manager = new SaveManager<Payload>();
            manager.Register(new FakeSaveSystemA<Payload>());

            Assert.IsTrue(manager.IsSystemRegistered<FakeSaveSystemA<Payload>>());
        }

        [Test]
        public void Unregister_RemovesSystem()
        {
            var manager = new SaveManager<Payload>();
            manager.Register(new FakeSaveSystemA<Payload>());

            manager.Unregister<FakeSaveSystemA<Payload>>();

            Assert.IsFalse(manager.IsSystemRegistered<FakeSaveSystemA<Payload>>());
        }

        [Test]
        public void Save_BroadcastsToAllRegisteredSystems()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);

            manager.Save("slot", new Payload { Value = 42 });

            Assert.AreEqual(42, a.Load("slot").Value);
            Assert.AreEqual(42, b.Load("slot").Value);
        }

        [Test]
        public void Load_ReturnsDataFromEverySystemThatHasTheKey()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            a.Save("slot", new Payload { Value = 1 });
            b.Save("slot", new Payload { Value = 2 });

            var result = manager.Load("slot");

            Assert.IsTrue(result.TryGet<FakeSaveSystemA<Payload>>(out var fromA));
            Assert.AreEqual(1, fromA.Value);
            Assert.IsTrue(result.TryGet<FakeSaveSystemB<Payload>>(out var fromB));
            Assert.AreEqual(2, fromB.Value);
        }

        [Test]
        public void Load_SkipsSystemsThatDoNotHaveTheKey()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            a.Save("slot", new Payload { Value = 1 });

            var result = manager.Load("slot");

            Assert.IsTrue(result.Has<FakeSaveSystemA<Payload>>());
            Assert.IsFalse(result.Has<FakeSaveSystemB<Payload>>());
        }

        [Test]
        public void LoadFrom_ReturnsDataFromSpecificSystem()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            manager.Register(a);
            a.Save("slot", new Payload { Value = 7 });

            var data = manager.LoadFrom<FakeSaveSystemA<Payload>>("slot");

            Assert.AreEqual(7, data.Value);
        }

        [Test]
        public void LoadFrom_UnregisteredSystem_ReturnsDefault()
        {
            var manager = new SaveManager<Payload>();

            var data = manager.LoadFrom<FakeSaveSystemA<Payload>>("slot");

            Assert.IsNull(data);
        }

        [Test]
        public void TryLoadFrom_ReturnsTrueAndDataWhenPresent()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            manager.Register(a);
            a.Save("slot", new Payload { Value = 9 });

            bool found = manager.TryLoadFrom<FakeSaveSystemA<Payload>>("slot", out var data);

            Assert.IsTrue(found);
            Assert.AreEqual(9, data.Value);
        }

        [Test]
        public void TryLoadFrom_ReturnsFalseWhenMissing()
        {
            var manager = new SaveManager<Payload>();
            manager.Register(new FakeSaveSystemA<Payload>());

            bool found = manager.TryLoadFrom<FakeSaveSystemA<Payload>>("slot", out var data);

            Assert.IsFalse(found);
            Assert.IsNull(data);
        }

        [Test]
        public void Exists_TrueIfAnyRegisteredSystemHasKey()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            b.Save("slot", new Payload());

            Assert.IsTrue(manager.Exists("slot"));
        }

        [Test]
        public void Exists_FalseWhenNoSystemHasKey()
        {
            var manager = new SaveManager<Payload>();
            manager.Register(new FakeSaveSystemA<Payload>());

            Assert.IsFalse(manager.Exists("slot"));
        }

        [Test]
        public void ExistsIn_TargetsSpecificSystemOnly()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            a.Save("slot", new Payload());

            Assert.IsTrue(manager.ExistsIn<FakeSaveSystemA<Payload>>("slot"));
            Assert.IsFalse(manager.ExistsIn<FakeSaveSystemB<Payload>>("slot"));
        }

        [Test]
        public void Delete_RemovesFromAllRegisteredSystems()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            manager.Save("slot", new Payload());

            manager.Delete("slot");

            Assert.IsFalse(a.Exists("slot"));
            Assert.IsFalse(b.Exists("slot"));
        }

        [Test]
        public void DeleteFrom_RemovesOnlyFromSpecificSystem()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            manager.Save("slot", new Payload());

            manager.DeleteFrom<FakeSaveSystemA<Payload>>("slot");

            Assert.IsFalse(a.Exists("slot"));
            Assert.IsTrue(b.Exists("slot"));
        }

        [Test]
        public void DeleteAll_ClearsEveryRegisteredSystem()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            manager.Save("slot1", new Payload());
            manager.Save("slot2", new Payload());

            manager.DeleteAll();

            Assert.IsEmpty(a.GetAllKeys());
            Assert.IsEmpty(b.GetAllKeys());
        }

        [Test]
        public void DeleteAllFrom_ClearsOnlySpecificSystem()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            manager.Save("slot", new Payload());

            manager.DeleteAllFrom<FakeSaveSystemA<Payload>>();

            Assert.IsEmpty(a.GetAllKeys());
            Assert.IsNotEmpty(b.GetAllKeys());
        }

        [Test]
        public void GetAllKeys_ReturnsUnionAcrossSystemsWithoutDuplicates()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            a.Save("shared", new Payload());
            a.Save("onlyA", new Payload());
            b.Save("shared", new Payload());
            b.Save("onlyB", new Payload());

            var keys = manager.GetAllKeys().ToList();

            CollectionAssert.AreEquivalent(new[] { "shared", "onlyA", "onlyB" }, keys);
        }

        [Test]
        public void GetAllKeysFrom_ReturnsKeysForThatSystemOnly()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            a.Save("onlyA", new Payload());
            b.Save("onlyB", new Payload());

            var keys = manager.GetAllKeysFrom<FakeSaveSystemA<Payload>>().ToList();

            CollectionAssert.AreEqual(new[] { "onlyA" }, keys);
        }

        [Test]
        public void GetAllKeysFrom_UnregisteredSystem_ReturnsEmpty()
        {
            var manager = new SaveManager<Payload>();

            var keys = manager.GetAllKeysFrom<FakeSaveSystemA<Payload>>();

            Assert.IsEmpty(keys);
        }

        [Test]
        public void GetRegisteredSystems_ReturnsRegisteredTypes()
        {
            var manager = new SaveManager<Payload>();
            manager.Register(new FakeSaveSystemA<Payload>());

            CollectionAssert.Contains(manager.GetRegisteredSystems().ToList(), typeof(FakeSaveSystemA<Payload>));
        }

        [Test]
        public async Task SaveAsync_BroadcastsToAllRegisteredSystems()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);

            await manager.SaveAsync("slot", new Payload { Value = 42 });

            Assert.AreEqual(42, a.Load("slot").Value);
            Assert.AreEqual(42, b.Load("slot").Value);
        }

        [Test]
        public async Task LoadAsync_ReturnsDataFromEverySystemThatHasTheKey()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            var b = new FakeSaveSystemB<Payload>();
            manager.Register(a);
            manager.Register(b);
            a.Save("slot", new Payload { Value = 1 });
            b.Save("slot", new Payload { Value = 2 });

            var result = await manager.LoadAsync("slot");

            Assert.IsTrue(result.TryGet<FakeSaveSystemA<Payload>>(out var fromA));
            Assert.AreEqual(1, fromA.Value);
            Assert.IsTrue(result.TryGet<FakeSaveSystemB<Payload>>(out var fromB));
            Assert.AreEqual(2, fromB.Value);
        }

        [Test]
        public async Task LoadFromAsync_ReturnsDataFromSpecificSystem()
        {
            var manager = new SaveManager<Payload>();
            var a = new FakeSaveSystemA<Payload>();
            manager.Register(a);
            a.Save("slot", new Payload { Value = 7 });

            var data = await manager.LoadFromAsync<FakeSaveSystemA<Payload>>("slot");

            Assert.AreEqual(7, data.Value);
        }

        [Test]
        public async Task LoadFromAsync_UnregisteredSystem_ReturnsDefault()
        {
            var manager = new SaveManager<Payload>();

            var data = await manager.LoadFromAsync<FakeSaveSystemA<Payload>>("slot");

            Assert.IsNull(data);
        }
    }
}
