#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;

namespace Faolline.Accessibility.Tests
{
    /// <summary>The volumes carried by mixer groups, with the ready-made mixer.</summary>
    public class VolumeMixerPlayModeTests
    {
        private GameObject _mixerGo, _soundGo;
        private VolumeMixerMap _map;
        private readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            _map = AssetDatabase.FindAssets("DefaultMixerMap t:" + nameof(VolumeMixerMap))
                .Select(g => AssetDatabase.LoadAssetAtPath<VolumeMixerMap>(AssetDatabase.GUIDToAssetPath(g))).Single();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_soundGo);
            Object.DestroyImmediate(_mixerGo);
            foreach (var made in _made) Object.DestroyImmediate(made);
            _made.Clear();
            ReadingSettings.Current.ResetToDefaults();
        }

        private void Mixer(VolumeMixerMap map = null)
        {
            _mixerGo = new GameObject("mixer");
            _mixerGo.SetActive(false);
            var mixer = _mixerGo.AddComponent<VolumeMixer>();
            mixer.map = map != null ? map : _map;
            _mixerGo.SetActive(true);
        }

        private static AudioMixerGroup TestGroup(string mixer, string group) => AssetDatabase
            .FindAssets(mixer + " t:AudioMixerController")
            .Select(g => AssetDatabase.LoadAssetAtPath<AudioMixer>(AssetDatabase.GUIDToAssetPath(g))).Single()
            .FindMatchingGroups(string.Empty).Single(g => g.name == group);

        // Music and effects on the test mixer, which has sub-groups and a lookalike name.
        private VolumeMixerMap TestMap(string musicParameter = "MusicVolume")
        {
            var map = ScriptableObject.CreateInstance<VolumeMixerMap>();
            _made.Add(map);
            map.channels.Add(new VolumeMixerChannel
                { category = _map.channels[0].category, group = TestGroup("TestPlayerMixer", "Music"), parameter = musicParameter });
            map.channels.Add(new VolumeMixerChannel
                { category = _map.channels[1].category, group = TestGroup("TestPlayerMixer", "Effects"), parameter = "EffectsVolume" });
            return map;
        }

        private IEnumerator HalfMusic(VolumeMixerMap map)
        {
            ReadingSettings.Current.SetVolume("faolline.music", 0.5f);
            Mixer(map);
            yield return null;
            yield return null;
        }

        private (AudioSource source, VolumedSource volumed) Sound(string category, float level, AudioMixerGroup group = null)
        {
            _soundGo = new GameObject("sound");
            var source = _soundGo.AddComponent<AudioSource>();
            source.volume = level;
            source.outputAudioMixerGroup = group;
            var volumed = _soundGo.AddComponent<VolumedSource>();
            volumed.CategoryId = category;
            return (source, volumed);
        }

        private float Decibels(string parameter)
        {
            Assert.IsTrue(_map.channels[0].group.audioMixer.GetFloat(parameter, out var value), parameter);
            return value;
        }

        [Test]
        public void TheReadyMap_LinksEveryReadyCategory()
        {
            Assert.AreEqual(7, _map.channels.Count);
            foreach (var channel in _map.channels)
            {
                Assert.IsNotNull(channel.category);
                Assert.IsNotNull(channel.group);
                Assert.IsTrue(channel.group.audioMixer.GetFloat(channel.parameter, out _), channel.parameter);
            }
        }

        [UnityTest]
        public IEnumerator ALinkedSound_IsRouted_AndItsVolumeStaysTheGames()
        {
            var (source, volumed) = Sound("faolline.music", 0.8f);
            ReadingSettings.Current.SetVolume("faolline.music", 0.5f);
            yield return null;
            Assert.AreEqual(0.4f, source.volume, 1e-4f, "without a mixer");

            Mixer();
            yield return null;
            yield return null;

            Assert.AreEqual("Music", source.outputAudioMixerGroup.name);
            Assert.AreEqual(0.8f, source.volume, 1e-4f, "given back");
            Assert.AreEqual(-6.02f, Decibels("MusicVolume"), 0.1f);
            Assert.AreEqual(0f, Decibels("SpeechVolume"), 0.01f);

            // A fade reading the volume, which without a mixer would apply the player's volume again.
            for (int i = 0; i < 4; i++)
            {
                source.volume = Mathf.MoveTowards(source.volume, 0.2f, 0.15f);
                yield return null;
            }
            Assert.AreEqual(0.2f, source.volume, 1e-4f);
            Assert.AreEqual(0.2f, volumed.Volume, 1e-4f);
        }

        [UnityTest]
        public IEnumerator TheMixer_FollowsTheMasterAndSilence()
        {
            Mixer();
            yield return null;

            ReadingSettings.Current.SetVolume("faolline.music", 0f);
            Assert.AreEqual(-80f, Decibels("MusicVolume"), 0.01f);
            ReadingSettings.Current.SetVolume("faolline.music", 1f);
            ReadingSettings.Current.MasterVolume = 0.1f;
            Assert.AreEqual(-20f, Decibels("MusicVolume"), 0.01f);
        }

        [UnityTest]
        public IEnumerator ASoundInAGroupOutsideThePlayers_KeepsTheOtherWay()
        {
            var master = _map.channels[0].group.audioMixer.FindMatchingGroups("Master").Single(g => g.name == "Master");
            var (source, _) = Sound("faolline.music", 1f, master);
            yield return HalfMusic(_map);

            Assert.AreSame(master, source.outputAudioMixerGroup, "the game's choice is kept");
            Assert.AreEqual(0.5f, source.volume, 1e-4f, "and the player's volume still applies");
        }

        [UnityTest]
        public IEnumerator AGroupUnderThePlayers_CarriesTheVolume()
        {
            var below = TestGroup("TestPlayerMixer", "Stingers");
            var (source, _) = Sound("faolline.music", 1f, below);
            yield return HalfMusic(TestMap());

            Assert.AreSame(below, source.outputAudioMixerGroup);
            Assert.AreEqual(1f, source.volume, 1e-4f);
        }

        [UnityTest]
        public IEnumerator AGroupWithALookalikeName_IsNotUnderThePlayers()
        {
            var other = TestGroup("TestPlayerMixer", "Hits"); // Master/BattleMusic/Hits contains "Music/"
            var (source, _) = Sound("faolline.music", 1f, other);
            yield return HalfMusic(TestMap());

            Assert.AreSame(other, source.outputAudioMixerGroup);
            Assert.AreEqual(0.5f, source.volume, 1e-4f);
        }

        [UnityTest]
        public IEnumerator AGameMixerFeedingThePlayersGroup_CarriesTheVolume()
        {
            var songs = TestGroup("TestGameMixer", "Songs");
            var (source, _) = Sound("faolline.music", 1f, songs);
            yield return HalfMusic(TestMap());

            Assert.AreSame(songs, source.outputAudioMixerGroup);
            Assert.AreEqual(1f, source.volume, 1e-4f, "not applied twice");
        }

        [UnityTest]
        public IEnumerator ASoundInAnotherCategorysGroup_GoesToItsOwn()
        {
            var (source, _) = Sound("faolline.music", 1f, TestGroup("TestPlayerMixer", "Effects"));
            yield return HalfMusic(TestMap());

            Assert.AreEqual("Music", source.outputAudioMixerGroup.name);
            Assert.AreEqual(1f, source.volume, 1e-4f);
        }

        [UnityTest]
        public IEnumerator AParameterNotExposed_LeavesTheSoundToItsSource()
        {
            var (source, _) = Sound("faolline.music", 1f);
            yield return HalfMusic(TestMap("Misspelt"));

            Assert.IsNull(source.outputAudioMixerGroup);
            Assert.AreEqual(0.5f, source.volume, 1e-4f);
        }

        [UnityTest]
        public IEnumerator AMixerEnabledAgain_TakesTheCurrentVolumes()
        {
            Mixer();
            yield return null;
            _mixerGo.SetActive(false);
            ReadingSettings.Current.SetVolume("faolline.music", 0f);
            _mixerGo.SetActive(true);

            Assert.AreEqual(-80f, Decibels("MusicVolume"), 0.01f);
        }

        [UnityTest]
        public IEnumerator AMixerGone_LeavesItsGroupsNeutral()
        {
            ReadingSettings.Current.SetVolume("faolline.music", 0.5f);
            Mixer();
            yield return null;
            _mixerGo.SetActive(false);

            Assert.AreEqual(0f, Decibels("MusicVolume"), 0.01f, "or a sound the game puts there is lowered twice");
        }

        [UnityTest]
        public IEnumerator BeforeTheMixerHasStarted_NothingIsRouted()
        {
            var (source, volumed) = Sound("faolline.music", 1f);
            ReadingSettings.Current.SetVolume("faolline.music", 0f);
            Mixer();
            volumed.Volume = 1f;

            Assert.IsNull(source.outputAudioMixerGroup, "the group is not set yet: the sound would be heard");
            Assert.Less(source.volume, 0.001f);
            yield return null;
            yield return null;
            Assert.AreEqual("Music", source.outputAudioMixerGroup.name);
        }

        [UnityTest]
        public IEnumerator ADisabledComponent_IsNotRoutedByItsVolume()
        {
            var (source, volumed) = Sound("faolline.music", 1f);
            Mixer();
            yield return null;
            yield return null;
            volumed.enabled = false;

            volumed.Volume = 0.3f;

            Assert.IsNull(source.outputAudioMixerGroup);
            Assert.AreEqual(0.3f, source.volume, 1e-4f);
        }

        [UnityTest]
        public IEnumerator ASecondKeptMixerOfTheSameMap_RemovesItself()
        {
            Mixer();
            var second = new GameObject("second");
            _made.Add(second);
            second.SetActive(false);
            second.AddComponent<VolumeMixer>().map = _map;
            second.SetActive(true);
            yield return null;
            yield return null;

            Assert.IsNull(second.GetComponent<VolumeMixer>());
            Assert.IsNotNull(_mixerGo.GetComponent<VolumeMixer>());
        }

        [UnityTest]
        public IEnumerator WithoutTheMixer_TheSourceComesBack()
        {
            var (source, _) = Sound("faolline.music", 1f);
            ReadingSettings.Current.SetVolume("faolline.music", 0.5f);
            Mixer();
            yield return null;
            yield return null;

            Object.Destroy(_mixerGo);
            yield return null;
            yield return null;

            Assert.IsNull(source.outputAudioMixerGroup);
            Assert.AreEqual(0.5f, source.volume, 1e-4f);
        }
    }
}
#endif
