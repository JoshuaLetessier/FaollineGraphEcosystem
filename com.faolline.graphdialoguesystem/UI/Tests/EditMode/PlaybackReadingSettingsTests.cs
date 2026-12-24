using NUnit.Framework;
using UnityEngine;
using Faolline.GraphDialogue.Reading;

namespace Faolline.GraphDialogue.UI.Tests
{
    public class PlaybackReadingSettingsTests
    {
        private static DialogueReadingSettings Settings => DialogueReadingSettings.Current;

        private FakePlaybackSource _source;
        private float _start;

        [SetUp]
        public void SetUp()
        {
            Settings.ResetToDefaults();
            _source = new FakePlaybackSource();
            _start = Time.time;
        }

        [TearDown] public void TearDown() => Settings.ResetToDefaults();

        private DialoguePlaybackController New(bool auto = false, float delay = 2f, float timeout = 0f)
        {
            var view = new RecordingDialogueView();
            return new DialoguePlaybackController(_source, () => view, auto, delay, timeout, null);
        }

        private static ChoiceOption[] Options() => new[] { new ChoiceOption("a", "A", true) };

        [Test]
        public void AutoAdvance_TurnedOnByThePlayer_AdvancesTheShownLine()
        {
            var controller = New(auto: false);
            _source.Line();
            controller.Tick(_start + 10f);
            Assert.AreEqual(0, _source.AdvanceCount);

            Settings.AutoAdvance = AutoAdvanceMode.On;
            controller.Tick(_start + 11f);
            Assert.AreEqual(0, _source.AdvanceCount, "The reading time starts when it is turned on.");
            controller.Tick(_start + 12.1f);
            Assert.AreEqual(1, _source.AdvanceCount);
        }

        [Test]
        public void AutoAdvance_TurnedOffByThePlayer_Waits()
        {
            var controller = New(auto: true);
            Settings.AutoAdvance = AutoAdvanceMode.Off;
            _source.Line();

            controller.Tick(_start + 100f);

            Assert.AreEqual(0, _source.AdvanceCount);
        }

        [Test]
        public void AutoAdvance_FiresOncePerLine()
        {
            var controller = New(auto: true);
            _source.Line();

            controller.Tick(_start + 3f);
            controller.Tick(_start + 6f);

            Assert.AreEqual(1, _source.AdvanceCount);
        }

        [Test]
        public void PlayerDelay_AndTimePerVisibleCharacter_AddUp()
        {
            var controller = New(auto: true, delay: 2f);
            Settings.AutoAdvanceDelay = 1f;
            Settings.DelayPerCharacter = 0.1f;
            _source.Line("<b>0123456789</b>"); // 10 visible characters: 1 + 1 = 2 s

            controller.Tick(_start + 1.9f);
            Assert.AreEqual(0, _source.AdvanceCount);
            controller.Tick(_start + 2.1f);
            Assert.AreEqual(1, _source.AdvanceCount);
        }

        [Test]
        public void NoChoiceTimeLimit_NeverPicks_AndRestartsWhenTurnedBackOn()
        {
            var controller = New(timeout: 5f);
            Settings.NoChoiceTimeLimit = true;
            _source.Choices(Options());
            controller.Tick(_start + 600f);
            Assert.IsNull(_source.Chosen);

            Settings.NoChoiceTimeLimit = false;
            controller.Tick(_start + 604f);
            Assert.IsNull(_source.Chosen);
            controller.Tick(_start + 605.1f);
            Assert.AreEqual("a", _source.Chosen);
        }

        [Test]
        public void ChoiceTimeMultiplier_GivesMoreTime()
        {
            var controller = New(timeout: 5f);
            Settings.ChoiceTimeMultiplier = 2f;
            _source.Choices(Options());

            controller.Tick(_start + 9f);
            Assert.IsNull(_source.Chosen);
            controller.Tick(_start + 10.1f);
            Assert.AreEqual("a", _source.Chosen);
        }

        [Test]
        public void SuspendedTimers_NeitherAdvanceNorPick()
        {
            var controller = New(auto: true, timeout: 5f);
            _source.Line();
            Settings.TimersSuspended = true;
            controller.Tick(_start + 100f);
            Assert.AreEqual(0, _source.AdvanceCount);
            Settings.TimersSuspended = false;
            controller.Tick(_start + 101f);
            Assert.AreEqual(0, _source.AdvanceCount, "The suspended time does not count.");
            controller.Tick(_start + 102.1f);
            Assert.AreEqual(1, _source.AdvanceCount);

            _source.Choices(Options());
            Settings.TimersSuspended = true;
            controller.Tick(_start + 200f);
            Assert.IsNull(_source.Chosen);
        }
    }
}
