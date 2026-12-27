using NUnit.Framework;
using UnityEngine;

namespace Faolline.Accessibility.Tests
{
    public class CaptionSourceTests
    {
        private GameObject _go;
        private AudioSource _audio;
        private CaptionSource _source;
        private AudioClip _clip;
        private CaptionCatalogue _catalogue;
        private bool _playing;
        private GameObject _ears;

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            _playing = false; // NUnit keeps the fixture between tests
            ReadingSettings.Current.SetCaptioned(CaptionCategory.Sound, true);
            _clip = AudioClip.Create("alarm", 8000, 1, 8000, false);
            _catalogue = ScriptableObject.CreateInstance<CaptionCatalogue>();
            var entry = new CaptionEntry { text = "Alarm", loop = CaptionLoop.Stay };
            entry.sounds.Add(_clip);
            _catalogue.entries.Add(entry);
            _go = new GameObject("alarm");
            _audio = _go.AddComponent<AudioSource>();
            _audio.clip = _clip;
            _audio.loop = true;
            _source = _go.AddComponent<CaptionSource>();
            _source.catalogue = _catalogue;
            _source.Captions = new Captions();
            _source.PlayingForTest = () => _playing;
        }

        [TearDown]
        public void TearDown()
        {
            ReadingSettings.Current.ResetToDefaults();
            Object.DestroyImmediate(_go);
            if (_ears != null) Object.DestroyImmediate(_ears);
            Object.DestroyImmediate(_catalogue);
            Object.DestroyImmediate(_clip);
        }

        [Test]
        public void ItSignalsTheStartAndTheEndOfItsSound()
        {
            _source.Check();
            Assert.AreEqual(0, _source.Captions.Shown.Count);

            _playing = true;
            _source.Check();
            _source.Captions.Advance(60f);
            _source.Check();
            Assert.AreEqual(1, _source.Captions.Shown.Count);

            _playing = false;
            _source.Check();
            _source.Captions.Advance(0.1f);
            Assert.AreEqual(0, _source.Captions.Shown.Count);
        }

        [Test]
        public void AMovingLoop_KeepsItsSideUpToDate()
        {
            _ears = new GameObject("ears");
            _source.Captions.Listener = _ears.transform;
            _audio.spatialBlend = 1f;
            _playing = true;
            _go.transform.position = new Vector3(-10f, 0f, 0f);
            _source.Check();
            Assert.AreEqual(CaptionDirection.Left, _source.Captions.Shown[0].Direction);

            _go.transform.position = new Vector3(10f, 0f, 0f);
            _source.Check();
            Assert.AreEqual(CaptionDirection.Right, _source.Captions.Shown[0].Direction);
        }

        [Test]
        public void Suspended_APausedSound_IsNotTakenForStopped()
        {
            _playing = true;
            _source.Check();
            ReadingSettings.Current.Suspended = true;
            _playing = false;
            _source.Check();
            ReadingSettings.Current.Suspended = false;
            _source.Captions.Advance(60f);
            Assert.AreEqual(1, _source.Captions.Shown.Count);
        }
    }
}
