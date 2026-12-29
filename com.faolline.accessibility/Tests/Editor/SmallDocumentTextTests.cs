using System;
using System.IO;
using System.Linq;
using Faolline.Accessibility.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Faolline.Accessibility.Tests
{
    /// <summary>The size of UI Toolkit texts. The panels have no theme, so no font: the ratio is 1.</summary>
    public class SmallDocumentTextTests
    {
        private const string Folder = "Assets/__DocumentTextTests";
        private AuditRecord _record;
        private string _recordPath;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.CreateFolder("Assets", "__DocumentTextTests");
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

        private AuditGroup Run()
        {
            using var context = new AuditContext(new[] { Folder });
            return Auditor.Run(context, _record, new IAccessibilityCheck[] { new SmallDocumentTextCheck() })[0];
        }

        private static string Messages(AuditGroup group)
        {
            Assert.IsNull(group.Error);
            return string.Join("\n", group.Findings.Select(f => f.Message + " " + f.Advice));
        }

        [Test]
        public void ATextUnderTheMinimum_IsFound_WhereverItsSizeComesFrom()
        {
            var tree = Document(
                "<ui:Label name=\"small\" text=\"a\" class=\"small\" />" +
                "<ui:Label name=\"big\" text=\"b\" class=\"big\" />" +
                "<ui:VisualElement class=\"small\"><ui:Label name=\"inherited\" text=\"c\" /></ui:VisualElement>" +
                "<ui:Label name=\"inline\" text=\"d\" style=\"font-size: 8px;\" />" +
                "<ui:VisualElement style=\"scale: 0.5 0.5;\"><ui:Label name=\"scaled\" text=\"e\" class=\"big\" /></ui:VisualElement>" +
                "<ui:Label name=\"hidden\" text=\"f\" class=\"small\" style=\"display: none;\" />",
                ".small { font-size: 12px; } .big { font-size: 40px; }");
            Prefab(tree, Panel());

            var group = Run();
            var messages = Messages(group);

            CollectionAssert.AreEquivalent(new[] { "small", "inherited", "inline", "scaled", "hidden" },
                group.Findings.Select(f => f.Place.Split('/').Last()), messages);
            StringAssert.Contains("12 px", messages);
            StringAssert.Contains("26", messages);
            Assert.IsTrue(group.Findings.All(f => f.AssetPath == Folder + "/doc.uxml"), "the text to open");
        }

        [Test]
        public void TheSizeJudged_FollowsThePanelScaling_AndTheScreenChosen()
        {
            Prefab(Document("<ui:Label name=\"t\" text=\"a\" style=\"font-size: 12px;\" />"), Panel(p =>
            {
                p.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                p.referenceResolution = new Vector2Int(960, 540);
            }));

            StringAssert.Contains("24 px", Messages(Run()));
            StringAssert.Contains("13", Messages(Run()), "the font size to set");

            _record.Screen = AuditScreen.Pc;
            Assert.AreEqual(0, Run().Findings.Count);
        }

        [Test]
        public void ATextThatShrinksToFit_IsJudgedAtItsSmallestSize()
        {
            Prefab(Document("<ui:Label name=\"t\" text=\"a\" class=\"fit\" />",
                ".fit { font-size: 40px; -unity-text-auto-size: best-fit 10px 40px; }"), Panel());

            StringAssert.Contains("10 px", Messages(Run()));
        }

        [Test]
        public void TheSameDocumentTwice_IsReportedOnce_AndWithoutPanelSettingsNothingShows()
        {
            var tree = Document("<ui:Label name=\"t\" text=\"a\" style=\"font-size: 8px;\" /><ui:Button name=\"b\" />");
            var panel = Panel();
            Prefab(tree, panel);
            Prefab(tree, panel, "Other");
            Prefab(tree, null, "Nowhere");

            var group = Run();

            Assert.AreEqual(2, group.Findings.Count, Messages(group));
        }

        [Test]
        public void AnEmptyLabelOfTheGame_IsJudged_AndTheEmptyPartOfAControlIsNot()
        {
            Prefab(Document("<ui:Label name=\"empty\" style=\"font-size: 8px;\" />" +
                            "<ui:TextField name=\"field\" style=\"font-size: 8px;\" />"), Panel());

            var group = Run();

            CollectionAssert.AreEqual(new[] { "empty" }, group.Findings.Select(f => f.Place), Messages(group));
        }

        [Test]
        public void TheEmptyInsideOfAField_IsNotReportedAsNotFollowingEither()
        {
            Prefab(Document("<ui:TextField /><ui:TextField />"), Panel(), add: go => go.AddComponent<ToolkitReadingApplier>());

            using var context = new AuditContext(new[] { Folder });
            var group = Auditor.Run(context, _record, new IAccessibilityCheck[] { new InterfaceDocumentCheck() })[0];

            Assert.AreEqual(0, group.Findings.Count, Messages(group));
        }

        [Test]
        public void ForATextThatShrinksToFit_TheSmallestSizeIsTheOneJudged_AndToRaise()
        {
            Prefab(Document("<ui:Label name=\"low\" text=\"a\" class=\"low\" /><ui:Label name=\"high\" text=\"b\" class=\"high\" />",
                ".low { font-size: 40px; -unity-text-auto-size: best-fit 10px 40px; }" +
                ".high { font-size: 12px; -unity-text-auto-size: best-fit 30px 60px; }"), Panel());

            var group = Run();

            Assert.AreEqual(1, group.Findings.Count, Messages(group));
            StringAssert.Contains("-unity-text-auto-size", group.Findings[0].Advice);
        }

        [Test]
        public void TwoTextsOfTheSameName_AreToldApart()
        {
            Prefab(Document("<ui:Label name=\"value\" text=\"a\" style=\"font-size: 8px;\" />" +
                            "<ui:Label name=\"value\" text=\"b\" style=\"font-size: 8px;\" />"), Panel());

            CollectionAssert.AreEquivalent(new[] { "value", "value#1" }, Run().Findings.Select(f => f.Place));
        }

        [Test]
        public void ADocumentInsideAnother_TakesItsStylesAndItsPanel()
        {
            var child = Document("<ui:Label name=\"inside\" text=\"a\" />");
            AssetDatabase.MoveAsset(Folder + "/doc.uxml", Folder + "/child.uxml");
            var parent = Document("", ".unity-label { font-size: 8px; }");
            var panel = Panel();
            Prefab(parent, panel, "Parent", go =>
            {
                var inner = new GameObject("Inner");
                inner.transform.SetParent(go.transform);
                inner.AddComponent<UIDocument>().visualTreeAsset = child;
            });

            var group = Run();

            CollectionAssert.AreEqual(new[] { "inside" }, group.Findings.Select(f => f.Place), Messages(group));
            StringAssert.Contains("8 px", group.Findings[0].Message);
        }

        [Test]
        public void WhatASceneAddsToAPrefab_IsReportedInTheScene()
        {
            Prefab(null, Panel());
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Screen.prefab"), scene);
            var view = new SerializedObject(instance.AddComponent<CaptionView>());
            view.FindProperty("fontSize").floatValue = 14f;
            view.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, Folder + "/level.unity");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var open = SceneManager.GetActiveScene();
            var before = (open.isDirty, open.rootCount);

            var group = Run();

            CollectionAssert.AreEqual(new[] { Folder + "/level.unity" }, group.Findings.Select(f => f.AssetPath), Messages(group));
            Assert.AreEqual(before, (open.isDirty, open.rootCount), "the scene being edited is left alone");
        }

        [Test]
        public void TheTextsMadeDuringPlay_AreNamedInTheChosenLanguage()
        {
            Prefab(null, Panel(), add: go => go.AddComponent<CaptionView>());
            _record.Screen = AuditScreen.Mobile;
            _record.MobileDpi = 400f;
            var english = Run().Findings.Single().Place;
            var chosen = Tr.Override;
            try
            {
                Tr.Override = true;
                var finding = Run().Findings.Single();
                StringAssert.Contains("sous-titre", finding.Message);
                Assert.AreEqual(english, finding.Place, "what was set aside stays so");
            }
            finally { Tr.Override = chosen; }
        }

        [Test]
        public void TheProportionsOfAFontFile_Count()
        {
            var ratio = SmallDocumentTextCheck.BodyRatio(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

            Assert.Greater(ratio, 1f);
            Assert.Less(ratio, 1.6f);
        }

        [Test]
        public void ACaptionViewTooSmall_IsFound()
        {
            var panel = Panel();
            Prefab(null, panel, "Captions", go =>
            {
                var view = new SerializedObject(go.AddComponent<CaptionView>());
                view.FindProperty("fontSize").floatValue = 14f;
                view.ApplyModifiedPropertiesWithoutUndo();
            });
            Prefab(null, panel, "Fine", go => go.AddComponent<CaptionView>());

            var group = Run();

            Assert.AreEqual(1, group.Findings.Count, Messages(group));
            Assert.AreEqual(Folder + "/Captions.prefab", group.Findings[0].AssetPath);
            StringAssert.Contains("14 px", group.Findings[0].Message);
        }
    }
}
