using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Faolline.Accessibility;
using Faolline.Accessibility.Editor;
using Faolline.Graph.Dialogue;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;
using Selectable = UnityEngine.UI.Selectable;
using Object = UnityEngine.Object;

namespace Faolline.Graph.Dialogue.UI.Tests
{
    /// <summary>High contrast of the dialogue views, and the contrast audit on the shipped sample.</summary>
    public class DialogueContrastTests
    {
        private const string Folder = "Assets/__DialogueContrastTests";
        private Func<bool> _system;
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            _system = SystemContrast.Supplied;
            SystemContrast.Supplied = () => false;
            ReadingSettings.Current.ResetToDefaults();
            AssetDatabase.CreateFolder("Assets", "__DialogueContrastTests");
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
            AssetDatabase.DeleteAsset(Folder);
            ReadingSettings.Current.ResetToDefaults();
            SystemContrast.Supplied = _system;
        }

        private static string Sample([CallerFilePath] string here = "")
            => Path.Combine(Path.GetDirectoryName(here), "../../../Samples~/DialogueUI/UIToolkit");

        private static (VisualTreeAsset tree, PanelSettings panel) ImportSample()
        {
            foreach (var file in new[] { "DialogueView.uss", "DialogueView.uxml" })
                File.Copy(Path.Combine(Sample(), file), $"{Folder}/{file}");
            File.WriteAllText(Folder + "/theme.tss", "@import url(\"unity-theme://default\");");
            AssetDatabase.Refresh();
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Folder + "/theme.tss");
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            AssetDatabase.CreateAsset(panel, Folder + "/panel.asset");
            return (AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "/DialogueView.uxml"), panel);
        }

        private static ChoiceStep Choices()
            => new ChoiceStep("c", new System.Collections.Generic.List<ChoiceOption>
            {
                new ChoiceOption("a", "A", true), new ChoiceOption("b", "B", false)
            });

        [Test]
        public void TheSample_StandsOut_AsImported()
        {
            var (tree, panel) = ImportSample();
            var go = new GameObject("Dialogue");
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = tree;
            var view = new SerializedObject(go.AddComponent<UIToolkitDialogueView>());
            view.FindProperty("document").objectReferenceValue = document;
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(go, Folder + "/Dialogue.prefab");
            Object.DestroyImmediate(go);

            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            using var context = new AuditContext(new[] { Folder });
            var groups = Auditor.Run(context, new AuditRecord(path), new IAccessibilityCheck[]
                { new LowDocumentContrastCheck(), new UncheckedDocumentContrastCheck() });
            File.Delete(path);

            Assert.IsEmpty(string.Join("\n", groups.SelectMany(g => g.Findings).Select(f => f.Message)));
            Assert.IsTrue(groups.All(g => g.Error == null));
        }

        [Test]
        public void InHighContrast_EveryTextOfTheViewReachesSeven()
        {
            var (tree, panel) = ImportSample();
            _go = new GameObject("view");
            var document = _go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            var root = document.rootVisualElement;
            tree.CloneTree(root);
            var view = _go.AddComponent<UIToolkitDialogueView>();
            var line = root.Q<Label>("line-text");
            var speaker = root.Q<Label>("speaker-name");
            view.ConfigureForTest(root, line, speaker, root.Q("choices-container"),
                UIToolkitDialogueView.ChoiceDisplayMode.Dynamic);
            ReadingSettings.Current.HighContrast = true;

            view.ShowLine(new LineStep("l", "npc", "NPC", "Hello", "neutral"));
            Resolve(root);
            AssertSeven(line);
            AssertSeven(speaker);

            view.ShowChoices(Choices());
            Resolve(root);
            foreach (var button in root.Query<Button>().ToList()) AssertSeven(button);

            ReadingSettings.Current.HighContrast = false;
            Resolve(root);
            Assert.IsFalse(root.ClassListContains(ToolkitContrast.OnClass));
        }

        [Test]
        public void TheCanvasView_GoesWhiteOnBlack_AndGetsItsColoursBack()
        {
            _go = new GameObject("canvas", typeof(Canvas));
            var line = new GameObject("line", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            line.transform.SetParent(_go.transform, false);
            line.color = Color.grey;
            var view = _go.AddComponent<CanvasDialogueView>();
            view.ConfigureForTest(line, null, null, null);
            view.ShowLine(new LineStep("l", "", "", "Hello", "neutral"));

            ReadingSettings.Current.HighContrast = true;

            Assert.AreEqual(Color.white, line.color);
            var backing = _go.GetComponentsInChildren<UnityEngine.UI.Image>().Single();
            Assert.AreEqual(Color.black, backing.color);
            Assert.Less(backing.transform.GetSiblingIndex(), line.transform.GetSiblingIndex());

            ReadingSettings.Current.HighContrast = false;

            Assert.AreEqual(Color.grey, line.color);
            Assert.IsFalse(backing.enabled);
        }

        [Test]
        public void WithoutANamedPanel_TheParentOfTheLineIsNotPaintedBlack()
        {
            _go = new GameObject("view");
            var view = _go.AddComponent<UIToolkitDialogueView>();
            var screen = new VisualElement();
            var line = new Label();
            screen.Add(line);
            view.ConfigureForTest(screen, line, null, null, UIToolkitDialogueView.ChoiceDisplayMode.Dynamic);
            ReadingSettings.Current.HighContrast = true;

            view.ShowLine(new LineStep("l", "", "", "Hello", "neutral"));

            Assert.AreEqual(StyleKeyword.Null, screen.style.backgroundColor.keyword);
            Assert.AreEqual(Color.black, line.style.backgroundColor.value);

            ReadingSettings.Current.HighContrast = false;
            Assert.AreEqual(StyleKeyword.Null, line.style.backgroundColor.keyword);
        }

        [Test]
        public void TheCanvasView_LeavesNoBackingAfterTheDialogue_NorBehindANameThatIsNotThere()
        {
            var (view, _, _) = CanvasView();
            ReadingSettings.Current.HighContrast = true;

            view.ShowLine(new LineStep("l", "", "", "Hello", "neutral"));
            Assert.AreEqual(1, _go.GetComponentsInChildren<UnityEngine.UI.Image>().Count(i => i.enabled), "the line only");

            view.HideAll();
            Assert.AreEqual(0, _go.GetComponentsInChildren<UnityEngine.UI.Image>().Count(i => i.enabled));
        }

        [TestCase(Selectable.Transition.None)]
        [TestCase(Selectable.Transition.SpriteSwap)]
        public void ACanvasChoiceWithoutTint_StaysReadable(Selectable.Transition transition)
        {
            var (view, button, label) = CanvasView();
            button.transition = transition;
            ReadingSettings.Current.HighContrast = true;

            view.ShowChoices(Choices());

            Assert.AreEqual(Color.white, label.color);
            Assert.AreEqual(Color.black, button.targetGraphic.color);
        }

        [Test]
        public void ACanvasChoiceThatIsOnlyItsText_GetsABacking_AndStaysWhite()
        {
            var (view, button, label) = CanvasView();
            button.targetGraphic = label;
            ReadingSettings.Current.HighContrast = true;

            view.ShowChoices(Choices());

            Assert.AreEqual(Color.white, label.color);
            Assert.AreEqual(Color.white, button.colors.normalColor);
            Assert.IsTrue(button.GetComponentsInChildren<UnityEngine.UI.Image>()
                .Concat(button.transform.parent.GetComponentsInChildren<UnityEngine.UI.Image>())
                .Any(i => i.enabled && i.color == Color.black));
        }

        [Test]
        public void TheCanvasHistory_GoesWhiteOnBlack_AndBack()
        {
            _go = new GameObject("history", typeof(Canvas));
            var content = new GameObject("content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(_go.transform, false);
            var panel = content.gameObject.AddComponent<UnityEngine.UI.Image>();
            panel.color = Color.blue;
            var template = new GameObject("entry", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            template.transform.SetParent(_go.transform, false);
            template.color = Color.yellow;
            var history = _go.AddComponent<CanvasDialogueBacklog>();
            history.ConfigureForTest(null, content, template);
            ReadingSettings.Current.HighContrast = true;

            typeof(CanvasDialogueBacklog).GetMethod("AddEntry", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(history, new object[] { new LineStep("l", "", "A", "B", "neutral") });
            var entry = content.GetComponentInChildren<TextMeshProUGUI>();

            Assert.AreEqual(Color.white, entry.color);
            Assert.AreEqual(Color.black, panel.color);

            ReadingSettings.Current.HighContrast = false;
            Assert.AreEqual(Color.yellow, entry.color);
            Assert.AreEqual(Color.blue, panel.color);
        }

        [Test]
        public void ASpeakerColourTooDark_IsReportedWithItsName()
        {
            var speaker = ScriptableObject.CreateInstance<Speaker>();
            speaker.NameColor = new Color(0.1f, 0.1f, 0.4f);
            AssetDatabase.CreateAsset(speaker, Folder + "/Sombre.asset");
            _go = new GameObject("canvas", typeof(Canvas));
            _go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var panel = new GameObject("panel", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>();
            panel.transform.SetParent(_go.transform, false);
            panel.color = Color.black;
            panel.rectTransform.sizeDelta = new Vector2(600f, 300f);
            var name = new GameObject("name", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            name.transform.SetParent(panel.transform, false);
            var view = new SerializedObject(_go.AddComponent<CanvasDialogueView>());
            view.FindProperty("speakerText").objectReferenceValue = name;
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(_go, Folder + "/Canvas.prefab");

            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            using var context = new AuditContext(new[] { Folder });
            var group = Auditor.Run(context, new AuditRecord(path), Auditor.Checks().Where(c => c.GetType().Name == "LowCanvasContrastCheck").ToList())[0];
            File.Delete(path);

            StringAssert.Contains("(Sombre)", string.Join("\n", group.Findings.Select(f => f.Message)));
        }

        private (CanvasDialogueView view, UnityEngine.UI.Button button, TextMeshProUGUI label) CanvasView()
        {
            _go = new GameObject("canvas", typeof(Canvas));
            TextMeshProUGUI Text(string name, Transform parent)
            {
                var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                text.transform.SetParent(parent, false);
                return text;
            }
            var line = Text("line", _go.transform);
            var speaker = Text("speaker", _go.transform);
            var choices = new GameObject("choices", typeof(RectTransform));
            choices.transform.SetParent(_go.transform, false);
            var go = new GameObject("button", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(choices.transform, false);
            var button = go.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = go.GetComponent<UnityEngine.UI.Image>();
            var label = Text("label", go.transform);
            var view = _go.AddComponent<CanvasDialogueView>();
            view.ConfigureForTest(line, speaker, choices, new System.Collections.Generic.List<UnityEngine.UI.Button> { button });
            return (view, button, label);
        }

        private static void Resolve(VisualElement root)
            => root.panel.GetType().GetMethod("ValidateLayout",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null)
                .Invoke(root.panel, null);

        private static void AssertSeven(TextElement element)
        {
            var background = element.resolvedStyle.backgroundColor;
            Assert.AreEqual(1f, background.a, $"{element.name} {element.text} has an opaque background");
            Assert.GreaterOrEqual(ContrastRatio.Of(element.resolvedStyle.color, background), 7f, element.text);
            for (VisualElement e = element; e != null; e = e.hierarchy.parent)
                Assert.AreEqual(1f, e.resolvedStyle.opacity, $"{element.text} is not faded");
        }
    }
}
