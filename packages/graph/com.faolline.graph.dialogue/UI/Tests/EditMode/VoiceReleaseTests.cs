using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Faolline.Accessibility;

namespace Faolline.Graph.Dialogue.UI.Tests
{
    /// <summary>Real sound files: only a clip that has one can have its audio data unloaded.</summary>
    public class VoiceReleaseTests
    {
        private const string Folder = "Assets/__VoiceReleaseTests";
        private FakePlaybackSource _source;
        private GameObject _go;
        private AudioSource _audio;
        private AudioClip _a;
        private AudioClip _b;

        [OneTimeSetUp]
        public void CreateSounds()
        {
            AssetDatabase.CreateFolder("Assets", "__VoiceReleaseTests");
            Sound("a");
            Sound("b");
        }

        [OneTimeTearDown]
        public void DeleteSounds() => AssetDatabase.DeleteAsset(Folder);

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            VoiceUsage.Clear();
            _source = new FakePlaybackSource();
            _go = new GameObject("voice");
            _audio = _go.AddComponent<AudioSource>();
            _a = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "/a.wav");
            _b = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "/b.wav");
            _a.LoadAudioData();
            _b.LoadAudioData();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            VoiceUsage.Clear();
        }

        private static void Sound(string name)
        {
            var path = $"{Folder}/{name}.wav";
            const int samples = 4410;
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write("RIFF".ToCharArray()); w.Write(36 + samples * 2); w.Write("WAVEfmt ".ToCharArray());
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(44100); w.Write(88200);
                w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(samples * 2);
                for (int i = 0; i < samples; i++) w.Write((short)(i % 100 * 100));
            }
            AssetDatabase.ImportAsset(path);
        }

        private DialoguePlaybackController New(FakePlaybackSource source = null)
        {
            var view = new RecordingDialogueView();
            return new DialoguePlaybackController(source ?? _source, () => view, false, 2f, 0f, _audio);
        }

        private static bool Loaded(AudioClip clip) => clip.loadState == AudioDataLoadState.Loaded;

        [Test]
        public void VoicesStayLoaded_UntilTheDialogueEnds()
        {
            New();
            _source.Line(voice: _a);
            _source.Line(voice: _b);
            Assert.IsTrue(Loaded(_a));

            _source.End();

            Assert.IsFalse(Loaded(_a));
            Assert.IsFalse(Loaded(_b));
        }

        [Test]
        public void AStuckDialogue_ReleasesItsVoices()
        {
            New();
            _source.Line(voice: _a);
            _source.Stuck();
            Assert.IsFalse(Loaded(_a));
        }

        [Test]
        public void Teardown_ReleasesTheVoices()
        {
            var controller = New();
            _source.Line(voice: _a);
            controller.Teardown();
            Assert.IsFalse(Loaded(_a));
        }

        [Test]
        public void AVoiceAnotherDialogueHolds_StaysLoaded()
        {
            var other = new FakePlaybackSource();
            New();
            New(other);
            _source.Line(voice: _a);
            other.Line(voice: _a);

            _source.End();
            Assert.IsTrue(Loaded(_a));
            other.End();
            Assert.IsFalse(Loaded(_a));
        }

        [Test]
        public void AReleasedVoice_IsLoadedAgainToPlay()
        {
            New();
            _source.Line(voice: _a);
            _source.End();
            _source.Line(voice: _a);
            Assert.IsTrue(Loaded(_a));
        }

        [Test]
        public void ReleaseTurnedOff_KeepsTheVoices()
        {
            var controller = New();
            controller.ReleaseVoices = false;
            _source.Line(voice: _a);
            _source.End();
            controller.Teardown();
            Assert.IsTrue(Loaded(_a));
        }
    }
}
