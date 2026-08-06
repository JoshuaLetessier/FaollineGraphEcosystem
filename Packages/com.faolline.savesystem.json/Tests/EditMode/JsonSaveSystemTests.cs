using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using SaveSystem.SSJson;

namespace SaveSystem.SSJson.Tests
{
    [TestFixture]
    public class JsonSaveSystemTests
    {
        private class Payload
        {
            public int Value;
            public string Text;
        }

        private JsonSaveSystem<Payload> _system;
        private readonly List<string> _keysToCleanUp = new();

        private static string SaveDirectory => Path.Combine(Application.persistentDataPath, "Saves");

        [SetUp]
        public void SetUp()
        {
            _system = new JsonSaveSystem<Payload>();
            _keysToCleanUp.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            foreach (var key in _keysToCleanUp)
            {
                _system.Delete(key);
            }
        }

        private string TrackedKey(string suffix)
        {
            string key = $"unittest_json_{suffix}_{Guid.NewGuid():N}";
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
        public void Load_MissingKey_ReturnsDefault()
        {
            string key = TrackedKey("missing"); // never saved

            LogAssert.Expect(LogType.Error, new Regex("Fichier introuvable.*"));
            var loaded = _system.Load(key);

            Assert.IsNull(loaded);
        }

        [Test]
        public void Load_TamperedChecksum_ReturnsDefaultAndDoesNotThrow()
        {
            string key = TrackedKey("tampered");
            _system.Save(key, new Payload { Value = 1 });

            string path = Path.Combine(SaveDirectory, $"{key}.json");
            string content = File.ReadAllText(path);
            File.WriteAllText(path, content.Replace("\"Value\": 1", "\"Value\": 999"));

            LogAssert.Expect(LogType.Error, new Regex("Données corrompues.*"));

            Payload loaded = null;
            Assert.DoesNotThrow(() => loaded = _system.Load(key));
            Assert.IsNull(loaded);
        }

        [TestCase("../evil")]
        [TestCase("..\\evil")]
        [TestCase("a/b")]
        [TestCase("")]
        public void Save_RejectsInvalidKeys_WithoutWritingOutsideSaveDirectory(string invalidKey)
        {
            LogAssert.ignoreFailingMessages = true;

            Assert.DoesNotThrow(() => _system.Save(invalidKey, new Payload()));
            Assert.IsFalse(_system.Exists(invalidKey));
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
        public void DeleteAll_OnlyRemovesJsonFiles_AndPreservesOtherContent()
        {
            Directory.CreateDirectory(SaveDirectory);

            // DeleteAll() is indiscriminate about *.json files: back up every file that
            // already exists so real dev saves survive this test regardless of order.
            var backups = Directory.GetFiles(SaveDirectory)
                .ToDictionary(f => f, File.ReadAllBytes);

            string nonJsonPath = Path.Combine(SaveDirectory, "unittest_keepme.txt");
            File.WriteAllText(nonJsonPath, "should survive DeleteAll");

            try
            {
                string key = TrackedKey("deleteall");
                _system.Save(key, new Payload());

                _system.DeleteAll();

                Assert.IsFalse(_system.Exists(key));
                Assert.IsTrue(File.Exists(nonJsonPath), "DeleteAll should not remove non-.json files");
            }
            finally
            {
                File.Delete(nonJsonPath);
                foreach (var kvp in backups)
                {
                    File.WriteAllBytes(kvp.Key, kvp.Value);
                }
            }
        }
    }
}
