using System.IO;
using Faolline.GraphLocalization.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphLocalization.Tests
{
    public class LocalizedSoundLoadingTests
    {
        private const string Folder = "Assets/__SoundLoadingTests";

        [SetUp]
        public void CreateFolder() => AssetDatabase.CreateFolder("Assets", "__SoundLoadingTests");

        [TearDown]
        public void DeleteFolder() => AssetDatabase.DeleteAsset(Folder);

        // One second, mono, 16 bits: 1 MB is a little under twelve of them.
        private static AudioClip Sound(string name, bool preload, AudioClipLoadType type)
        {
            var path = $"{Folder}/{name}.wav";
            const int samples = 44100;
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write("RIFF".ToCharArray()); w.Write(36 + samples * 2); w.Write("WAVEfmt ".ToCharArray());
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(44100); w.Write(88200);
                w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(samples * 2);
                for (int i = 0; i < samples; i++) w.Write((short)(i % 100 * 100));
            }
            AssetDatabase.ImportAsset(path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = importer.defaultSampleSettings;
            settings.preloadAudioData = preload;
            settings.loadType = type;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        [Test]
        public void ChangingASoundsImport_IsSignalled()
        {
            var clip = Sound("a", true, AudioClipLoadType.DecompressOnLoad);
            int signals = 0;
            void Count() => signals++;
            LocalizedSoundLoading.Changed += Count;
            try
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                var settings = importer.defaultSampleSettings;
                settings.preloadAudioData = false;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            finally { LocalizedSoundLoading.Changed -= Count; }

            Assert.Greater(signals, 0);
        }

        [Test]
        public void PreloadedSounds_AreCountedWithTheirSize()
        {
            var message = LocalizedSoundLoading.Message(new[]
            {
                Sound("a", true, AudioClipLoadType.DecompressOnLoad),
                Sound("b", true, AudioClipLoadType.DecompressOnLoad),
                Sound("c", false, AudioClipLoadType.DecompressOnLoad)
            });

            StringAssert.StartsWith("2 localized sounds are loaded at launch", message);
            StringAssert.Contains("0.2 MB", message);
            StringAssert.Contains("Preload Audio Data", message);
            StringAssert.Contains("Addressables", message);
        }

        [Test]
        public void ThePreloadedSounds_AreNamed()
        {
            var loaded = Sound("a", true, AudioClipLoadType.DecompressOnLoad);
            var paths = LocalizedSoundLoading.PreloadedPaths(new[]
                { loaded, Sound("b", false, AudioClipLoadType.DecompressOnLoad) });
            CollectionAssert.AreEqual(new[] { AssetDatabase.GetAssetPath(loaded) }, paths);
        }

        [Test]
        public void SoundsKeptCompressed_AreCountedApart()
        {
            var message = LocalizedSoundLoading.Message(new[] { Sound("a", true, AudioClipLoadType.CompressedInMemory) });
            StringAssert.Contains("1 of them kept compressed", message);
        }

        [Test]
        public void StreamedOrNotPreloadedSounds_GiveNoWarning()
        {
            Assert.IsNull(LocalizedSoundLoading.Message(new[]
            {
                Sound("a", false, AudioClipLoadType.DecompressOnLoad),
                Sound("b", true, AudioClipLoadType.Streaming)
            }));
            Assert.IsNull(LocalizedSoundLoading.Message(new AudioClip[0]));
        }
    }
}
