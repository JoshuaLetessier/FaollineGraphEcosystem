using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Faolline.GraphDialogue.Reading;

namespace Faolline.GraphDialogue.UI.Tests
{
    public class ReadingSpeedPlayModeTests
    {
        private const string Text = "A line long enough to still be revealing after a moment.";

        private GameObject _go;
        private TMP_Text _line;
        private CanvasDialogueView _view;

        [SetUp]
        public void SetUp()
        {
            DialogueReadingSettings.Current.ResetToDefaults();
            _go = new GameObject("view");
            _view = _go.AddComponent<CanvasDialogueView>();
            var lineGo = new GameObject("line", typeof(RectTransform));
            lineGo.transform.SetParent(_go.transform);
            _line = lineGo.AddComponent<TextMeshProUGUI>();
            _view.ConfigureForTest(_line, null, null, new List<Button>());
            _view.ConfigureTypewriterForTest(true, 5f);
        }

        [TearDown]
        public void TearDown()
        {
            DialogueReadingSettings.Current.ResetToDefaults();
            Object.Destroy(_go);
        }

        private void Show() => _view.ShowLine(new LineStep("l", "", "", Text, ""));

        [UnityTest]
        public IEnumerator InstantText_SetWhileRevealing_CompletesTheShownLine()
        {
            Show();
            yield return null;
            Assert.IsTrue(_view.IsTyping);

            DialogueReadingSettings.Current.InstantText = true;
            yield return null;
            yield return null;

            Assert.IsFalse(_view.IsTyping);
            Assert.AreEqual(Text, _line.text);
        }

        [UnityTest]
        public IEnumerator InstantText_SetBefore_ShowsTheLineAtOnce()
        {
            DialogueReadingSettings.Current.InstantText = true;
            Show();

            Assert.IsFalse(_view.IsTyping);
            Assert.AreEqual(Text, _line.text);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TextSpeed_SetWhileRevealing_AppliesToTheShownLine()
        {
            Show();
            yield return new WaitForSeconds(0.2f);
            int before = _line.text.Length;

            DialogueReadingSettings.Current.TextSpeed = 10f; // 50 characters per second
            yield return new WaitForSeconds(0.5f);

            Assert.Greater(_line.text.Length, before + 15, "At 5 per second only 2 or 3 more would show.");
        }
    }
}
