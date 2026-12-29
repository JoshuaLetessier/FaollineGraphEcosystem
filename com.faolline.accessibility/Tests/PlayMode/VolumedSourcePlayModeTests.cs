using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Faolline.Accessibility.Tests
{
    public class VolumedSourcePlayModeTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            ReadingSettings.Current.ResetToDefaults();
            Object.Destroy(_go);
        }

        [UnityTest]
        public IEnumerator ANewSound_StartsAtTheChosenVolume_AndFollowsAFadeAndAChange()
        {
            ReadingSettings.Current.SetVolume("music", 0.5f);
            _go = new GameObject("music");
            _go.SetActive(false);
            var source = _go.AddComponent<AudioSource>();
            source.volume = 0.8f;
            _go.AddComponent<VolumedSource>().CategoryId = "music";
            _go.SetActive(true);
            Assert.AreEqual(0.4f, source.volume, 1e-4f);

            // A fade writing the value, as a coroutine does.
            yield return null;
            source.volume = 0.6f;
            yield return null;
            Assert.AreEqual(0.3f, source.volume, 1e-4f);

            ReadingSettings.Current.SetVolume("music", 1f);
            yield return null;
            Assert.AreEqual(0.6f, source.volume, 1e-4f);
        }
    }
}
