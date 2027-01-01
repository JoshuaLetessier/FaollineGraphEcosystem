using Faolline.Graph.Localization.Editor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Faolline.Graph;
using Faolline.GraphDialogue.Editor;
using Faolline.GraphLocalization.Editor;
using Faolline.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Faolline.GraphDialogue.Tests
{
    /// <summary>The list of lines and the recording script exported for voice actors.</summary>
    public class VoiceScriptTests : DialogueLinesFixture
    {
        private string _folder;
        private bool? _french;

        [SetUp]
        public void SetUpExport()
        {
            _french = Tr.Override;
            Tr.Override = false;
            _folder = Path.Combine(Path.GetTempPath(), "gd-voice-script-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDownExport()
        {
            Tr.Override = _french;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private LocalizedLineTable Table(DialogueGraph graph, Func<BaseNodeData, string> keyOf)
            => new LocalizedLineTable(graph, keyOf, Settings, Store, Build);

        private List<VoiceScriptLine> Collect(string locale = "en") => VoiceScriptCollector.Collect(Graph, Table, locale);

        private void Edge(string from, string to, string port = "out")
            => Graph.AddEdge(new BaseEdgeData { Id = from + to + port, FromNodeId = from, ToNodeId = to, PortName = port });

        private VoiceScriptReport Export(VoiceScriptOptions options)
            => VoiceScriptExport.Run(new[] { Graph }, Table, options, _folder);

        private string Read(string file) => File.ReadAllText(Path.Combine(_folder, file));

        private string[] Files => Directory.GetFiles(_folder).Select(Path.GetFileName).OrderBy(f => f).ToArray();

        // ── Lines ────────────────────────────────────────────────────────────────

        [Test]
        public void Collect_ListsEveryLineOnce_WithItsStateInTheLanguage()
        {
            Lines.SetVoiced(Line("a"), true);
            Lines.SetVoice("fr", Line("b"), Clip("b"));
            Lines.SetText("fr", Line("b"), "Au revoir");

            var lines = Collect("fr");

            CollectionAssert.AreEqual(new[] { "a", "b" }, lines.Select(l => l.LineId));
            Assert.AreEqual("", lines[0].Text, "never replaced by another language");
            Assert.AreEqual("Hello", lines[0].SourceText);
            Assert.AreEqual(LocalizedLineStatus.MissingText, lines[0].Status);
            Assert.IsTrue(lines[0].LeftToRecord);
            Assert.AreEqual("Au revoir", lines[1].Text);
            Assert.AreEqual(LocalizedLineStatus.VoiceToRedo, lines[1].Status, "the text changed since the recording");
            Assert.AreEqual("Goodbye", Collect()[1].SourceText);
        }

        [Test]
        public void Collect_AsksWhatLeadsToALine()
        {
            AddLine("c", "Fine", "Ann");
            Graph.AddNode(new StartNodeData { Id = "s", NodeType = StartNodeData.NodeTypeId });
            var choice = new ChoiceNodeData { Id = "q", NodeType = ChoiceNodeData.NodeTypeId };
            choice.Choices.Add(new DialogueChoice { Id = "yes", Title = "Yes please" });
            choice.Choices.Add(new DialogueChoice { Id = "no", Title = "No" });
            Graph.AddNode(choice);
            var router = new ChoiceNodeData { Id = "r", NodeType = ChoiceNodeData.NodeTypeId, IsRouter = true };
            router.Choices.Add(new DialogueChoice { Id = "way" });
            Graph.AddNode(router);
            Edge("s", "a");
            Edge("a", "q");
            Edge("q", "b", "yes");
            Edge("q", "r", "no");
            Edge("r", "c", "way");
            Edge("b", "c");
            Graph.EntryNodeId = "s";

            var lines = Collect().ToDictionary(l => l.LineId);

            Assert.AreEqual(VoiceLeadInKind.Start, lines["a"].LeadIns.Single().Kind);
            Assert.AreEqual(VoiceLeadInKind.Choice, lines["b"].LeadIns.Single().Kind);
            Assert.AreEqual("Yes please", lines["b"].LeadIns.Single().Text);
            CollectionAssert.AreEquivalent(new[] { "No", "Goodbye" }, lines["c"].LeadIns.Select(l => l.Text),
                "through the router, and from the line before");
        }

        [Test]
        public void FileNames_AreReadable_AndUnique()
        {
            Assert.AreEqual("Ch-1_Zoe_1a2b3c4d", VoiceFileNames.Name("Ch 1", "Zoé", "1a2b3c4d-0000-0000-0000-000000000000"));
            Assert.AreEqual("Ch-1_nospeaker_intro_hello", VoiceFileNames.Name("Ch_1", "", "intro_hello"));

            var twins = new[] { "1a2b3c4d-0000-0000-0000-000000000001", "1a2b3c4d-0000-0000-0000-000000000002" }
                .Select(id => new VoiceScriptLine { LineId = id, Dialogue = "D", SpeakerId = "Ann" }).ToList();
            Assert.AreEqual(2, VoiceFileNames.Assign(twins));
            Assert.AreEqual("D_Ann_1a2b3c4d000000000000000000000001", twins[0].FileName);
            Assert.AreNotEqual(twins[0].FileName, twins[1].FileName);
        }

        // ── Spreadsheet ──────────────────────────────────────────────────────────

        [Test]
        public void Csv_KeepsTextsIntact()
        {
            Assert.AreEqual("\"a;b\"", VoiceScriptCsv.Cell("a;b"));
            Assert.AreEqual("\"say \"\"hi\"\"\"", VoiceScriptCsv.Cell("say \"hi\""));
            Assert.AreEqual("\"\t=1+1\"", VoiceScriptCsv.Cell("=1+1"));
            Assert.AreEqual("\"\t- Wait\"", VoiceScriptCsv.Cell("- Wait"));
            Assert.AreEqual("\"two\nlines\"", VoiceScriptCsv.Cell("two\nlines"));
            Assert.AreEqual("\"\"", VoiceScriptCsv.Cell(null));
        }

        [Test]
        public void Export_WritesTheSpreadsheet_WithABom_AndASourceColumnOnlyWhenTranslating()
        {
            Export(new VoiceScriptOptions { Locale = "en" });
            Export(new VoiceScriptOptions { Locale = "fr" });

            var bytes = File.ReadAllBytes(Path.Combine(_folder, "lines_en.csv"));
            CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3));
            StringAssert.DoesNotContain("Source text", Read("lines_en.csv"));
            StringAssert.Contains("Source text", Read("lines_fr.csv"));
            StringAssert.Contains(Collect()[0].FileName, Read("lines_en.csv"));
        }

        // ── Script ───────────────────────────────────────────────────────────────

        [Test]
        public void Script_HoldsTheVoicedLinesOfOneCharacter_EscapedAndWithoutTags()
        {
            Lines.SetText("en", Line("a"), "<b>Hello</b> {name} & <3");
            Lines.SetVoiced(Line("a"), true);
            Lines.SetNote(Line("a"), "Softly");
            AddLine("c", "Not voiced", "Ann");

            var report = Export(new VoiceScriptOptions { Locale = "en" });

            CollectionAssert.AreEqual(new[] { "lines_en.csv", "script_Ann_en.html" }, Files);
            var html = Read("script_Ann_en.html");
            StringAssert.Contains("Hello {name} &amp; &lt;3", html);
            StringAssert.Contains("Softly", html);
            StringAssert.Contains("Contains a variable", html);
            StringAssert.Contains("1 line, 3 words", html);
            StringAssert.DoesNotContain("Not voiced", html);
            Assert.AreEqual(2, report.Unvoiced);
        }

        [Test]
        public void Export_OfWhatIsLeft_AndOfOneCharacter()
        {
            Lines.SetVoiced(Line("a"), true);
            Lines.SetVoiced(Line("b"), true);
            Lines.SetVoice("en", Line("a"), Clip("a"));
            AddLine("c", "Again", "Ann");
            Lines.SetVoiced(Line("c"), true);
            Lines.SetVoice("en", Line("c"), Clip("c"));
            Lines.SetText("en", Line("c"), "Once more");

            Export(new VoiceScriptOptions { Locale = "en", OnlyLeft = true, Speaker = "Ann" });

            CollectionAssert.AreEqual(new[] { "lines_en.csv", "script_Ann_en.html" }, Files);
            var html = Read("script_Ann_en.html");
            StringAssert.Contains("Once more", html);
            StringAssert.Contains("Again", html, "what it was recorded from");
            StringAssert.DoesNotContain("Hello", html, "recorded and still fitting");
            StringAssert.DoesNotContain("Goodbye", Read("lines_en.csv"), "another character");
        }

        [Test]
        public void Export_WithNoVoicedLine_WritesNoScript_AndSaysHowManyAreNotMarked()
        {
            var report = Export(new VoiceScriptOptions { Locale = "en" });

            CollectionAssert.AreEqual(new[] { "lines_en.csv" }, Files);
            Assert.AreEqual(0, report.Scripts);
            Assert.AreEqual(2, report.Unvoiced);
        }

        [Test]
        public void Export_ChangesNothing()
        {
            AssetDatabase.SaveAssets();

            Export(new VoiceScriptOptions { Locale = "fr" });

            Assert.IsFalse(EditorUtility.IsDirty(Graph));
            Assert.AreEqual(0, Store.Tables.Sum(t => t.Keys.Count));
        }

        [Test]
        public void Export_OfADialogueWithoutTable_UsesItsSourceTexts_AndSaysSo()
        {
            Store.Tables.Clear();

            var report = Export(new VoiceScriptOptions { Locale = "en" });

            CollectionAssert.AreEqual(new[] { Graph.name }, report.WithoutTable);
            StringAssert.Contains("Hello", Read("lines_en.csv"));
        }

        [Test]
        public void Export_Of2000Lines_TakesUnder30Seconds()
        {
            for (int i = 0; i < 2000; i++)
            {
                AddLine("n" + i, "Line number " + i, i % 2 == 0 ? "Ann" : "Bob");
                Lines.SetVoiced(Line("n" + i), true);
                if (i > 0) Edge("n" + (i - 1), "n" + i);
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();

            Export(new VoiceScriptOptions { Locale = "en" });

            Assert.Less(watch.Elapsed.TotalSeconds, 30);
            TestContext.WriteLine($"2000 lines exported in {watch.Elapsed.TotalSeconds:F1} s");
        }

        // ── Review ───────────────────────────────────────────────────────────────

        [Test]
        public void Script_KeepsLineBreaks_CountsWordsOnly_AndNamesTheFile()
        {
            Lines.SetText("en", Line("a"), "Wait.<br>Come back , now ?");
            Lines.SetVoiced(Line("a"), true);

            Export(new VoiceScriptOptions { Locale = "en" });

            var html = Read("script_Ann_en.html");
            StringAssert.Contains("Wait.\nCome back , now ?", html);
            StringAssert.Contains("1 line, 4 words", html);
            StringAssert.Contains("File name: " + Collect()[0].FileName, html);
        }

        [Test]
        public void LeadIns_WithoutTranslation_ShowTheSourceText()
        {
            Edge("a", "b");

            Assert.AreEqual("Hello", Collect("fr")[1].LeadIns.Single().Text);
        }

        [Test]
        public void Export_OfWhatIsLeft_StillCountsTheLinesNotMarked()
        {
            var report = Export(new VoiceScriptOptions { Locale = "en", OnlyLeft = true });

            Assert.AreEqual(2, report.Unvoiced);
            Assert.AreEqual(0, report.Lines);
        }

        [Test]
        public void Export_NamesTheScriptsAnEarlierExportLeft()
        {
            Lines.SetVoiced(Line("a"), true);
            Lines.SetVoiced(Line("b"), true);
            Export(new VoiceScriptOptions { Locale = "en" });
            Lines.SetVoice("en", Line("b"), Clip("b"));

            var report = Export(new VoiceScriptOptions { Locale = "en", OnlyLeft = true });

            CollectionAssert.AreEqual(new[] { "script_Bob_en.html" }, report.OldScripts);
            Assert.IsTrue(File.Exists(Path.Combine(_folder, "script_Bob_en.html")), "never deleted");
        }

        [Test]
        public void FileNames_DoNotDependOnTheOtherLines()
        {
            Assert.AreEqual("D_Ann_a_b", VoiceFileNames.Name("D", "Ann", "a_b"));
            Assert.AreNotEqual(VoiceFileNames.Name("D", "Ann", "a.b"), VoiceFileNames.Name("D", "Ann", "a-b"));
            Assert.AreEqual("Intro_Ann_x", VoiceFileNames.Name("[Intro]", "Ann", "x"));

            var same = new[] { "a-b", "a-b", "a-b-2" }
                .Select(id => new VoiceScriptLine { LineId = id, Dialogue = "D", SpeakerId = "Ann" }).ToList();
            VoiceFileNames.Assign(same);
            Assert.AreEqual(3, same.Select(l => l.FileName).Distinct().Count());
        }

        [Test]
        public void Export_OfSeveralDialogues_OrOfOne()
        {
            var other = UnityEngine.ScriptableObject.CreateInstance<DialogueGraph>();
            other.name = "Other";
            other.AddNode(new DialogueLineNodeData { Id = "z", NodeType = DialogueLineNodeData.NodeTypeId, Title = "Elsewhere", SpeakerKey = "Ann" });
            other.LocalizationFlags.SetFlags("z", Faolline.GraphLocalization.LocalizedAssetFlags.Audio);
            Lines.SetVoiced(Line("a"), true);
            try
            {
                var graphs = new[] { Graph, other };

                VoiceScriptExport.Run(graphs, Table, new VoiceScriptOptions { Locale = "en" }, _folder);
                var all = Read("script_Ann_en.html");
                VoiceScriptExport.Run(graphs, Table, new VoiceScriptOptions { Locale = "en", Dialogue = other }, _folder);
                var one = Read("script_Ann_en.html");

                StringAssert.Contains("Hello", all);
                StringAssert.Contains("Elsewhere", all);
                StringAssert.DoesNotContain("Hello", one);
                StringAssert.Contains("Elsewhere", one);
            }
            finally { UnityEngine.Object.DestroyImmediate(other); }
        }

        [Test]
        public void Window_OffersEveryDialogue_AndExportsTheOneItWasOpenedOn()
        {
            var window = UnityEngine.ScriptableObject.CreateInstance<VoiceScriptWindow>();
            try
            {
                window.Use(() => new List<DialogueGraph> { Graph }, Table, Graph);
                var scope = window.rootVisualElement.Q<UnityEngine.UIElements.PopupField<string>>("script-dialogue");

                Assert.AreEqual(Graph.name, scope.value);
                CollectionAssert.AreEqual(new[] { "All dialogues", Graph.name }, scope.choices);
                window.ExportTo(_folder);
                CollectionAssert.Contains(Files, "lines_en.csv");
                StringAssert.Contains("Lines exported: 2",
                    window.rootVisualElement.Q<UnityEngine.UIElements.HelpBox>("script-result").text);
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }

        [Test]
        public void Export_InFrench_HasFrenchHeadings_AndFlagsVariables()
        {
            Tr.Override = true;
            Lines.SetText("en", Line("a"), "Hello {name}");

            Export(new VoiceScriptOptions { Locale = "en" });

            var csv = Read("lines_en.csv");
            StringAssert.Contains("\"Nom de fichier\"", csv);
            StringAssert.Contains("\"Variable\"", csv);
            StringAssert.Contains("\"oui\"", csv);
        }
    }
}
