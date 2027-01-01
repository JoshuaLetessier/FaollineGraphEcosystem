using System;
using System.IO;
using System.Linq;
using Faolline.Accessibility.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Faolline.Graph.Dialogue.UI.Tests
{
    /// <summary>The audit measures the choices and history entries the UI Toolkit views create during play.</summary>
    public class DialogueTextCreatorTests
    {
        private const string Folder = "Assets/__DialogueTextTests";
        private string _recordPath;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.CreateFolder("Assets", "__DialogueTextTests");
            _recordPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
            File.Delete(_recordPath);
        }

        // The view and the backlog sit on another object than the document.
        private AuditGroup Run(UIToolkitDialogueView.ChoiceDisplayMode mode)
        {
            File.WriteAllText(Folder + "/doc.uss",
                "#choices-container { font-size: 40px; } .dialogue-choice { font-size: 9px; } .dialogue-backlog-entry { font-size: 10px; }");
            AssetDatabase.ImportAsset(Folder + "/doc.uss");
            File.WriteAllText(Folder + "/doc.uxml",
                "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\"><Style src=\"doc.uss\" />" +
                "<ui:VisualElement name=\"choices-container\" /><ui:VisualElement name=\"dialogue-backlog\" /></ui:UXML>");
            AssetDatabase.ImportAsset(Folder + "/doc.uxml");
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            AssetDatabase.CreateAsset(panel, Folder + "/panel.asset");

            var go = new GameObject("Screen");
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "/doc.uxml");
            var logic = new GameObject("Logic");
            logic.transform.SetParent(go.transform);
            var view = new SerializedObject(logic.AddComponent<UIToolkitDialogueView>());
            view.FindProperty("document").objectReferenceValue = document;
            view.FindProperty("choiceMode").enumValueIndex = (int)mode;
            view.ApplyModifiedPropertiesWithoutUndo();
            var backlog = new SerializedObject(logic.AddComponent<UIToolkitDialogueBacklog>());
            backlog.FindProperty("document").objectReferenceValue = document;
            backlog.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(go, Folder + "/Screen.prefab");
            Object.DestroyImmediate(go);

            var record = new AuditRecord(_recordPath) { Screen = AuditScreen.Console };
            using var context = new AuditContext(new[] { Folder });
            var group = Auditor.Run(context, record, new IAccessibilityCheck[] { new SmallDocumentTextCheck() })[0];
            Assert.IsNull(group.Error);
            return group;
        }

        [Test]
        public void ChoicesAndHistoryEntries_CreatedDuringPlay_AreMeasured()
        {
            var found = Run(UIToolkitDialogueView.ChoiceDisplayMode.Dynamic).Findings;

            CollectionAssert.AreEquivalent(new[] { "choice", "history entry" },
                found.Select(f => f.Place.Split('/').Last()));
            StringAssert.Contains("9 px", found.Single(f => f.Place.EndsWith("/choice")).Message);
        }

        [Test]
        public void WithChoicesInSlots_NoneIsCreated()
        {
            var found = Run(UIToolkitDialogueView.ChoiceDisplayMode.Slots).Findings;

            CollectionAssert.AreEqual(new[] { "history entry" }, found.Select(f => f.Place.Split('/').Last()));
        }
    }
}
