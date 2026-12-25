using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.Accessibility.Tests
{
    public class ToolkitApplierTests
    {
        private static ReadingSettings Settings => ReadingSettings.Current;

        private GameObject _go;
        private ToolkitReadingApplier _applier;

        [SetUp]
        public void SetUp()
        {
            Settings.ResetToDefaults();
            _go = new GameObject("applier");
            _applier = _go.AddComponent<ToolkitReadingApplier>();
        }

        [TearDown]
        public void TearDown()
        {
            Settings.ResetToDefaults();
            Object.DestroyImmediate(_go);
        }

        private static Label Text(VisualElement parent, float size, string cls = null)
        {
            var label = new Label();
            label.style.fontSize = size;
            if (cls != null) label.AddToClassList(cls);
            parent.Add(label);
            return label;
        }

        private static float Size(VisualElement e) => e.style.fontSize.value.value;

        [Test]
        public void MarkedTextsFollow_OthersDoNot_AndDefaultsRestore()
        {
            var root = new VisualElement();
            var marked = Text(root, 10f, ToolkitReadingApplier.TextClass);
            var other = Text(root, 10f);
            var container = new VisualElement();
            container.AddToClassList(ToolkitReadingApplier.TextClass);
            root.Add(container);
            var inside = Text(container, 12f, ToolkitReadingApplier.TextClass);

            Settings.TextScale = 2f;
            _applier.Apply(root);
            _applier.Apply(root);

            Assert.AreEqual(20f, Size(marked));
            Assert.AreEqual(10f, Size(other));
            Assert.AreEqual(24f, Size(inside), "marked twice, scaled once");

            Settings.TextScale = 1f;
            _applier.Apply(root);
            Assert.AreEqual(10f, Size(marked));
            Assert.AreEqual(12f, Size(inside));
        }

        [Test]
        public void MarkedPanelsFollowTheOpacityOnly()
        {
            var root = new VisualElement();
            var panel = new VisualElement();
            panel.style.backgroundColor = new Color(1f, 0f, 0f, 0.5f);
            panel.AddToClassList(ToolkitReadingApplier.PanelClass);
            root.Add(panel);

            Settings.BackgroundOpacity = 1f;
            _applier.Apply(root);
            Assert.AreEqual(new Color(1f, 0f, 0f, 1f), panel.style.backgroundColor.value);

            Settings.BackgroundOpacity = -1f;
            _applier.Apply(root);
            Assert.AreEqual(0.5f, panel.style.backgroundColor.value.a, 0.01f);
        }
    }
}
