using Faolline.Graph.Localization.Editor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Faolline.Graph;
using Faolline.GraphLocalization.Editor;
using Faolline.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>Chooses what to export for voice actors, and where.</summary>
    internal sealed class VoiceScriptWindow : EditorWindow
    {
        private const string FolderPrefKey = "Faolline.GraphDialogue.Editor.VoiceScriptFolder";

        [SerializeField] private DialogueGraph _dialogue;

        private Func<DialogueGraph, Func<BaseNodeData, string>, LocalizedLineTable> _table =
            (graph, keyOf) => new LocalizedLineTable(graph, keyOf);
        private Func<List<DialogueGraph>> _graphs = VoiceScriptExport.AllDialogues;

        private PopupField<string> _language;
        private PopupField<string> _scope;
        private PopupField<string> _speaker;
        private Toggle _onlyLeft;
        private HelpBox _result;
        private Button _export;
        private List<string> _speakerIds = new List<string>();

        [MenuItem("Faolline/Dialogue/Recording Script")]
        private static void OpenFromMenu() => Open(null);

        /// <summary>Opens the window, on one dialogue or (null) on the whole project.</summary>
        public static void Open(DialogueGraph dialogue)
        {
            var window = GetWindow<VoiceScriptWindow>(true);
            window.titleContent = new GUIContent(Tr.T("Recording Script"));
            window.minSize = new Vector2(360f, 220f);
            window._dialogue = dialogue;
            window.Rebuild();
        }

        /// <summary>Replaces where the dialogues and their tables come from, for tests.</summary>
        internal void Use(Func<List<DialogueGraph>> graphs,
            Func<DialogueGraph, Func<BaseNodeData, string>, LocalizedLineTable> table, DialogueGraph dialogue)
        {
            _graphs = graphs;
            _table = table;
            _dialogue = dialogue;
            Rebuild();
        }

        private void CreateGUI() => Rebuild();

        private void Rebuild()
        {
            rootVisualElement.Clear();
            // Scrolls: a long report must not be cut in a small window.
            var root = new ScrollView();
            root.style.paddingLeft = root.style.paddingRight = root.style.paddingTop = 6f;
            rootVisualElement.Add(root);
            _result = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "script-result" };
            _result.style.display = DisplayStyle.None;

            var graphs = _graphs();
            if (graphs.Count == 0) { Say(Tr.T("This project has no dialogue."), HelpBoxMessageType.Info); root.Add(_result); return; }
            var first = _table(_dialogue != null ? _dialogue : graphs[0], DialogueLocalizationKeys.ForLine);
            if (first.Problem != null && !first.CanBuild) { Say(first.Problem, HelpBoxMessageType.Warning); root.Add(_result); return; }

            var locales = first.Locales.ToList();
            _language = new PopupField<string>(Tr.T("Language"), locales,
                locales.Contains(LineLanguage.Current) ? LineLanguage.Current : first.SourceLocale) { name = "script-language" };
            root.Add(_language);

            var whole = Tr.T("All dialogues");
            var scopes = new List<string> { whole };
            scopes.AddRange(graphs.Select(g => g.name));
            _scope = new PopupField<string>(Tr.T("Dialogue"), scopes, graphs.IndexOf(_dialogue) + 1) { name = "script-dialogue" };
            _scope.RegisterValueChangedCallback(_ => ListSpeakers(graphs));
            root.Add(_scope);

            _speaker = new PopupField<string>(Tr.T("Speaker"), new List<string> { Tr.T("All speakers") }, 0) { name = "script-speaker" };
            root.Add(_speaker);
            ListSpeakers(graphs);

            _onlyLeft = new Toggle(Tr.T("Only what is left to record")) { name = "script-left" };
            root.Add(_onlyLeft);

            _export = new Button(ChooseFolder) { name = "script-export", text = Tr.T("Export…") };
            root.Add(_export);
            root.Add(_result);
        }

        private void ListSpeakers(IReadOnlyList<DialogueGraph> graphs)
        {
            var scope = _scope.index > 0 ? new[] { graphs[_scope.index - 1] } : graphs.ToArray();
            _speakerIds = scope.SelectMany(g => g.Nodes.OfType<DialogueLineNodeData>()).Select(l => l.SpeakerKey ?? string.Empty)
                .Distinct().OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
            var choices = new List<string> { Tr.T("All speakers") };
            choices.AddRange(_speakerIds.Select(id => id.Length > 0 ? id : Tr.T("(no speaker)")));
            _speaker.choices = choices;
            _speaker.index = 0;
        }

        private void ChooseFolder()
        {
            var folder = EditorUtility.OpenFolderPanel(Tr.T("Recording Script"), EditorPrefs.GetString(FolderPrefKey), string.Empty);
            if (string.IsNullOrEmpty(folder)) return;
            EditorPrefs.SetString(FolderPrefKey, folder);
            ExportTo(folder);
        }

        /// <summary>Exports what is chosen into <paramref name="folder"/> and says what was written.</summary>
        internal void ExportTo(string folder)
        {
            var options = new VoiceScriptOptions
            {
                Locale = _language.value,
                Dialogue = _scope.index > 0 ? _graphs()[_scope.index - 1] : null,
                Speaker = _speaker.index > 0 ? _speakerIds[_speaker.index - 1] : null,
                OnlyLeft = _onlyLeft.value
            };
            try
            {
                var report = VoiceScriptExport.Run(_graphs(), _table, options, folder);
                var message = new List<string> { Tr.F("Lines exported: {0}. Scripts: {1}.", report.Lines, report.Scripts) };
                if (report.Unvoiced > 0) message.Add(Tr.F("Lines not marked as voiced, in no script: {0}.", report.Unvoiced));
                if (report.OldScripts.Count > 0)
                    message.Add(Tr.F("Older scripts still in the folder, do not send them: {0}.", string.Join(", ", report.OldScripts)));
                if (report.LongNames > 0) message.Add(Tr.F("Lines whose file name holds the whole id to stay unique: {0}.", report.LongNames));
                if (report.WithoutTable.Count > 0)
                    message.Add(Tr.F("No localization table yet, source texts exported: {0}.", string.Join(", ", report.WithoutTable)));
                Say(string.Join("\n", message), HelpBoxMessageType.Info);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // A spreadsheet still open keeps its file locked.
                Say(Tr.F("The files could not be written: {0}", e.Message), HelpBoxMessageType.Error);
            }
        }

        private void Say(string message, HelpBoxMessageType type)
        {
            _result.text = message;
            _result.messageType = type;
            _result.style.display = DisplayStyle.Flex;
        }
    }
}
