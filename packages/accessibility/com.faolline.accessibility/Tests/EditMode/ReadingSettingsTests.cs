using NUnit.Framework;
using UnityEngine;
using Faolline.Accessibility;

namespace Faolline.Accessibility.Tests
{
    public class ReadingSettingsTests
    {
        private static ReadingSettings Settings => ReadingSettings.Current;

        [SetUp] public void SetUp() => Settings.ResetToDefaults();
        [TearDown] public void TearDown() => Settings.ResetToDefaults();

        [Test]
        public void Defaults_LeaveTheAuthoredBehaviour()
        {
            Assert.AreEqual(1f, Settings.TextSpeed);
            Assert.IsFalse(Settings.InstantText);
            Assert.AreEqual(AutoAdvanceMode.Authored, Settings.AutoAdvance);
            Assert.AreEqual(-1f, Settings.AutoAdvanceDelay);
            Assert.AreEqual(0f, Settings.DelayPerCharacter);
            Assert.AreEqual(1f, Settings.TimeLimitMultiplier);
            Assert.IsFalse(Settings.NoTimeLimit);
            Assert.IsFalse(Settings.Suspended);
        }

        [Test]
        public void OutOfRangeValues_AreClamped()
        {
            Settings.TextSpeed = 0f;
            Settings.AutoAdvanceDelay = -5f;
            Settings.DelayPerCharacter = -1f;
            Settings.TimeLimitMultiplier = 0.5f;

            Assert.AreEqual(0.1f, Settings.TextSpeed);
            Assert.AreEqual(-1f, Settings.AutoAdvanceDelay);
            Assert.AreEqual(0f, Settings.DelayPerCharacter);
            Assert.AreEqual(1f, Settings.TimeLimitMultiplier);
        }

        [Test]
        public void Changed_IsRaisedOnlyForARealChange()
        {
            int count = 0;
            void Count() => count++;
            Settings.Changed += Count;
            try
            {
                Settings.InstantText = true;
                Settings.InstantText = true;
                Assert.AreEqual(1, count);
            }
            finally { Settings.Changed -= Count; }
        }

        [Test]
        public void CaptureAndApply_SurviveASaveAsJson()
        {
            Settings.TextSpeed = 2f;
            Settings.AutoAdvance = AutoAdvanceMode.On;
            Settings.AutoAdvanceDelay = 3f;
            Settings.DelayPerCharacter = 0.05f;
            Settings.NoTimeLimit = true;
            var json = JsonUtility.ToJson(Settings.Capture());
            Settings.ResetToDefaults();

            Settings.Apply(JsonUtility.FromJson<ReadingSettingsData>(json));

            Assert.AreEqual(2f, Settings.TextSpeed);
            Assert.AreEqual(AutoAdvanceMode.On, Settings.AutoAdvance);
            Assert.AreEqual(3f, Settings.AutoAdvanceDelay);
            Assert.AreEqual(0.05f, Settings.DelayPerCharacter);
            Assert.IsTrue(Settings.NoTimeLimit);
        }
    }
}
