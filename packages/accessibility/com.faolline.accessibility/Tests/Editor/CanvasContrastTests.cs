using System;
using System.IO;
using System.Linq;
using Faolline.Accessibility.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Faolline.Accessibility.Tests
{
    /// <summary>The contrast of canvas texts.</summary>
    public class CanvasContrastTests
    {
        private const string Folder = "Assets/__CanvasContrastTests";
        private static readonly Color Dark = new Color32(20, 20, 20, 255);
        private static readonly Color Grey = new Color32(90, 90, 90, 255);
        private AuditRecord _record;
        private string _recordPath;
        private GameObject _canvas;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.CreateFolder("Assets", "__CanvasContrastTests");
            _recordPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            _record = new AuditRecord(_recordPath) { Screen = AuditScreen.Console };
            _canvas = new GameObject("Canvas", typeof(Canvas));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown()
        {
            if (_canvas != null) Object.DestroyImmediate(_canvas);
            AssetDatabase.DeleteAsset(Folder);
            File.Delete(_recordPath);
        }

        private static T Child<T>(GameObject parent, string name, Color color) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            var graphic = go.AddComponent<T>();
            graphic.color = color;
            return graphic;
        }

        private static Text Label(GameObject parent, string name, Color color, int size = 20)
        {
            var text = Child<Text>(parent, name, color);
            text.fontSize = size;
            return text;
        }

        private GameObject Panel(Color color, string name = "Panel")
        {
            var image = Child<Image>(_canvas, name, color);
            image.rectTransform.sizeDelta = new Vector2(400f, 300f);
            return image.gameObject;
        }

        private AuditGroup Run<T>() where T : IAccessibilityCheck, new()
        {
            if (_canvas != null)
            {
                PrefabUtility.SaveAsPrefabAsset(_canvas, Folder + "/Canvas.prefab");
                Object.DestroyImmediate(_canvas);
            }
            using var context = new AuditContext(new[] { Folder });
            var group = Auditor.Run(context, _record, new IAccessibilityCheck[] { new T() })[0];
            Assert.IsNull(group.Error);
            return group;
        }

        private string[] Low() => Names(Run<LowCanvasContrastCheck>());

        private string[] ToCheck() => Names(Run<UncheckedCanvasContrastCheck>());

        private static string[] Names(AuditGroup group) => group.Findings.Select(f => f.Place.Split('/').Last()).ToArray();

        [Test]
        public void APanelThatDoesNotCoverItsOwnText_IsNotBehindIt()
        {
            var icon = Panel(Color.black);
            ((RectTransform)icon.transform).sizeDelta = new Vector2(40f, 40f);
            Label(icon, "below", Color.white).rectTransform.anchoredPosition = new Vector2(0f, -200f);

            CollectionAssert.AreEqual(new[] { "below" }, ToCheck());
        }

        [Test]
        public void APanelFadedOutBeside_IsNotBehindTheText()
        {
            Panel(Color.black, "Menu").AddComponent<CanvasGroup>().alpha = 0f;
            Label(_canvas, "title", Color.white);

            CollectionAssert.AreEqual(new[] { "title" }, ToCheck());
        }

        [Test]
        public void ASeeThroughOutline_DoesNotSettleIt()
        {
            var outline = Label(_canvas, "faint", Color.white).gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.3f);

            CollectionAssert.AreEqual(new[] { "faint" }, ToCheck());
        }

        [Test]
        public void TheTintAButtonGivesItsOwnText_Counts()
        {
            var panel = Panel(Dark);
            var label = Label(panel, "tinted", Color.white);
            var button = label.gameObject.AddComponent<Button>();
            button.targetGraphic = label;
            var colors = button.colors;
            colors.normalColor = Grey;
            button.colors = colors;

            CollectionAssert.AreEqual(new[] { "tinted" }, Low());
        }

        [Test]
        public void OnADarkPanel_OnlyTheGreyTextIsTooLow()
        {
            var panel = Panel(Dark);
            Label(panel, "white", Color.white);
            Label(panel, "grey", Grey);
            Child<TextMeshProUGUI>(panel, "tmp", Grey).fontSize = 20f;

            CollectionAssert.AreEquivalent(new[] { "grey", "tmp" }, Low());
            Assert.IsEmpty(ToCheck());
        }

        [Test]
        public void ALargeText_NeedsOnlyThree()
        {
            var panel = Panel(Dark);
            Label(panel, "large", new Color32(110, 110, 110, 255), 60);
            Label(panel, "normal", new Color32(110, 110, 110, 255));

            CollectionAssert.AreEqual(new[] { "normal" }, Low());
        }

        [Test]
        public void WithNothingBehind_OrAnImage_ItIsToCheck()
        {
            Label(_canvas, "bare", Color.white);
            var texture = new Texture2D(4, 4);
            AssetDatabase.CreateAsset(texture, Folder + "/picture.asset");
            var picture = Child<RawImage>(_canvas, "picture", Color.white);
            picture.texture = texture;
            picture.rectTransform.anchoredPosition = new Vector2(600f, 0f);
            Label(picture.gameObject, "pictured", Color.white);

            CollectionAssert.AreEquivalent(new[] { "bare", "pictured" }, ToCheck());
        }

        [Test]
        public void AnEarlierPanelCoveringTheText_IsBehindIt_AndAHiddenOneBesideIsNot()
        {
            Panel(Dark);
            Panel(Color.white, "Hidden").SetActive(false);
            Label(_canvas, "over", Color.white);
            Label(_canvas, "aside", Color.white).rectTransform.anchoredPosition = new Vector2(600f, 0f);

            CollectionAssert.AreEqual(new[] { "aside" }, ToCheck());
            Assert.IsEmpty(Low());
        }

        [Test]
        public void TheCanvasGroup_Fades_AndAnInvisibleTextIsJudgedAsOnceShown()
        {
            var panel = Panel(Dark);
            var faded = Label(panel, "faded", Color.white);
            faded.gameObject.AddComponent<CanvasGroup>().alpha = 0.2f;
            var hidden = Label(panel, "hidden", Color.white);
            hidden.gameObject.AddComponent<CanvasGroup>().alpha = 0f;

            CollectionAssert.AreEqual(new[] { "faded" }, Low());
        }

        [Test]
        public void AnOutlineTheTextStandsOutFrom_IsEnough_AndAShadowIsNot()
        {
            var outline = Label(_canvas, "outlined", Color.white).gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            var shadow = Label(_canvas, "shadowed", Color.white).gameObject.AddComponent<Shadow>();
            shadow.effectColor = Color.black;

            CollectionAssert.AreEqual(new[] { "shadowed" }, ToCheck());
        }

        [Test]
        public void ADisabledButtonsLabel_NeedsOnlyThree()
        {
            var button = Panel(Dark).AddComponent<Button>();
            button.targetGraphic = button.GetComponent<Image>();
            var colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.interactable = false;
            Label(button.gameObject, "label", new Color32(110, 110, 110, 255));

            Assert.IsEmpty(Low());
        }
    }
}
