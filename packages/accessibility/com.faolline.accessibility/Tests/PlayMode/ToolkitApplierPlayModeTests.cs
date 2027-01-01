using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Tests
{
    /// <summary>A real panel: elements added at runtime, sizes known only once laid out.</summary>
    public class ToolkitApplierPlayModeTests
    {
        private PanelSettings _panel;
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            ReadingSettings.Current.ResetToDefaults();
            _panel = ScriptableObject.CreateInstance<PanelSettings>();
            _go = new GameObject("ui");
            _go.SetActive(false);
            _go.AddComponent<UIDocument>().panelSettings = _panel;
            _go.AddComponent<ToolkitReadingApplier>();
            _go.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            ReadingSettings.Current.ResetToDefaults();
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_panel);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator ElementsAddedLater_FollowWithoutAnyCall()
        {
            ReadingSettings.Current.TextScale = 2f;
            var root = _go.GetComponent<UIDocument>().rootVisualElement;
            yield return Frames(2);

            var notice = new Label();
            notice.style.height = 30;
            notice.AddToClassList(ToolkitReadingApplier.TextClass);
            var plain = new Label();
            plain.style.height = 30;
            root.Add(notice);
            root.Add(plain);
            yield return Frames(4);

            Assert.AreEqual(plain.resolvedStyle.fontSize * 2f, notice.resolvedStyle.fontSize, 0.01f);

            ReadingSettings.Current.TextScale = 1f;
            yield return Frames(3);
            Assert.AreEqual(plain.resolvedStyle.fontSize, notice.resolvedStyle.fontSize, 0.01f);
        }
    }
}
