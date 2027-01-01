using NUnit.Framework;
using UnityEngine;

namespace Faolline.Accessibility.Tests
{
    public class VolumeTests
    {
        private ReadingSettings _settings;
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            _settings = ReadingSettings.Current;
            _go = new GameObject("sound");
        }

        [TearDown]
        public void TearDown()
        {
            ReadingSettings.Current.ResetToDefaults();
            Object.DestroyImmediate(_go);
        }

        private (VolumedSource volumed, AudioSource source) Sound(string category, float authored)
        {
            var source = _go.AddComponent<AudioSource>();
            source.volume = authored;
            var volumed = _go.AddComponent<VolumedSource>();
            volumed.Source = source;
            volumed.CategoryId = category;
            volumed.Apply();
            return (volumed, source);
        }

        [Test]
        public void Defaults_LeaveEverythingAsAuthored()
        {
            Assert.AreEqual(1f, _settings.MasterVolume);
            Assert.AreEqual(1f, _settings.VolumeOf("music"));
            Assert.IsTrue(_settings.Flashes);
            Assert.AreEqual(1f, _settings.CameraEffects);
            Assert.IsTrue(_settings.BackgroundMovement);
        }

        [Test]
        public void AVolume_AppliesToItsCategoryOnly_UnderTheMaster()
        {
            int changes = 0;
            _settings.Changed += () => changes++;

            _settings.SetVolume("music", 0.5f);
            _settings.MasterVolume = 0.5f;
            _settings.MasterVolume = 0.5f;

            Assert.AreEqual(0.25f, _settings.VolumeOf("music"));
            Assert.AreEqual(0.5f, _settings.VolumeOf("a category the game added"));
            Assert.AreEqual(0.5f, _settings.GetVolume("music"));
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void VolumesAndVisualSettings_AreSavedAndRestored()
        {
            _settings.SetVolume("music", 0.3f);
            _settings.MasterVolume = 0.8f;
            _settings.Flashes = false;
            _settings.CameraEffects = 2f;
            _settings.CameraEffects = 0.4f;
            _settings.BackgroundMovement = false;
            var json = JsonUtility.ToJson(_settings.Capture());
            _settings.ResetToDefaults();
            Assert.AreEqual(1f, _settings.GetVolume("music"));

            _settings.Apply(JsonUtility.FromJson<ReadingSettingsData>(json));

            Assert.AreEqual(0.3f, _settings.GetVolume("music"), 1e-4f);
            Assert.AreEqual(0.8f, _settings.MasterVolume, 1e-4f);
            Assert.IsFalse(_settings.Flashes);
            Assert.AreEqual(0.4f, _settings.CameraEffects, 1e-4f);
            Assert.IsFalse(_settings.BackgroundMovement);
        }

        [Test]
        public void ASaveOfAnEarlierVersion_LoadsAtFull()
        {
            _settings.SetVolume("music", 0f);

            _settings.Apply(JsonUtility.FromJson<ReadingSettingsData>("{\"textSpeed\":2}"));

            Assert.AreEqual(1f, _settings.GetVolume("music"));
            Assert.AreEqual(1f, _settings.MasterVolume);
            Assert.IsTrue(_settings.Flashes && _settings.BackgroundMovement);
        }

        [Test]
        public void ASource_PlaysAtItsAuthoredLevel_TimesThePlayersVolume_AndComesBackExactly()
        {
            var (volumed, source) = Sound("music", 0.8f);

            _settings.SetVolume("music", 0.5f);
            volumed.Apply();
            volumed.Apply();
            Assert.AreEqual(0.4f, source.volume, 1e-4f, "applied once");

            _settings.SetVolume("music", 0f);
            volumed.Apply();
            Assert.Less(source.volume, 0.001f);

            _settings.SetVolume("music", 1f);
            volumed.Apply();
            Assert.AreEqual(0.8f, source.volume);
            Assert.AreEqual(0.8f, volumed.Volume);
        }

        [Test]
        public void ALevelTheGameSets_BecomesTheAuthoredOne()
        {
            var (volumed, source) = Sound("music", 1f);
            _settings.SetVolume("music", 0.5f);
            volumed.Apply();

            source.volume = 0.6f;
            volumed.Apply();
            Assert.AreEqual(0.3f, source.volume, 1e-4f);

            volumed.Volume = 0.2f;
            Assert.AreEqual(0.1f, source.volume, 1e-4f);
        }

        [Test]
        public void ASoundSilencedByTheGame_WhileMutedByThePlayer_StaysSilent()
        {
            var (volumed, source) = Sound("music", 1f);
            _settings.SetVolume("music", 0f);
            volumed.Apply();

            source.volume = 0f;
            volumed.Apply();
            _settings.SetVolume("music", 1f);
            volumed.Apply();

            Assert.AreEqual(0f, source.volume);
        }

        [Test]
        public void AClone_KeepsTheAuthoredLevel_AndTheCategorySetByCode()
        {
            _settings.SetVolume("music", 0.5f);
            Sound("music", 0.8f);
            var clone = Object.Instantiate(_go);
            try
            {
                var volumed = clone.GetComponent<VolumedSource>();
                volumed.Apply();

                Assert.AreEqual("music", volumed.CategoryId);
                Assert.AreEqual(0.4f, clone.GetComponent<AudioSource>().volume, 1e-4f);
            }
            finally { Object.DestroyImmediate(clone); }
        }

        [Test]
        public void VisualSettings_TellWhenTheyChange()
        {
            int changes = 0;
            _settings.Changed += () => changes++;

            _settings.Flashes = false;
            _settings.CameraEffects = 0f;
            _settings.BackgroundMovement = false;

            Assert.AreEqual(3, changes);
        }

        [Test]
        public void Categories_HaveAnIdentity_AndPresetsAFixedOne()
        {
            var category = ScriptableObject.CreateInstance<VolumeCategory>();
            category.name = "Radio";
            try
            {
                Assert.IsNotEmpty(category.Id);
                Assert.AreEqual("Radio", category.DisplayName);
                var sound = Sound(null, 1f);
                sound.volumed.Category = category;
                _settings.SetVolume(category, 0.5f);
                sound.volumed.Apply();
                Assert.AreEqual(0.5f, sound.source.volume, 1e-4f);
            }
            finally { Object.DestroyImmediate(category); }
        }
    }
}
