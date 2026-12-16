using System;
using Faolline.GraphCore;
using Faolline.GraphDialogue.Editor;
using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphDialogue.Tests
{
    /// <summary>A dialogue saved in a throwaway folder, with in-memory tables, for the views of its texts and voices.</summary>
    public abstract class DialogueLinesFixture
    {
        private string _language;
        private string _root;

        internal FakeTableStore Store { get; private set; }
        internal LocalizedLineTable Lines { get; private set; }
        protected DialogueGraph Graph { get; private set; }
        protected LocalizationSettingsAsset Settings { get; private set; }

        [SetUp]
        public void SetUpLines()
        {
            _language = LineLanguage.Current;
            LineLanguage.Current = string.Empty;
            var id = Guid.NewGuid().ToString("N").Substring(0, 8);
            _root = "Assets/__GDLinesTest_" + id;
            AssetDatabase.CreateFolder("Assets", "__GDLinesTest_" + id);

            Graph = ScriptableObject.CreateInstance<DialogueGraph>();
            AddLine("a", "Hello", "Ann");
            AddLine("b", "Goodbye", "Bob");
            AssetDatabase.CreateAsset(Graph, $"{_root}/Dialogue{id}.asset");

            Settings = ScriptableObject.CreateInstance<LocalizationSettingsAsset>();
            SetSetting("_mode", (int)LocalizationMode.UnityLocalization);
            SetSetting("_unityTableMode", (int)UnityTableMode.Both);

            Store = new FakeTableStore();
            Lines = new LocalizedLineTable(Graph, DialogueLocalizationKeys.ForLine, Settings, Store, Build);
            Build();
            Lines.Reload();
        }

        [TearDown]
        public void TearDownLines()
        {
            LineLanguage.Current = _language;
            AssetDatabase.DeleteAsset(_root);
            UnityEngine.Object.DestroyImmediate(Settings);
        }

        protected void SetSetting(string field, int value)
        {
            var settings = new SerializedObject(Settings);
            settings.FindProperty(field).intValue = value;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        protected void Build()
        {
            Create(TableKind.Text, "Text");
            if (Settings.GeneratesAssetTables) Create(TableKind.Asset, "Audio");
        }

        private void Create(TableKind kind, string suffix)
        {
            var name = $"{Graph.name}_{suffix}";
            if (Store.Find(kind, name) == null) Store.Create(kind, name, null, null);
        }

        protected DialogueLineNodeData AddLine(string id, string text, string speaker)
        {
            var line = new DialogueLineNodeData { Id = id, NodeType = DialogueLineNodeData.NodeTypeId, Title = text, SpeakerKey = speaker };
            Graph.AddNode(line);
            return line;
        }

        protected BaseNodeData Line(string id)
        {
            foreach (var node in Graph.Nodes) if (node.Id == id) return node;
            return null;
        }

        protected AudioClip Clip(string name)
        {
            var clip = AudioClip.Create(name, 8, 1, 8000, false);
            AssetDatabase.CreateAsset(clip, $"{_root}/{name}.asset");
            return clip;
        }
    }
}
