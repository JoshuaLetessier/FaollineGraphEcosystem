using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Faolline.Accessibility.Tests
{
    public class CanvasApplierTests
    {
        private static ReadingSettings Settings => ReadingSettings.Current;

        private GameObject _go;

        [SetUp] public void SetUp() => Settings.ResetToDefaults();

        [TearDown]
        public void TearDown()
        {
            Settings.ResetToDefaults();
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void Text_ScalesFromItsAuthoredSize_HoweverOftenApplied()
        {
            _go = new GameObject("t", typeof(RectTransform));
            var text = _go.AddComponent<TextMeshProUGUI>();
            text.fontSize = 20f;

            CanvasTextScale.Apply(text, 1.5f);
            CanvasTextScale.Apply(text, 1.5f);
            Assert.AreEqual(30f, text.fontSize);

            CanvasTextScale.Apply(text, 1f);
            Assert.AreEqual(20f, text.fontSize);
        }

        [Test]
        public void AutoSizingText_ScalesItsLimits()
        {
            _go = new GameObject("t", typeof(RectTransform));
            var text = _go.AddComponent<TextMeshProUGUI>();
            text.enableAutoSizing = true;
            text.fontSizeMin = 10f;
            text.fontSizeMax = 40f;

            CanvasTextScale.Apply(text, 2f);

            Assert.AreEqual(20f, text.fontSizeMin);
            Assert.AreEqual(80f, text.fontSizeMax);
        }

        [Test]
        public void Panel_ChangesOpacityOnly_AndSkipsAClickCatcherWhenAsked()
        {
            _go = new GameObject("p", typeof(RectTransform));
            var image = _go.AddComponent<Image>();
            image.color = new Color(1f, 0f, 0f, 0f);

            CanvasPanelOpacity.Apply(image, 1f, skipInvisible: true);
            Assert.AreEqual(0f, image.color.a);

            CanvasPanelOpacity.Apply(image, 1f);
            Assert.AreEqual(new Color(1f, 0f, 0f, 1f), image.color);
        }

        [Test]
        public void Components_FollowTheSettingsWhileEnabled()
        {
            _go = new GameObject("t", typeof(RectTransform));
            var text = _go.AddComponent<TextMeshProUGUI>();
            text.fontSize = 20f;
            Settings.TextScale = 2f;

            var readable = _go.AddComponent<ReadableText>();
            readable.runInEditMode = true;
            Assert.AreEqual(40f, text.fontSize);

            Settings.TextScale = 1.5f;
            Assert.AreEqual(30f, text.fontSize);

            readable.enabled = false;
            Settings.TextScale = 2f;
            Assert.AreEqual(30f, text.fontSize);
        }
    }
}
