using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using SaveSystem.SSPlayerPrefs;

namespace SaveSystem.SSPlayerPrefs.Tests
{
    [TestFixture]
    public class PlayerPrefsSaveSystemTests
    {
        private class Payload
        {
            public int Value;
            public string Text;
        }

        private PlayerPrefsSaveSystem<Payload> _system;
        private readonly List<string> _keysToCleanUp = new();

        [SetUp]
        public void SetUp()
        {
            _system = new PlayerPrefsSaveSystem<Payload>();
            _keysToCleanUp.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var key in _keysToCleanUp)
            {
                _system.Delete(key);
            }
        }

        private string TrackedKey(string suffix)
        {
            string key = $"unittest_pp_{suffix}_{Guid.NewGuid():N}";
            _keysToCleanUp.Add(key);
            return key;
        }

        [Test]
        public void Save_ThenLoad_RoundTripsData()
        {
            string key = TrackedKey("roundtrip");
            var payload = new Payload { Value = 42, Text = "hello" };

            _system.Save(key, payload);
            var loaded = _system.Load(key);

            Assert.AreEqual(payload.Value, loaded.Value);
            Assert.AreEqual(payload.Text, loaded.Text);
        }

        [Test]
        public void Exists_TrueAfterSave_FalseAfterDelete()
        {
            string key = TrackedKey("exists");
            _system.Save(key, new Payload());

            Assert.IsTrue(_system.Exists(key));

            _system.Delete(key);

            Assert.IsFalse(_system.Exists(key));
        }

        [Test]
        public void Load_MissingKey_LogsErrorAndReturnsDefault()
        {
            string key = TrackedKey("missing"); // never saved

            LogAssert.Expect(LogType.Error, new Regex("Aucune donnée trouvée.*"));
            var loaded = _system.Load(key);

            Assert.IsNull(loaded);
        }

        [Test]
        public void GetAllKeys_ListsSavedSlotsAndOmitsDeletedOnes()
        {
            string key1 = TrackedKey("list1");
            string key2 = TrackedKey("list2");
            _system.Save(key1, new Payload());
            _system.Save(key2, new Payload());

            var keys = _system.GetAllKeys().ToList();

            CollectionAssert.Contains(keys, key1);
            CollectionAssert.Contains(keys, key2);

            _system.Delete(key1);

            keys = _system.GetAllKeys().ToList();
            CollectionAssert.DoesNotContain(keys, key1);
            CollectionAssert.Contains(keys, key2);
        }

        [Test]
        public void GetAllKeys_DoesNotDuplicateEntryOnRepeatedSave()
        {
            string key = TrackedKey("repeat");

            _system.Save(key, new Payload { Value = 1 });
            _system.Save(key, new Payload { Value = 2 });

            int occurrences = _system.GetAllKeys().Count(k => k == key);

            Assert.AreEqual(1, occurrences);
        }

        [Test]
        public void DeleteAll_ClearsAllDataAndTheIndexItself()
        {
            string key = TrackedKey("deleteall");
            _system.Save(key, new Payload());

            _system.DeleteAll();

            Assert.IsFalse(_system.Exists(key));
            Assert.IsEmpty(_system.GetAllKeys());
        }

        [Test]
        public async Task SaveAsync_ThenLoadAsync_RoundTripsData()
        {
            string key = TrackedKey("async_roundtrip");
            var payload = new Payload { Value = 42, Text = "hello" };

            await _system.SaveAsync(key, payload);
            var loaded = await _system.LoadAsync(key);

            Assert.AreEqual(payload.Value, loaded.Value);
            Assert.AreEqual(payload.Text, loaded.Text);
        }
    }
}
