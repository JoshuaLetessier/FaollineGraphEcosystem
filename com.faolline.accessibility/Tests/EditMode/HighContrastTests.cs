using System;
using NUnit.Framework;
using UnityEngine;

namespace Faolline.Accessibility.Tests
{
    /// <summary>The high contrast setting and what it follows. The machine's own setting is never read.</summary>
    public class HighContrastTests
    {
        private Func<bool> _before;
        private bool _system;

        [SetUp]
        public void SetUp()
        {
            _before = SystemContrast.Supplied;
            SystemContrast.Supplied = () => _system;
            _system = false;
        }

        [TearDown]
        public void TearDown() => SystemContrast.Supplied = _before;

        [Test]
        public void WhileThePlayerHasNotChosen_TheSystemDecides()
        {
            var settings = new ReadingSettings();
            Assert.IsFalse(settings.HighContrast);

            _system = true;
            Assert.IsTrue(settings.HighContrast);
            Assert.AreEqual(-1, settings.Capture().highContrast);
        }

        [Test]
        public void ThePlayersChoice_PassesBeforeTheSystem_AndIsSaved()
        {
            _system = true;
            var settings = new ReadingSettings();
            int changes = 0;
            settings.Changed += () => changes++;

            settings.HighContrast = false;
            Assert.IsFalse(settings.HighContrast);
            Assert.AreEqual(1, changes);

            var restored = new ReadingSettings();
            restored.Apply(JsonUtility.FromJson<ReadingSettingsData>(JsonUtility.ToJson(settings.Capture())));
            Assert.IsFalse(restored.HighContrast);

            settings.FollowSystemContrast();
            Assert.IsTrue(settings.HighContrast);
        }

        [Test]
        public void ChoosingWhatTheSystemAlreadySays_IsStillAChoice()
        {
            var settings = new ReadingSettings();
            settings.HighContrast = false;

            _system = true;
            Assert.IsFalse(settings.HighContrast);
        }

        [Test]
        public void ASaveFromBefore_FollowsTheSystem()
        {
            _system = true;
            var settings = new ReadingSettings();
            settings.Apply(JsonUtility.FromJson<ReadingSettingsData>("{\"textScale\":1.5}"));

            Assert.IsTrue(settings.HighContrast);
        }

        [Test]
        public void ThisMachine_CanBeRead()
        {
            SystemContrast.Supplied = null;

            Assert.DoesNotThrow(SystemContrast.Refresh);
        }
    }
}
