using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Newtonsoft.Json;
using Faolline.Save.Json;

namespace Faolline.Save.Json.Tests
{
    [TestFixture]
    public class JsonSaveSystemTests
    {
        private class Payload
        {
            public int Value;
            public string Text;
        }

        // Stand-in for what Payload used to look like before a hypothetical schema change,
        // used to exercise version migration.
        private class PayloadV1
        {
            public int OldValue;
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

        [Test]
        public void CustomSaveDirectory_WritesAndReadsFilesThere()
        {
            string customDir = Path.Combine(Path.GetTempPath(), "unittest_savesystem_" + Guid.NewGuid().ToString("N"));

            try
            {
                var system = new JsonSaveSystem<Payload>(saveDirectory: customDir);

                system.Save("roundtrip", new Payload { Value = 5, Text = "custom" });

                Assert.IsTrue(File.Exists(Path.Combine(customDir, "roundtrip.json")));

                var loaded = system.Load("roundtrip");
                Assert.AreEqual(5, loaded.Value);
                Assert.AreEqual("custom", loaded.Text);

                // The default directory must stay untouched.
                Assert.IsFalse(File.Exists(Path.Combine(SaveDirectory, "roundtrip.json")));
            }
            finally
            {
                if (Directory.Exists(customDir))
                {
                    Directory.Delete(customDir, recursive: true);
                }
            }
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

        [Test]
        public void Load_OlderVersionWithRegisteredMigration_MigratesToCurrentVersion()
        {
            string key = TrackedKey("migration");

            var v1System = new JsonSaveSystem<PayloadV1>(currentVersion: 1);
            v1System.Save(key, new PayloadV1 { OldValue = 7, Text = "legacy" });

            var v2System = new JsonSaveSystem<Payload>(currentVersion: 2);
            v2System.RegisterMigration(1, data =>
            {
                data["Value"] = data["OldValue"];
                data.Remove("OldValue");
                return data;
            });

            var loaded = v2System.Load(key);

            Assert.AreEqual(7, loaded.Value);
            Assert.AreEqual("legacy", loaded.Text);
        }

        [Test]
        public void Load_OlderVersionWithoutRegisteredMigration_LogsErrorAndReturnsDefault()
        {
            string key = TrackedKey("nomigration");

            var v1System = new JsonSaveSystem<Payload>(currentVersion: 1);
            v1System.Save(key, new Payload { Value = 1, Text = "v1" });

            var v2System = new JsonSaveSystem<Payload>(currentVersion: 2); // no migration registered

            LogAssert.Expect(LogType.Error, new Regex("Aucune migration enregistrée.*"));
            var loaded = v2System.Load(key);

            Assert.IsNull(loaded);
        }

        [Test]
        public void Load_PreVersioningFileWithDefaultLegacyVersion_LoadsAsIsWithoutMigration()
        {
            string key = TrackedKey("legacy_passthrough");
            string path = Path.Combine(SaveDirectory, $"{key}.json");

            // Reproduces the file format written before versioning existed: plain T JSON,
            // no {__version__, __data__} envelope, just the pre-existing checksum footer.
            string legacyJson = JsonConvert.SerializeObject(new Payload { Value = 3, Text = "old" }, Formatting.Indented);
            File.WriteAllText(path, $"{legacyJson}\n---CHECKSUM---\n{ComputeHash(legacyJson)}");

            // Default legacyVersion == currentVersion: pre-versioning files load as-is.
            var loaded = _system.Load(key);

            Assert.AreEqual(3, loaded.Value);
            Assert.AreEqual("old", loaded.Text);
        }

        [Test]
        public void Save_WithMetadata_ThenGetMetadata_ReturnsIt()
        {
            string key = TrackedKey("metadata");
            var metadata = new SaveMetadata { SlotName = "Slot A", PlaytimeSeconds = 123.5 };

            _system.Save(key, new Payload { Value = 1 }, metadata);
            var read = _system.GetMetadata(key);

            Assert.IsNotNull(read);
            Assert.AreEqual("Slot A", read.SlotName);
            Assert.AreEqual(123.5, read.PlaytimeSeconds);
            Assert.AreEqual(metadata.SavedAtUtc, read.SavedAtUtc);
        }

        [Test]
        public void Save_WithoutMetadata_GetMetadata_ReturnsNull()
        {
            string key = TrackedKey("no_metadata");
            _system.Save(key, new Payload { Value = 1 }); // 2-arg overload: no metadata

            Assert.IsNull(_system.GetMetadata(key));
        }

        [Test]
        public void GetMetadata_MissingKey_ReturnsNull()
        {
            string key = TrackedKey("missing_metadata"); // never saved

            Assert.IsNull(_system.GetMetadata(key));
        }

        [Test]
        public void Save_WithScreenshot_ThenGetScreenshot_ReturnsSameBytes()
        {
            string key = TrackedKey("screenshot");
            byte[] fakePng = { 1, 2, 3, 4, 5 };

            _system.Save(key, new Payload { Value = 1 }, metadata: null, screenshotPng: fakePng);
            var read = _system.GetScreenshot(key);

            CollectionAssert.AreEqual(fakePng, read);
        }

        [Test]
        public void GetScreenshot_NoScreenshotSaved_ReturnsNull()
        {
            string key = TrackedKey("no_screenshot");
            _system.Save(key, new Payload { Value = 1 });

            Assert.IsNull(_system.GetScreenshot(key));
        }

        [Test]
        public void Delete_AlsoRemovesScreenshotSidecar()
        {
            string key = TrackedKey("delete_screenshot");
            _system.Save(key, new Payload { Value = 1 }, metadata: null, screenshotPng: new byte[] { 9, 9 });

            string screenshotPath = Path.Combine(SaveDirectory, $"{key}.png");
            Assert.IsTrue(File.Exists(screenshotPath));

            _system.Delete(key);

            Assert.IsFalse(File.Exists(screenshotPath));
        }

        [Test]
        public void GetAllKeysWithMetadata_PairsEachKeyWithItsMetadata()
        {
            string keyWithMetadata = TrackedKey("with_meta");
            string keyWithoutMetadata = TrackedKey("without_meta");

            _system.Save(keyWithMetadata, new Payload(), new SaveMetadata { SlotName = "Has metadata" });
            _system.Save(keyWithoutMetadata, new Payload());

            var pairs = _system.GetAllKeysWithMetadata().ToList();

            var withMeta = pairs.Single(p => p.Key == keyWithMetadata);
            Assert.IsNotNull(withMeta.Metadata);
            Assert.AreEqual("Has metadata", withMeta.Metadata.SlotName);

            var withoutMeta = pairs.Single(p => p.Key == keyWithoutMetadata);
            Assert.IsNull(withoutMeta.Metadata);
        }

        private static string ComputeHash(string data)
        {
            using var sha256 = SHA256.Create();
            byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
            return Convert.ToBase64String(hashBytes);
        }
    }
}
