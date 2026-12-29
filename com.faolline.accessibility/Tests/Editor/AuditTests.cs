using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Faolline.Accessibility.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Faolline.Accessibility.Tests
{
    public class AuditTests
    {
        private const string Folder = "Assets/__AuditTests";
        private string _recordPath;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.CreateFolder("Assets", "__AuditTests");
            _recordPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
            File.Delete(_recordPath);
        }

        private static AudioClip Sound(string name)
        {
            var clip = AudioClip.Create(name, 8, 1, 8000, false);
            AssetDatabase.CreateAsset(clip, $"{Folder}/{name}.asset");
            return clip;
        }

        private sealed class Fails : IAccessibilityCheck
        {
            public string Title => "Fails";
            public string Guideline => "XAG 0";
            public string Hinders => "nobody";
            public void Run(AuditContext context, List<AuditFinding> findings) => throw new InvalidOperationException("broken");
        }

        private static AuditGroup Run(IAccessibilityCheck check, AuditRecord record, params string[] roots)
        {
            using var context = new AuditContext(roots);
            return Auditor.Run(context, record, new[] { check })[0];
        }

        [Test]
        public void ASoundWithoutCaption_IsFound_UnlessDescribedOrSilent()
        {
            var described = Sound("described");
            Sound("forgotten");
            Sound("click");
            var catalogue = ScriptableObject.CreateInstance<CaptionCatalogue>();
            var entry = new CaptionEntry { text = "Door" };
            entry.sounds.Add(described);
            catalogue.entries.Add(entry);
            AssetDatabase.CreateAsset(catalogue, Folder + "/captions.asset");
            var record = new AuditRecord(_recordPath);
            record.SetSilent(Folder + "/click.asset", true);

            var group = Run(new CaptionlessSoundCheck(), record, Folder);

            CollectionAssert.AreEqual(new[] { Folder + "/forgotten.asset" }, group.Findings.Select(f => f.AssetPath));
            StringAssert.Contains("forgotten", group.Findings[0].Message);
        }

        [Test]
        public void ASilentFolder_SilencesItsSounds()
        {
            Sound("a");
            var record = new AuditRecord(_recordPath);
            record.SetSilent(Folder, true);
            Assert.AreEqual(0, Run(new CaptionlessSoundCheck(), record, Folder).Findings.Count);
        }

        [Test]
        public void ASetAsideFinding_StaysSo_AfterReloadAndMove_AndCanBeRestored()
        {
            Sound("a");
            var record = new AuditRecord(_recordPath);
            var finding = Run(new CaptionlessSoundCheck(), record, Folder).Findings[0];
            record.SetAside(finding, "ambient noise");

            AssetDatabase.MoveAsset(Folder + "/a.asset", Folder + "/moved.asset");
            var reloaded = new AuditRecord(_recordPath);
            var group = Run(new CaptionlessSoundCheck(), reloaded, Folder);

            Assert.AreEqual(0, group.Findings.Count);
            Assert.AreEqual(1, group.SetAside);
            Assert.AreEqual("ambient noise", reloaded.SetAsideFindings.Single().reason);
            reloaded.Restore(reloaded.SetAsideFindings.Single().key);
            Assert.AreEqual(1, Run(new CaptionlessSoundCheck(), reloaded, Folder).Findings.Count);
        }

        [Test]
        public void SeveralFindings_AreSetAsideAtOnce()
        {
            Sound("a");
            Sound("b");
            var record = new AuditRecord(_recordPath);
            record.SetAside(Run(new CaptionlessSoundCheck(), record, Folder).Findings, "ambient noise");

            Assert.AreEqual(2, new AuditRecord(_recordPath).SetAsideFindings.Count);
        }

        [Test]
        public void ManualChecks_AreSaved_AndCountedApart()
        {
            var record = new AuditRecord(_recordPath);
            var first = ManualChecks.All[0];
            record.SetManual(first.Id, true, "checked on the menus");

            var reloaded = new AuditRecord(_recordPath);
            Assert.IsTrue(reloaded.IsDone(first.Id));
            Assert.AreEqual("checked on the menus", reloaded.Note(first.Id));
            Assert.AreEqual(ManualChecks.All.Count - 1, reloaded.ManualLeft);
        }

        [Test]
        public void AFailingCheck_ShowsItsError()
        {
            var group = Run(new Fails(), new AuditRecord(_recordPath), Folder);
            StringAssert.Contains("broken", group.Error);
        }

        [Test]
        public void ACaptionListedTwiceOrTooLong_IsFound()
        {
            var clip = Sound("door");
            var catalogue = ScriptableObject.CreateInstance<CaptionCatalogue>();
            foreach (var text in new[] { "Door", new string('a', 30) + " " + new string('b', 30) + " " + new string('c', 30) })
            {
                var entry = new CaptionEntry { text = text };
                entry.sounds.Add(clip);
                catalogue.entries.Add(entry);
            }
            AssetDatabase.CreateAsset(catalogue, Folder + "/captions.asset");

            var group = Run(new CaptionCatalogueCheck(), new AuditRecord(_recordPath), Folder);
            // Catalogues are read over the whole project, which may have its own.
            Assert.AreEqual(2, group.Findings.FindAll(f => f.AssetPath.StartsWith(Folder)).Count);
        }

        [Test]
        public void ACanvasTextThatDoesNotFollow_IsFound()
        {
            var root = new GameObject("menu", typeof(Canvas));
            new GameObject("plain", typeof(TextMeshProUGUI)).transform.SetParent(root.transform);
            new GameObject("readable", typeof(TextMeshProUGUI), typeof(ReadableText)).transform.SetParent(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "/menu.prefab");
            Object.DestroyImmediate(root);

            var group = Run(new CanvasTextCheck(), new AuditRecord(_recordPath), Folder);

            Assert.AreEqual(1, group.Findings.Count);
            StringAssert.Contains("plain", group.Findings[0].Message);
        }

        private static void SaveCanvas(string name, float referenceHeight, params (string name, float size, bool autoSize)[] texts)
        {
            var root = new GameObject(name, typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            // A canvas added by code is in the world.
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(referenceHeight * 16f / 9f, referenceHeight);
            foreach (var (textName, size, autoSize) in texts)
            {
                var text = new GameObject(textName, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                text.transform.SetParent(root.transform, false);
                text.fontSize = size;
                if (!autoSize) continue;
                text.enableAutoSizing = true;
                text.fontSizeMin = 8f;
                text.fontSizeMax = size;
            }
            PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        private AuditGroup RunSizes(AuditScreen screen)
        {
            var record = new AuditRecord(_recordPath) { Screen = screen };
            return Run(new SmallCanvasTextCheck(), record, Folder);
        }

        [Test]
        public void ATextUnderTheMinimum_IsFound_WithItsSizeOnScreen()
        {
            SaveCanvas("menu", 1080f, ("small", 12f, false), ("large", 30f, false), ("shrinks", 30f, true));

            var group = RunSizes(AuditScreen.Pc);

            CollectionAssert.AreEquivalent(new[] { "menu/small", "menu/shrinks" }, group.Findings.Select(f => f.Place));
            StringAssert.Contains("18", group.Findings[0].Message);
        }

        [Test]
        public void TheSizeJudged_IsTheOneOnScreen_ForTheScreenChosen()
        {
            SaveCanvas("large design", 2160f, ("halved", 30f, false));
            SaveCanvas("menu", 1080f, ("middle", 20f, false));

            CollectionAssert.AreEqual(new[] { "large design/halved" }, RunSizes(AuditScreen.Pc).Findings.Select(f => f.Place));
            Assert.AreEqual(2, RunSizes(AuditScreen.Console).Findings.Count);
        }

        [Test]
        public void TheScreen_FollowsTheBuildTarget_ThenTheChoiceMade()
        {
            Assert.AreEqual(AuditScreen.Console, AuditScreens.For(BuildTarget.PS5));
            Assert.AreEqual(AuditScreen.Mobile, AuditScreens.For(BuildTarget.Android));
            Assert.AreEqual(AuditScreen.Pc, AuditScreens.For(BuildTarget.StandaloneWindows64));
            Assert.AreEqual(72f, AuditScreens.Minimum(AuditScreen.Mobile, 400f));

            var record = new AuditRecord(_recordPath) { Screen = AuditScreen.Mobile, MobileDpi = 300f };
            var reloaded = new AuditRecord(_recordPath);
            Assert.AreEqual(AuditScreen.Mobile, reloaded.Screen);
            Assert.AreEqual(300f, reloaded.MobileDpi);
        }

        [Test]
        public void AnInterfaceDocument_IsCheckedForTheApplierAndTheMarks()
        {
            File.WriteAllText(Folder + "/screen.uxml",
                "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\">" +
                "<ui:Label name=\"plain\" text=\"a\"/>" +
                "<ui:VisualElement class=\"a11y-text\"><ui:Label name=\"inside\" text=\"b\"/></ui:VisualElement>" +
                "</ui:UXML>");
            AssetDatabase.ImportAsset(Folder + "/screen.uxml");
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "/screen.uxml");
            var bare = new GameObject("bare");
            bare.AddComponent<UIDocument>().visualTreeAsset = uxml;
            PrefabUtility.SaveAsPrefabAsset(bare, Folder + "/bare.prefab");
            Object.DestroyImmediate(bare);
            var applied = new GameObject("applied");
            applied.AddComponent<UIDocument>().visualTreeAsset = uxml;
            applied.AddComponent<ToolkitReadingApplier>();
            PrefabUtility.SaveAsPrefabAsset(applied, Folder + "/applied.prefab");
            Object.DestroyImmediate(applied);

            var messages = Run(new InterfaceDocumentCheck(), new AuditRecord(_recordPath), Folder)
                .Findings.Select(f => f.Message).ToList();

            Assert.AreEqual(2, messages.Count, string.Join("\n", messages));
            Assert.AreEqual(1, messages.Count(m => m.Contains("bare")));
            Assert.AreEqual(1, messages.Count(m => m.Contains("plain")));
        }

        [Test]
        public void AHeldCommand_IsListed()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = asset.AddActionMap("game");
            map.AddAction("sprint", InputActionType.Button, "<Keyboard>/shift", interactions: "Hold");
            map.AddAction("jump", InputActionType.Button, "<Keyboard>/space");
            File.WriteAllText(Folder + "/controls.inputactions", asset.ToJson());
            AssetDatabase.ImportAsset(Folder + "/controls.inputactions");
            Object.DestroyImmediate(asset);

            var group = Run(new HeldCommandCheck(), new AuditRecord(_recordPath), Folder);

            Assert.AreEqual(1, group.Findings.Count);
            StringAssert.Contains("sprint", group.Findings[0].Message);
        }
    }
}
