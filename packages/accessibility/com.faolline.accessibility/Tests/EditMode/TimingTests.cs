using NUnit.Framework;

namespace Faolline.Accessibility.Tests
{
    public class TimingTests
    {
        private static ReadingSettings Settings => ReadingSettings.Current;

        [SetUp] public void SetUp() => Restore();
        [TearDown] public void TearDown() => Restore();

        // The bounds are the game's, so a reset of the player's settings leaves them.
        private static void Restore()
        {
            Settings.MinTextScale = 0.75f;
            Settings.MaxTextScale = 2f;
            Settings.ResetToDefaults();
        }

        [Test]
        public void DisplayTime_GrowsWithTheVisibleLength()
        {
            Assert.AreEqual(2f, Settings.DisplayTime("hello", 2f));

            Settings.DelayPerCharacter = 0.1f;
            Assert.AreEqual(2.5f, Settings.DisplayTime("<b>hello</b>", 2f), 0.001f);
            Assert.AreEqual(2f, Settings.DisplayTime(null, 2f));

            Settings.AutoAdvanceDelay = 4f;
            Assert.AreEqual(4.5f, Settings.DisplayTime("hello", 2f), 0.001f);
        }

        [Test]
        public void TextScaleBounds_AreTheGamesToChoose()
        {
            Assert.AreEqual(0.75f, Settings.MinTextScale);
            Assert.AreEqual(2f, Settings.MaxTextScale);

            Settings.MaxTextScale = 3f;
            Settings.MinTextScale = 0.5f;
            Settings.TextScale = 2.5f;
            Assert.AreEqual(2.5f, Settings.TextScale);
            Settings.TextScale = 0.1f;
            Assert.AreEqual(0.5f, Settings.TextScale);

            Settings.MinTextScale = 4f;
            Settings.MaxTextScale = 0f;
            Assert.AreEqual(1f, Settings.MinTextScale, "the authored size stays reachable");
            Assert.AreEqual(1f, Settings.MaxTextScale);
        }

        [Test]
        public void ASavedSizeAboveTheBound_IsKeptUntilTheGameRaisesIt()
        {
            int changes = 0;
            void Count() => changes++;
            Settings.Apply(new ReadingSettingsData { textScale = 2.5f });
            Assert.AreEqual(2f, Settings.TextScale);
            Assert.AreEqual(2.5f, Settings.Capture().textScale);

            Settings.Changed += Count;
            try { Settings.MaxTextScale = 3f; }
            finally { Settings.Changed -= Count; }

            Assert.AreEqual(2.5f, Settings.TextScale);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void TimeLimit_IsKeptLengthenedOrRemoved()
        {
            Assert.IsTrue(Settings.TryGetTimeLimit(10f, out var seconds));
            Assert.AreEqual(10f, seconds);

            Settings.TimeLimitMultiplier = 2f;
            Assert.IsTrue(Settings.TryGetTimeLimit(10f, out seconds));
            Assert.AreEqual(20f, seconds);

            Settings.NoTimeLimit = true;
            Assert.IsFalse(Settings.TryGetTimeLimit(10f, out _));

            Settings.NoTimeLimit = false;
            Assert.IsFalse(Settings.TryGetTimeLimit(0f, out _), "no limit was authored");
        }
    }
}
