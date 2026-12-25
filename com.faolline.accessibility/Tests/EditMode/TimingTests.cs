using NUnit.Framework;

namespace Faolline.Accessibility.Tests
{
    public class TimingTests
    {
        private static ReadingSettings Settings => ReadingSettings.Current;

        [SetUp] public void SetUp() => Settings.ResetToDefaults();
        [TearDown] public void TearDown() => Settings.ResetToDefaults();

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
