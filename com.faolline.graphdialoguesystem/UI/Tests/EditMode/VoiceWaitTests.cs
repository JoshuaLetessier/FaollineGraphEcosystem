using NUnit.Framework;
using UnityEngine;
using Faolline.GraphDialogue.Reading;

namespace Faolline.GraphDialogue.UI.Tests
{
    public class VoiceWaitTests
    {
        private FakePlaybackSource _source;
        private GameObject _go;
        private AudioSource _audio;
        private AudioClip _clip;
        private bool _playing;
        private float _start;

        [SetUp]
        public void SetUp()
        {
            DialogueReadingSettings.Current.ResetToDefaults();
            _source = new FakePlaybackSource();
            _go = new GameObject("voice");
            _audio = _go.AddComponent<AudioSource>();
            _clip = AudioClip.Create("v", 44100 * 6, 1, 44100, false); // 6 s
            _playing = true;
            _start = Time.time;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_clip);
        }

        private DialoguePlaybackController New()
        {
            var view = new RecordingDialogueView();
            var controller = new DialoguePlaybackController(_source, () => view, true, 2f, 0f, _audio);
            controller.VoicePlayingForTest = () => _playing;
            return controller;
        }

        [Test]
        public void LongVoice_HoldsTheLineUntilItEnds()
        {
            var controller = New();
            _source.Line(voice: _clip);

            controller.Tick(_start + 5f);
            Assert.AreEqual(0, _source.AdvanceCount);
            _playing = false;
            controller.Tick(_start + 6.1f);
            Assert.AreEqual(1, _source.AdvanceCount);
        }

        [Test]
        public void ShortVoice_TheReadingTimeApplies()
        {
            var controller = New();
            _source.Line(voice: _clip);
            _playing = false;

            controller.Tick(_start + 1.5f);
            Assert.AreEqual(0, _source.AdvanceCount);
            controller.Tick(_start + 2.1f);
            Assert.AreEqual(1, _source.AdvanceCount);
        }

        [Test]
        public void LoopingVoice_HoldsForOnePlayOnly()
        {
            _audio.loop = true;
            var controller = New();
            _source.Line(voice: _clip);

            controller.Tick(_start + 5.9f);
            Assert.AreEqual(0, _source.AdvanceCount);
            controller.Tick(_start + 6.1f);
            Assert.AreEqual(1, _source.AdvanceCount);
        }
    }
}
