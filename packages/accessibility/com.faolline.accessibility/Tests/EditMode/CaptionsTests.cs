using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Faolline.Accessibility.Tests
{
    public class CaptionsTests
    {
        private Captions _captions;
        private GameObject _listener;

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            foreach (CaptionCategory category in System.Enum.GetValues(typeof(CaptionCategory)))
                ReadingSettings.Current.SetCaptioned(category, true);
            _listener = new GameObject("listener");
            _captions = new Captions { Listener = _listener.transform };
        }

        [TearDown]
        public void TearDown()
        {
            ReadingSettings.Current.ResetToDefaults();
            Object.DestroyImmediate(_listener);
        }

        private static CaptionEntry Entry(string text, int importance = 0, CaptionLoop loop = CaptionLoop.Once)
            => new CaptionEntry { text = text, importance = importance, loop = loop };

        private string[] Texts() => _captions.Shown.Select(c => c.Text).ToArray();

        [Test]
        public void ASignalledSound_IsShown_ForAtLeastItsReadingTime()
        {
            _captions.Play(Entry("Door"));
            CollectionAssert.AreEqual(new[] { "Door" }, Texts());
            _captions.Advance(1.6f);
            Assert.AreEqual(1, _captions.Shown.Count);
            _captions.Advance(0.2f);
            Assert.AreEqual(0, _captions.Shown.Count);
        }

        [Test]
        public void ALongSound_AndALongMinimum_KeepTheCaption()
        {
            _captions.Play(Entry("Door"), seconds: 5f);
            var slow = Entry("Bell");
            slow.minimumSeconds = 8f;
            _captions.Play(slow);
            _captions.Advance(4.9f);
            Assert.AreEqual(2, _captions.Shown.Count);
            _captions.Advance(1f);
            CollectionAssert.AreEqual(new[] { "Bell" }, Texts());
        }

        [Test]
        public void TheSameSoundAgain_IsOneCaption_KeptLonger()
        {
            var door = Entry("Door");
            _captions.Play(door);
            _captions.Advance(1.5f);
            _captions.Play(door);
            _captions.Advance(1.5f);
            CollectionAssert.AreEqual(new[] { "Door" }, Texts());
        }

        [Test]
        public void TooManyCaptions_TheImportantThenTheNewestShow()
        {
            _captions.Play(Entry("alarm", 5));
            _captions.Play(Entry("old"));
            _captions.Play(Entry("new"));
            CollectionAssert.AreEqual(new[] { "alarm", "new" }, Texts());
            _captions.MaxShown = 3;
            Assert.AreEqual(3, _captions.Shown.Count);
            _captions.MaxShown = 9;
            Assert.AreEqual(3, _captions.MaxShown);
        }

        [Test]
        public void Suspended_TheTimeStandsStill()
        {
            _captions.Play(Entry("Door"));
            ReadingSettings.Current.Suspended = true;
            _captions.Advance(60f);
            ReadingSettings.Current.Suspended = false;
            Assert.AreEqual(1, _captions.Shown.Count);
        }

        [Test]
        public void TheTranslationIsUsed_AndAMissingOneIsMarked()
        {
            var door = new CaptionEntry { textKey = "door", text = "Door" };
            _captions.Translate = key => key == "door" ? "Porte" : null;
            _captions.Play(door);
            _captions.Play(new CaptionEntry { textKey = "bell" });
            CollectionAssert.AreEquivalent(new[] { "Porte", "#bell" }, Texts());
        }

        [TestCase(-10f, 0f, 1f, CaptionDirection.Left)]
        [TestCase(10f, 0f, 1f, CaptionDirection.Right)]
        [TestCase(0f, 0f, -10f, CaptionDirection.Behind)]
        [TestCase(1f, 0f, 10f, CaptionDirection.None)]
        public void APlacedSound_SaysItsSide(float x, float y, float z, CaptionDirection expected)
        {
            _captions.Play(Entry("Door"), new Vector3(x, y, z));
            Assert.AreEqual(expected, _captions.Shown[0].Direction);
        }

        [Test]
        public void TheSideFollowsTheListener_AndAnUnplacedSoundHasNone()
        {
            _captions.Play(Entry("Door", 1), new Vector3(0f, 0f, 10f));
            _captions.Play(Entry("Music"));
            _listener.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Assert.AreEqual(CaptionDirection.Behind, _captions.Shown[0].Direction);
            Assert.AreEqual(CaptionDirection.None, _captions.Shown[1].Direction);
        }

        [Test]
        public void ASoundTooFar_IsNotCaptioned()
        {
            var steps = Entry("Steps");
            steps.range = 5f;
            _captions.Play(steps, new Vector3(0f, 0f, 6f));
            Assert.AreEqual(0, _captions.Shown.Count);
        }

        [Test]
        public void ALoopHeardFromTooFar_ShowsOnceTheListenerComesClose()
        {
            var alarm = Entry("Alarm", loop: CaptionLoop.Stay);
            alarm.range = 5f;
            _captions.Play(alarm, new Vector3(0f, 0f, 20f), looping: true);
            Assert.AreEqual(0, _captions.Shown.Count);
            _listener.transform.position = new Vector3(0f, 0f, 18f);
            Assert.AreEqual(1, _captions.Shown.Count);
        }

        [Test]
        public void ACategoryTurnedOff_Hides_AndIsOffByDefault()
        {
            var rain = Entry("Rain", loop: CaptionLoop.Stay);
            rain.category = CaptionCategory.Ambience;
            _captions.Play(rain, looping: true);
            ReadingSettings.Current.SetCaptioned(CaptionCategory.Ambience, false);
            Assert.AreEqual(0, _captions.Shown.Count);
            ReadingSettings.Current.SetCaptioned(CaptionCategory.Ambience, true);
            Assert.AreEqual(1, _captions.Shown.Count);

            ReadingSettings.Current.ResetToDefaults();
            foreach (CaptionCategory category in System.Enum.GetValues(typeof(CaptionCategory)))
                Assert.IsFalse(ReadingSettings.Current.IsCaptioned(category));
        }

        [Test]
        public void TheCategories_AreSaved()
        {
            ReadingSettings.Current.SetCaptioned(CaptionCategory.Music, false);
            var json = JsonUtility.ToJson(ReadingSettings.Current.Capture());
            ReadingSettings.Current.ResetToDefaults();
            ReadingSettings.Current.Apply(JsonUtility.FromJson<ReadingSettingsData>(json));
            Assert.IsTrue(ReadingSettings.Current.IsCaptioned(CaptionCategory.Sound));
            Assert.IsFalse(ReadingSettings.Current.IsCaptioned(CaptionCategory.Music));
        }

        [Test]
        public void ALoop_ShownOnce_LeavesWhileItSounds()
        {
            _captions.Play(Entry("Alarm"), looping: true, seconds: 30f);
            _captions.Advance(2f);
            Assert.AreEqual(0, _captions.Shown.Count);
        }

        [Test]
        public void ALoop_Repeated_ComesBackUntilItStops()
        {
            var alarm = Entry("Alarm", loop: CaptionLoop.Repeat);
            alarm.repeatSeconds = 10f;
            _captions.Play(alarm, looping: true);
            _captions.Advance(2f);
            Assert.AreEqual(0, _captions.Shown.Count);
            _captions.Advance(8.5f);
            Assert.AreEqual(1, _captions.Shown.Count);
            _captions.Stop(alarm);
            _captions.Advance(20f);
            Assert.AreEqual(0, _captions.Shown.Count);
        }

        [Test]
        public void ALoop_Staying_LeavesWhenItsLastSourceStops()
        {
            var alarm = Entry("Alarm", loop: CaptionLoop.Stay);
            object first = new object(), second = new object();
            _captions.Play(alarm, looping: true, source: first);
            _captions.Play(alarm, looping: true, source: second);
            _captions.Advance(60f);
            _captions.Stop(alarm, first);
            Assert.AreEqual(1, _captions.Shown.Count);
            _captions.Stop(alarm, second);
            _captions.Advance(0.1f);
            Assert.AreEqual(0, _captions.Shown.Count);
        }

        [Test]
        public void ALongText_IsCutInLinesOfFortyCharacters()
        {
            _captions.Play(Entry("A very heavy wooden door slams somewhere far down the corridor"));
            var lines = _captions.Shown[0].Text.Split('\n');
            Assert.AreEqual(2, lines.Length);
            Assert.IsTrue(lines.All(l => l.Length <= 40));
        }

        [Test]
        public void TheCatalogue_FindsTheFirstEntryOfASound()
        {
            var clip = AudioClip.Create("door", 8, 1, 8000, false);
            var catalogue = ScriptableObject.CreateInstance<CaptionCatalogue>();
            var entry = Entry("Door");
            entry.sounds.Add(clip);
            var other = Entry("Other");
            other.sounds.Add(clip);
            catalogue.entries.Add(entry);
            catalogue.entries.Add(other);

            Assert.AreSame(entry, catalogue.Find(clip));
            Assert.IsNull(catalogue.Find(null));
            Object.DestroyImmediate(catalogue);
            Object.DestroyImmediate(clip);
        }
    }
}
