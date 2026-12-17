using Faolline.GraphCore.Editor;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Tests
{
    public class GraphEditorDockTests
    {
        private static bool Shown(VisualElement e) => e.style.display.value == DisplayStyle.Flex;

        [Test]
        public void TakesNoRoomWhenEmpty_AndShowsTabsFromTwoPanels()
        {
            var dock = new GraphEditorDock();
            var tabs = dock.Q("graph-dock-tabs");
            var run = new VisualElement();
            var voices = new VisualElement();
            Assert.IsFalse(Shown(dock));

            dock.Show(voices, "Voices");
            Assert.IsTrue(Shown(dock));
            Assert.IsFalse(Shown(tabs), "one panel needs no tab");

            dock.Show(run, "Run");
            Assert.IsTrue(Shown(tabs));
            Assert.AreSame(run, dock.Front);
            Assert.IsFalse(Shown(voices));
            Assert.IsTrue(dock.Holds(voices));

            dock.Show(voices, "Voices");
            Assert.AreSame(voices, dock.Front);
            Assert.AreEqual(2, tabs.childCount, "shown again, not added twice");

            dock.Show(run, "Run");
            dock.Hide(run);
            Assert.AreSame(voices, dock.Front, "the panel behind comes back");
            Assert.IsTrue(Shown(voices));

            dock.Hide(voices);
            Assert.IsNull(dock.Front);
            Assert.IsFalse(Shown(dock));
        }

        [Test]
        public void HidingAPanelBehind_KeepsTheFrontOne()
        {
            var dock = new GraphEditorDock();
            var run = new VisualElement();
            var voices = new VisualElement();
            dock.Show(run, "Run");
            dock.Show(voices, "Voices");

            dock.Hide(run);

            Assert.AreSame(voices, dock.Front);
            Assert.IsFalse(dock.Holds(run));
        }

        [TestCase(300f, 900f, 300f)]
        [TestCase(800f, 900f, 740f)]
        [TestCase(10f, 900f, 120f)]
        [TestCase(300f, 200f, 120f)]
        [TestCase(300f, float.NaN, 300f)]
        public void Height_LeavesRoomForTheCanvas(float wanted, float window, float expected)
            => Assert.AreEqual(expected, GraphEditorDock.ClampHeight(wanted, window));
    }
}
