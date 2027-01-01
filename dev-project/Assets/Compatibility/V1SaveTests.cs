using System.Collections.Generic;
using System.IO;
using Faolline.GraphSave;
using Faolline.GraphSave.UnitySaveSystem;
using NUnit.Framework;
using SaveSystem.SSJson;
using SaveSystem.SSPlayerPrefs;
using UnityEngine;

namespace Faolline.Compatibility
{
    /// <summary>Saves written by v1, by each store, are read back with everything they hold.</summary>
    public sealed class V1SaveTests
    {
        private const string Slot = "v1compat";
        private const string PrefKey = "__v1compat_test__";

        private string _folder;

        private static string Saved(string name) => File.ReadAllText(Path.Combine(V1AssetTests.Data, "saves", name));

        private static void AssertSnapshot(GraphRunSnapshot loaded)
        {
            Assert.IsNotNull(loaded, "the save does not load");
            Assert.AreEqual(Saved("snapshot-expected.json").Replace("\r\n", "\n").TrimEnd(),
                JsonUtility.ToJson(loaded, true).Replace("\r\n", "\n"));
        }

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "v1compat") + "/";
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void AGraphSaveFile_IsRead()
        {
            const string subFolder = "__v1compat_test__";
            var folder = Path.Combine(Application.persistentDataPath, subFolder);
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, Slot + ".json"), Saved("graphsave.json"));
                AssertSnapshot(new JsonFileGraphSaveStore(subFolder).Load(Slot));
            }
            finally { Directory.Delete(folder, true); }
        }

        [Test]
        public void ASaveSystemJsonFile_IsRead_ThroughTheBridge()
        {
            File.WriteAllText(_folder + Slot + ".json", Saved("savesystem.json"));
            var store = new SaveSystemGraphStore(new JsonSaveSystem<GraphRunSnapshot>(saveDirectory: _folder));
            AssertSnapshot(store.Load(Slot));
        }

        [Test]
        public void APlayerPrefsSave_IsRead()
        {
            // Only this key is written and removed: never DeleteAll, which would wipe the project's preferences.
            PlayerPrefs.SetString(PrefKey, Saved("playerprefs.json"));
            try { AssertSnapshot(new PlayerPrefsSaveSystem<GraphRunSnapshot>().Load(PrefKey)); }
            finally { PlayerPrefs.DeleteKey(PrefKey); }
        }
    }
}
