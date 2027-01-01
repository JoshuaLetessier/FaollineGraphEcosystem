using NUnit.Framework;
using UnityEngine;

namespace Faolline.Accessibility.Tests
{
    public class PressDelayTests
    {
        private double _now;

        [SetUp]
        [TearDown]
        public void Reset() => ReadingSettings.Current.ResetToDefaults();

        private PressCooldown Cooldown() => new PressCooldown(() => _now);

        [Test]
        public void WithoutDelay_EveryPressCounts()
        {
            var cooldown = Cooldown();
            Assert.IsTrue(cooldown.Accept());
            Assert.IsTrue(cooldown.Accept());
        }

        [Test]
        public void WithADelay_APressTooSoonIsIgnored_AndDoesNotRestartIt()
        {
            ReadingSettings.Current.PressDelay = 0.5f;
            var cooldown = Cooldown();
            _now = 10;
            Assert.IsTrue(cooldown.Accept());
            _now = 10.2;
            Assert.IsFalse(cooldown.Accept());
            _now = 10.6;
            Assert.IsTrue(cooldown.Accept());
        }

        [Test]
        public void TheDelay_IsClampedAndSaved()
        {
            ReadingSettings.Current.PressDelay = 3f;
            Assert.AreEqual(1f, ReadingSettings.Current.PressDelay);
            var json = JsonUtility.ToJson(ReadingSettings.Current.Capture());

            ReadingSettings.Current.ResetToDefaults();
            Assert.AreEqual(0f, ReadingSettings.Current.PressDelay);
            ReadingSettings.Current.Apply(JsonUtility.FromJson<ReadingSettingsData>(json));
            Assert.AreEqual(1f, ReadingSettings.Current.PressDelay);
        }
    }
}
