using System;
using System.IO;
using System.Linq;
using Faolline.Accessibility.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Faolline.Accessibility.Tests
{
    /// <summary>The contrast of UI Toolkit texts. The panels have no theme: what is not styled is not painted.</summary>
    public class DocumentContrastTests
    {
        private const string Folder = "Assets/__ContrastTests";
        private AuditRecord _record;
        private string _recordPath;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.CreateFolder("Assets", "__ContrastTests");
            _recordPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            _record = new AuditRecord(_recordPath) { Screen = AuditScreen.Console };
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
            File.Delete(_recordPath);
        }

        private static VisualTreeAsset Document(string body, string style = "")
        {
            File.WriteAllText(Folder + "/doc.uss", style);
            AssetDatabase.ImportAsset(Folder + "/doc.uss");
            File.WriteAllText(Folder + "/doc.uxml",
                "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\"><Style src=\"doc.uss\" />" + body + "</ui:UXML>");
            AssetDatabase.ImportAsset(Folder + "/doc.uxml");
            return AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "/doc.uxml");
        }

        private static PanelSettings Panel(Action<PanelSettings> set = null)
        {
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = 1f;
            set?.Invoke(panel);
            AssetDatabase.CreateAsset(panel, Folder + "/panel.asset");
            return panel;
        }

        private static void Prefab(VisualTreeAsset tree, PanelSettings panel, string name = "Screen", Action<GameObject> add = null)
        {
            var go = new GameObject(name);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = tree;
            add?.Invoke(go);
            PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(go);
        }

        private AuditGroup Run<T>() where T : IAccessibilityCheck, new()
        {
            using var context = new AuditContext(new[] { Folder });
            var group = Auditor.Run(context, _record, new IAccessibilityCheck[] { new T() })[0];
            Assert.IsNull(group.Error);
            return group;
        }

        private string[] Low() => Places(Run<LowDocumentContrastCheck>());

        private string[] ToCheck() => Places(Run<UncheckedDocumentContrastCheck>());

        private static string[] Places(AuditGroup group) => group.Findings.Select(f => f.Place.Split('/').Last()).ToArray();

        private const string Dark = ".panel { background-color: rgb(20, 20, 20); }";

        private static string Label(string name, string style = "", string more = "")
            => $"<ui:Label name=\"{name}\" text=\"a\" style=\"font-size: 20px; {style}\" {more}/>";

        private static string Panelled(string body, string style = "")
            => $"<ui:VisualElement class=\"panel\" style=\"{style}\">{body}</ui:VisualElement>";

        [Test]
        public void AnElementThatDoesNotCoverItsText_OrIsInvisible_IsNotBehindIt()
        {
            Prefab(Document(
                "<ui:VisualElement style=\"position: absolute; left: 0; top: 0; width: 40px; height: 40px; background-color: black;\">" +
                "<ui:Label name=\"below\" text=\"a\" style=\"position: absolute; left: 0; top: 100px; width: 50px; height: 30px; color: white;\" />" +
                "</ui:VisualElement>" +
                "<ui:VisualElement style=\"position: absolute; left: 200px; top: 0; width: 200px; height: 200px; background-color: black; opacity: 0;\" />" +
                "<ui:Label name=\"title\" text=\"b\" style=\"position: absolute; left: 210px; top: 10px; width: 50px; height: 30px; color: white;\" />"),
                Panel());

            CollectionAssert.AreEquivalent(new[] { "below", "title" }, ToCheck());
        }

        [Test]
        public void OnADarkPanel_OnlyTheGreyTextsAreTooLow()
        {
            Prefab(Document(Panelled(Label("white", "color: white;") + Label("grey", "color: rgb(90, 90, 90);") +
                "<ui:VisualElement style=\"color: rgb(90, 90, 90);\">" + Label("inherited") + "</ui:VisualElement>" +
                Label("faded", "color: white; opacity: 0.2;")), Dark), Panel());

            CollectionAssert.AreEquivalent(new[] { "grey", "inherited", "faded" }, Low());
            Assert.IsEmpty(ToCheck());
            StringAssert.Contains("4.5:1", Run<LowDocumentContrastCheck>().Findings[0].Message);
        }

        [Test]
        public void ALargeOrDisabledText_NeedsOnlyThree()
        {
            const string grey = "color: rgb(110, 110, 110);"; // 3.6:1 on the dark panel
            // Unity dims a disabled element by half: this one shows as the grey above.
            Prefab(Document(Panelled(Label("normal", grey) + Label("large", grey + " font-size: 60px;") +
                Label("disabled", "color: rgb(200, 200, 200);", "enabled=\"false\" ")), Dark), Panel());

            CollectionAssert.AreEqual(new[] { "normal" }, Low());
        }

        [Test]
        public void WithNothingBehind_ItIsToCheck_UnlessNothingCouldMakeItPass()
        {
            Prefab(Document(Label("white", "color: white;") +
                "<ui:VisualElement style=\"background-color: rgba(0, 0, 0, 0.75);\">" + Label("over", "color: white;") + "</ui:VisualElement>" +
                "<ui:VisualElement style=\"background-color: rgba(0, 0, 0, 0.75);\">" + Label("lost", "color: rgb(40, 40, 40);") + "</ui:VisualElement>"),
                Panel());

            CollectionAssert.AreEqual(new[] { "white" }, ToCheck());
            CollectionAssert.AreEqual(new[] { "lost" }, Low());
        }

        [Test]
        public void AnEarlierElementCoveringTheText_IsBehindIt()
        {
            Prefab(Document(
                "<ui:VisualElement style=\"position: absolute; left: 0; top: 0; width: 200px; height: 200px; background-color: black;\" />" +
                "<ui:Label name=\"over\" text=\"a\" style=\"position: absolute; left: 10px; top: 10px; width: 50px; height: 30px; color: white;\" />" +
                "<ui:Label name=\"aside\" text=\"b\" style=\"position: absolute; left: 400px; top: 10px; width: 50px; height: 30px; color: white;\" />"),
                Panel());

            CollectionAssert.AreEqual(new[] { "aside" }, ToCheck());
        }

        [Test]
        public void AnImageBehind_IsToCheck()
        {
            var texture = new Texture2D(4, 4);
            AssetDatabase.CreateAsset(texture, Folder + "/picture.asset");
            Prefab(Document(Panelled("<ui:VisualElement class=\"picture\">" + Label("t", "color: white;") + "</ui:VisualElement>"),
                Dark + " .picture { background-image: url('picture.asset'); }"), Panel());

            CollectionAssert.AreEqual(new[] { "t" }, ToCheck());
        }

        [Test]
        public void AnOutlineTheTextStandsOutFrom_IsEnough()
        {
            Prefab(Document(Label("outlined", "color: white; -unity-text-outline-width: 2px; -unity-text-outline-color: black;") +
                Label("thin", "color: white; -unity-text-outline-width: 0.2px; -unity-text-outline-color: black;")), Panel());

            CollectionAssert.AreEqual(new[] { "thin" }, ToCheck());
        }

        [Test]
        public void TheCaptionView_StandsOutEnoughToBeChecked_NotReportedAsTooLow()
        {
            Prefab(null, Panel(), add: go => go.AddComponent<CaptionView>());

            Assert.IsEmpty(Low());
            Assert.IsEmpty(ToCheck(), "white on 75 % black passes over anything");
        }
    }
}
