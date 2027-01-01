using Faolline.GraphLocalization.Tests;
using Faolline.GraphLocalization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Faolline.GraphLocalization.Editor;
using Faolline.GraphLocalization.Unity.Editor;
using Faolline.Graph;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

using Faolline.Graph.Localization.Editor;

namespace Faolline.Graph.Localization.Tests
{
    /// <summary>The texts and voices of a graph's nodes, against each of Unity's localization systems.</summary>
    public abstract class LineTableContract : TableStoreFixture
    {
        private LocalizedTestGraph _graph;
        private LocalizationSettingsAsset _settings;

        private LocalizedLineTable Lines(UnityTableMode mode, params string[] lines)
        {
            _graph = ScriptableObject.CreateInstance<LocalizedTestGraph>();
            foreach (var line in lines) _graph.AddNode(new EndNodeData { Id = line, NodeType = EndNodeData.NodeTypeId, Title = line + " title" });
            AssetDatabase.CreateAsset(_graph, $"{Root}/Lines{Lib}.asset");

            _settings = ScriptableObject.CreateInstance<LocalizationSettingsAsset>();
            AssetDatabase.CreateAsset(_settings, $"{Root}/GraphSettings.asset");
            var settings = new SerializedObject(_settings);
            settings.FindProperty("_mode").intValue = (int)LocalizationMode.UnityLocalization;
            settings.FindProperty("_unityTableMode").intValue = (int)mode;
            settings.FindProperty("_unitySourceLocale").stringValue = Source;
            settings.ApplyModifiedProperties();

            return new LocalizedLineTable(_graph, n => n.Id, _settings, Store, () =>
            {
                var keys = _graph.Nodes.Select(n => (n.Id, n.Title, (int)_graph.LocalizationFlags.GetFlags(n.Id))).ToArray();
                TableBuild.Sync(Store, Lib, Graph(_graph.name, keys), LocaleValidationMode.Permissive, true,
                    _settings.GeneratesAssetTables, Source, Collections);
            });
        }

        private BaseNodeData Node(string id) => _graph.Nodes.First(n => n.Id == id);

        [Test]
        public void Lines_AreBuiltOnDemand_ThenTranslated()
        {
            var lines = Lines(UnityTableMode.Both, "a");
            Assert.IsNotNull(lines.Problem);
            Assert.IsTrue(lines.CanBuild);

            lines.Build();

            Assert.IsNull(lines.Problem);
            CollectionAssert.AreEqual(Store.LocaleCodes, lines.Locales);
            Assert.AreEqual(Source, lines.SourceLocale);
            Assert.AreEqual("a title", lines.GetText(Source, Node("a")));
            Assert.AreEqual(LocalizedLineStatus.MissingText, lines.GetStatus(Other, Node("a")));

            lines.SetText(Other, Node("a"), "translated");
            Assert.AreEqual("translated", lines.GetText(Other, Node("a")));
            Assert.AreEqual("a title", Node("a").Title);
            Assert.AreEqual(LocalizedLineStatus.Complete, lines.GetStatus(Other, Node("a")));
        }

        [Test]
        public void SourceText_IsAlsoTheNodesTitle_AndUndoBringsBothBack()
        {
            var lines = Lines(UnityTableMode.Both, "a");
            lines.Build();
            Undo.IncrementCurrentGroup();

            lines.SetText(Source, Node("a"), "rewritten");
            Assert.AreEqual("rewritten", Node("a").Title);
            Assert.AreEqual("rewritten", lines.GetText(Source, Node("a")));
            Assert.IsFalse(lines.SourceTextDiffers(Node("a")));

            bool told = false;
            void OnChanged(BaseGraph graph) => told |= graph == null;
            LocalizedLineTable.Changed += OnChanged;
            try { Undo.PerformUndo(); }
            finally { LocalizedLineTable.Changed -= OnChanged; }
            Assert.IsTrue(told);
            Assert.AreEqual("a title", Node("a").Title);
            Assert.AreEqual("a title", lines.GetText(Source, Node("a")));

            Node("a").Title = "renamed on the canvas";
            Assert.IsTrue(lines.SourceTextDiffers(Node("a")));
        }

        [Test]
        public void ANewLine_CanBeWritten_BeforeTheNextBuild()
        {
            var lines = Lines(UnityTableMode.Both, "a");
            lines.Build();
            _graph.AddNode(new EndNodeData { Id = "b", NodeType = EndNodeData.NodeTypeId, Title = "b title" });

            Assert.AreEqual("b title", lines.GetText(Source, Node("b")));
            lines.SetText(Other, Node("b"), "translated");
            lines.Build();

            Assert.AreEqual("translated", lines.GetText(Other, Node("b")));
            Assert.AreEqual("b title", Text(_graph.name + "_Text").GetText(Source, "b"));
        }

        [Test]
        public void AssigningAVoice_MarksTheLineAsVoiced_AndCreatesTheTable()
        {
            var lines = Lines(UnityTableMode.Both, "a", "b");
            lines.Build();
            Assert.IsNull(Voices(_graph.name));

            Assert.IsTrue(lines.SetVoice(Other, Node("a"), Clip("voice")));

            Assert.AreEqual("voice", lines.GetVoice(Other, Node("a")).name);
            Assert.IsTrue(lines.IsVoiced(Node("a")));
            Assert.IsFalse(lines.IsVoiced(Node("b")));
            Assert.AreEqual(LocalizedLineStatus.MissingVoice, lines.GetStatus(Source, Node("a")));
            Assert.IsFalse(lines.SetVoiced(Node("a"), false), "its voice would be forgotten");

            lines.SetVoice(Other, Node("a"), null);
            Assert.IsNull(lines.GetVoice(Other, Node("a")));
            Assert.IsTrue(lines.SetVoiced(Node("a"), false));
        }

        [Test]
        public void Voices_AreRefused_UntilTheProjectBuildsTheirTables()
        {
            var lines = Lines(UnityTableMode.Text, "a");
            lines.Build();
            var clip = Clip("voice");
            Assert.IsFalse(lines.VoicesEnabled);
            Assert.IsFalse(lines.SetVoice(Other, Node("a"), clip));

            lines.EnableVoices();

            Assert.IsTrue(lines.SetVoice(Other, Node("a"), clip));
            Assert.AreEqual("a title", lines.GetText(Source, Node("a")));
        }

        [Test]
        public void ATake_RemembersItsState_AndTheTextItWasRecordedFrom()
        {
            if (!Store.SupportsTakes) Assert.Ignore("this system stores no take");
            var lines = Lines(UnityTableMode.Both, "a");
            lines.Build();
            lines.SetText(Other, Node("a"), "first version");
            lines.SetVoice(Other, Node("a"), Clip("voice"));
            Assert.AreEqual(VoiceTakeState.Provisional, lines.GetTakeState(Other, Node("a")));
            Assert.AreEqual(LocalizedLineStatus.Complete, lines.GetStatus(Other, Node("a")));

            lines.SetTakeState(Other, Node("a"), VoiceTakeState.Final);
            lines.SetText(Other, Node("a"), "second version");
            Assert.AreEqual(VoiceTakeState.Final, lines.GetTakeState(Other, Node("a")));
            Assert.AreEqual("first version", lines.OutdatedRecordedText(Other, Node("a")));
            Assert.AreEqual(LocalizedLineStatus.VoiceToRedo, lines.GetStatus(Other, Node("a")));

            lines.AcceptTextChange(Other, Node("a"));
            Assert.IsNull(lines.OutdatedRecordedText(Other, Node("a")));

            lines.SetTakeState(Other, Node("a"), VoiceTakeState.ToRedo);
            Assert.AreEqual(LocalizedLineStatus.VoiceToRedo, lines.GetStatus(Other, Node("a")));
            lines.SetVoice(Other, Node("a"), Clip("retake"));
            Assert.AreEqual(LocalizedLineStatus.Complete, lines.GetStatus(Other, Node("a")));
        }

        [Test]
        public void NotesAndTakes_FollowARenamedGraph()
        {
            if (!Store.SupportsTakes) Assert.Ignore("this system stores no take");
            var lines = Lines(UnityTableMode.Both, "a");
            lines.Build();
            Assert.IsTrue(lines.SetNote(Node("a"), "whispered"));
            Assert.IsTrue(lines.IsVoiced(Node("a")));
            lines.SetVoice(Other, Node("a"), Clip("voice"));
            lines.SetTakeState(Other, Node("a"), VoiceTakeState.Final);

            AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(_graph), "Renamed" + Lib);
            lines.Reload();
            Assert.IsTrue(lines.CanBuild);
            lines.Build();

            Assert.AreEqual("whispered", lines.GetNote(Node("a")));
            Assert.AreEqual("voice", lines.GetVoice(Other, Node("a")).name);
            Assert.AreEqual(VoiceTakeState.Final, lines.GetTakeState(Other, Node("a")));

            lines.SetNote(Node("a"), "");
            Assert.AreEqual("", lines.GetNote(Node("a")));
        }
    }
}
