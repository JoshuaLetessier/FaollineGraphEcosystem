using Faolline.Accessibility;
using NUnit.Framework;
using UnityEngine;

namespace Faolline.Graph.Dialogue.UI.Tests
{
    /// <summary>The voices of a dialogue follow the speech volume.</summary>
    public class VoiceVolumeTests
    {
        private GameObject _go;
        private AudioSource _audio;

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            _go = new GameObject("voice");
            _audio = _go.AddComponent<AudioSource>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        private void Play() => _ = new DialoguePlaybackController(new FakePlaybackSource(), () => new RecordingDialogueView(),
            true, 2f, 0f, _audio);

        [Test]
        public void TheVoiceSource_FollowsSpeech()
        {
            Play();
            Play();

            var volumed = _go.GetComponents<VolumedSource>();
            Assert.AreEqual(1, volumed.Length);
            Assert.AreSame(_audio, volumed[0].Source);
            Assert.AreEqual(VolumeCategory.SpeechId, volumed[0].CategoryId);
        }

        [Test]
        public void AComponentWithoutCategory_GetsSpeech()
        {
            var bare = _go.AddComponent<VolumedSource>();

            Play();

            Assert.AreEqual(VolumeCategory.SpeechId, bare.CategoryId);
        }

        [Test]
        public void ACategoryTheGameChose_IsKept()
        {
            var mine = _go.AddComponent<VolumedSource>();
            mine.CategoryId = "mine";

            Play();

            Assert.AreEqual(1, _go.GetComponents<VolumedSource>().Length);
            Assert.AreEqual("mine", mine.CategoryId);
        }
    }
}
