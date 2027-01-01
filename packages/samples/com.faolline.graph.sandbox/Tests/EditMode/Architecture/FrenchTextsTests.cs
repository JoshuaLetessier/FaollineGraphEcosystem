using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.PackageManager;
using Audit = Faolline.Accessibility.Editor.Tr;
using Shared = Faolline.EditorTools.Tr;

namespace Faolline.Graph.Sandbox.Tests
{
    /// <summary>Every text the editor windows translate has its French, with the same values.</summary>
    public sealed class FrenchTextsTests
    {
        private const string Literal = @"@?""(?:[^""\\]|\\.|"""")*""";
        private static readonly Regex Call = new Regex($@"\bTr\.[TFP]\(\s*(?<text>{Literal}(?:\s*\+\s*{Literal})*)?");
        private static readonly Regex Entry = new Regex($@"\[(?<en>{Literal})\]\s*=\s*(?<fr>{Literal})");
        private static readonly Regex Value = new Regex(@"(?<!\{)\{(\d+)");

        private bool? _graph, _audit;

        [SetUp]
        public void SetUp() => (_graph, _audit) = (Shared.Override, Audit.Override);

        [TearDown]
        public void TearDown() => (Shared.Override, Audit.Override) = (_graph, _audit);

        [Test]
        public void TheChosenLanguageIsUsed_AndEnglishStandsForWhatHasNoFrench()
        {
            Shared.Override = false;
            Assert.AreEqual("Save", Shared.T("Save"));
            Shared.Override = true;
            Assert.AreEqual("Enregistrer", Shared.T("Save"));
            Assert.AreEqual("No such text", Shared.T("No such text"));
        }

        [Test]
        public void ASentenceWithValues_IsTranslatedWhole_AndKeptInEnglishForRecords()
        {
            Audit.Override = true;
            var phrase = Audit.P("The command '{0}' must be held.", "Jump");
            Assert.AreEqual("The command 'Jump' must be held.", phrase.English);
            Assert.AreEqual("La commande « Jump » doit être maintenue.", phrase.Text);
        }

        // Accessibility names the shared page by a string, so as not to depend on it: a rename must not go unnoticed.
        [Test]
        public void Accessibility_LeavesTheLanguagePage_ToTheSharedEditorTools()
        {
            const string page = "Faolline.EditorTools.LanguagePreferences, com.faolline.foundation.editor";
            Assert.IsNotNull(System.Type.GetType(page), "The shared language page is not where it is looked for.");
            var source = Sources().Single(f => f.Replace('\\', '/').EndsWith("accessibility/Editor/LanguagePreferences.cs"));
            StringAssert.Contains(page, File.ReadAllText(source));
        }

        [Test]
        public void EveryTranslatedText_HasItsFrench()
        {
            var problems = new List<string>();
            var checkedCount = 0;
            var files = Sources();
            // Read from the sources: some assemblies only compile when the packages are installed as packages.
            var audit = French(files.Where(f => f.Contains("ccessibility")));
            var graph = French(files.Where(f => !f.Contains("ccessibility")));
            foreach (var file in files)
            {
                var path = file.Replace('\\', '/');
                if (!path.Contains("/Editor") || path.Contains("/Tests/")) continue;
                var code = File.ReadAllText(path);
                // Accessibility stands alone: its assemblies and those that extend it have its own table.
                var table = path.Contains("ccessibility") ? audit : graph;
                foreach (Match call in Call.Matches(code))
                {
                    if (!call.Groups["text"].Success)
                    {
                        if (!path.EndsWith("/Tr.cs"))
                            problems.Add($"{path}: a text that is not written in the call cannot be checked.");
                        continue;
                    }
                    checkedCount++;
                    var english = string.Concat(Regex.Matches(call.Groups["text"].Value, Literal).Cast<Match>()
                        .Select(m => Unescape(m.Value)));
                    if (!table.TryGetValue(english, out var french)) problems.Add($"{path}: no French for '{english}'");
                    else if (!Values(english).SetEquals(Values(french)))
                        problems.Add($"{path}: '{french}' has other values than '{english}'");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.Greater(checkedCount, 400, $"Only {checkedCount} texts were found in {files.Length} files.");
        }

        // Unity forbids reading the preference from the constructor of a window or an inspector.
        private static readonly Regex InInitializer = new Regex(
            @"^[ \t]*(?:(?:private|public|internal|protected|static|readonly)\s+)+[\w<>\[\],.?]+\s+\w+\s*=\s*[^>;\s][^;]*?\bTr\.[TFP]\(",
            RegexOptions.Multiline);

        [Test]
        public void NoText_IsTranslatedInAFieldInitializer()
        {
            var sources = Sources()
                .Select(f => f.Replace('\\', '/'))
                .Where(f => f.Contains("/Editor") && !f.Contains("/Tests/"))
                .ToList();
            Assert.IsNotEmpty(sources, "No editor source was found, so nothing was checked.");
            var found = sources
                .SelectMany(f => InInitializer.Matches(File.ReadAllText(f)).Cast<Match>().Select(m => $"{f}: {m.Value.Trim()}"))
                .ToList();
            Assert.IsEmpty(found, string.Join("\n", found));
        }

        // The packages of this repository, wherever they are; UnitySaveSystem has no translated text.
        private static string[] Sources()
            => PackageInfo.GetAllRegisteredPackages()
                .Where(p => p.name.StartsWith("com.faolline.") && !p.name.StartsWith("com.faolline.save."))
                .SelectMany(p => Directory.GetFiles(p.resolvedPath, "*.cs", SearchOption.AllDirectories))
                .ToArray();

        private static Dictionary<string, string> French(IEnumerable<string> files)
        {
            var french = new Dictionary<string, string>();
            foreach (var file in files.Where(f => f.EndsWith("French.cs")))
                foreach (Match entry in Entry.Matches(File.ReadAllText(file)))
                    french[Unescape(entry.Groups["en"].Value)] = Unescape(entry.Groups["fr"].Value);
            return french;
        }

        private static HashSet<string> Values(string text)
            => new HashSet<string>(Value.Matches(text).Cast<Match>().Select(m => m.Groups[1].Value));

        private static string Unescape(string literal)
            => literal[0] == '@'
                ? literal.Substring(2, literal.Length - 3).Replace("\"\"", "\"")
                : Regex.Unescape(literal.Substring(1, literal.Length - 2));
    }
}
