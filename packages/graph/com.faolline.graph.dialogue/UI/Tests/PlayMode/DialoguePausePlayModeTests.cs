using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Faolline.Accessibility;
using Object = UnityEngine.Object;

namespace Faolline.Graph.Dialogue.UI.Tests
{
    /// <summary>Behind a pause screen the line stops where it is: its text and its voice.</summary>
    public class DialoguePausePlayModeTests
    {
        private const string Text = "A line long enough to still be revealing after a moment.";

        private sealed class Source : IDialoguePlaybackSource
        {
            public event Action<LineStep> OnLine;
            public event Action<ChoiceStep> OnChoices { add { } remove { } }
            public event Action<EndStep> OnEnded { add { } remove { } }
            public event Action OnStuck { add { } remove { } }
            public void Advance() { }
            public void Choose(string choiceId) { }
            public void Say(AudioClip clip) => OnLine?.Invoke(new LineStep("l", "", "", Text, "", clip));
        }

        private static ReadingSettings Settings => ReadingSettings.Current;

        private GameObject _go;
        private TMP_Text _line;
        private CanvasDialogueView _view;
        private AudioSource _voice;
        private AudioClip _clip;
        private Source _source;
        private DialoguePlaybackController _controller;

        [SetUp]
        public void SetUp()
        {
            Settings.ResetToDefaults();
            _go = new GameObject("view", typeof(AudioListener));
            _view = _go.AddComponent<CanvasDialogueView>();
            var lineGo = new GameObject("line", typeof(RectTransform));
            lineGo.transform.SetParent(_go.transform);
            _line = lineGo.AddComponent<TextMeshProUGUI>();
            _view.ConfigureForTest(_line, null, null, new List<Button>());
            _view.ConfigureTypewriterForTest(true, 10f);
            _voice = _go.AddComponent<AudioSource>();
            _clip = AudioClip.Create("voice", 44100 * 10, 1, 44100, false);
            _source = new Source();
            _controller = new DialoguePlaybackController(_source, () => _view, false, 0f, 0f, _voice);
        }

        [TearDown]
        public void TearDown()
        {
            Settings.ResetToDefaults();
            _controller.Teardown();
            Object.Destroy(_go);
            Object.Destroy(_clip);
        }

        // Plays the host's part: one tick per frame.
        private IEnumerator Run(float seconds)
        {
            float end = Time.time + seconds;
            do
            {
                _controller.Tick(Time.time);
                yield return null;
            }
            while (Time.time < end);
        }

        // A build machine has no sound card: nothing ever plays there. Asked of a source of its own, so that a voice
        // the view fails to start still fails the test.
        private IEnumerator IgnoreWithoutSoundOutput()
        {
            var probe = new GameObject("probe").AddComponent<AudioSource>();
            probe.PlayOneShot(_clip);
            yield return new WaitForSeconds(0.2f);
            bool heard = probe.isPlaying;
            Object.Destroy(probe.gameObject);
            if (!heard) Assert.Ignore("This machine has no sound output.");
        }

        [UnityTest]
        public IEnumerator Suspended_TextStopsRevealing_ThenGoesOnFromThere()
        {
            _source.Say(null);
            yield return Run(0.3f);
            Settings.Suspended = true;
            int shown = _line.text.Length;
            yield return Run(0.5f);

            Assert.AreEqual(shown, _line.text.Length);
            Assert.IsTrue(_view.IsTyping);

            Settings.Suspended = false;
            yield return Run(0.5f);
            Assert.Greater(_line.text.Length, shown);
        }

        [UnityTest]
        public IEnumerator Suspended_VoiceIsPaused_ThenGoesOnFromThere()
        {
            yield return IgnoreWithoutSoundOutput();
            _source.Say(_clip);
            yield return Run(0.3f);
            Assert.IsTrue(_voice.isPlaying, "The test needs sound to play.");

            Settings.Suspended = true;
            yield return Run(0.1f);
            int position = _voice.timeSamples;
            yield return Run(0.4f);
            Assert.IsFalse(_voice.isPlaying);
            Assert.AreEqual(position, _voice.timeSamples);

            Settings.Suspended = false;
            yield return Run(0.3f);
            Assert.IsTrue(_voice.isPlaying);
            Assert.Greater(_voice.timeSamples, position, "Not started again from the beginning.");
        }

        [UnityTest]
        public IEnumerator LineShownWhileSuspended_WaitsForTheResume()
        {
            yield return IgnoreWithoutSoundOutput();
            Settings.Suspended = true;
            _source.Say(_clip);
            yield return Run(0.3f);

            Assert.IsFalse(_voice.isPlaying);
            Assert.AreEqual(string.Empty, _line.text);

            Settings.Suspended = false;
            yield return Run(0.3f);
            Assert.IsTrue(_voice.isPlaying);
            Assert.Greater(_line.text.Length, 0);
        }
    }
}
