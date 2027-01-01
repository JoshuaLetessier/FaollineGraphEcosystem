using Faolline.Graph.Localization.Editor;
using Faolline.EditorTools;
using System;
using System.Collections.Generic;
using System.Linq;
using Faolline.Graph;
using Faolline.Graph.Editor;
using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>
    /// The recording list of a dialogue, below its graph: every line in the order it is told, in one language, with its
    /// voice, take and note. Writes through the same <see cref="LocalizedLineTable"/> as the inspector.
    /// </summary>
    internal sealed class DialogueVoicesPanel : VisualElement
    {
        internal static string AllSpeakers => Tr.T("All speakers");
        internal static string NoSpeaker => Tr.T("(no speaker)");

        private readonly LocalizedLineTable _lines;
        private readonly DialogueGraph _graph;

        private readonly HelpBox _problem = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "voices-problem" };
        private readonly HelpBox _loading = new HelpBox(string.Empty, HelpBoxMessageType.Warning) { name = "voices-loading" };
        private readonly Button _build;
        private readonly Button _enableVoices;
        private readonly VisualElement _tools = new VisualElement();
        private readonly PopupField<string> _language = new PopupField<string> { name = "voices-language" };
        private readonly PopupField<string> _speaker = new PopupField<string> { name = "voices-speaker" };
        private readonly Toggle _onlyToDo = new Toggle { name = "voices-todo" };
        private readonly Label _count = new Label { name = "voices-count" };
        private readonly MultiColumnListView _list;

        private readonly List<DialogueLineNodeData> _rows = new List<DialogueLineNodeData>();
        private int _signature;
        private IVisualElementScheduledItem _check;
        private bool _selecting;

        /// <summary>A line was selected here: its node id.</summary>
        public event Action<string> LineSelected;

        /// <summary>The lines listed, in order.</summary>
        internal IReadOnlyList<DialogueLineNodeData> Rows => _rows;

        internal string SelectedLineId => (_list.selectedItem as DialogueLineNodeData)?.Id;

        public DialogueVoicesPanel(LocalizedLineTable lines, DialogueGraph graph)
        {
            _lines = lines;
            _onlyToDo.text = Tr.T("Only what is missing or changed");
            _graph = graph;
            name = "dialogue-voices-panel";
            style.paddingLeft = 8f;
            style.paddingRight = 8f;
            style.paddingTop = 4f;

            Add(_problem);
            _loading.style.flexShrink = 0f;
            Add(_loading);
            _build = new Button(_lines.Build) { name = "voices-build", text = Tr.T("Build tables") };
            _build.style.alignSelf = Align.FlexStart;
            Add(_build);

            _tools.style.flexDirection = FlexDirection.Row;
            _tools.style.alignItems = Align.Center;
            _tools.style.flexShrink = 0f;
            _tools.style.flexWrap = Wrap.Wrap;
            _tools.style.marginBottom = 4f;
            Add(_tools);
            _language.tooltip = Tr.T("The language of the texts and voices listed. The inspector shows the same one.");
            _language.RegisterValueChangedCallback(e => { if (e.target == _language) LineLanguage.Current = e.newValue; });
            _tools.Add(_language);
            _speaker.RegisterValueChangedCallback(e => { if (e.target == _speaker) Refresh(); });
            _tools.Add(_speaker);
            _onlyToDo.style.marginLeft = 8f;
            _onlyToDo.RegisterValueChangedCallback(_ => Refresh());
            _tools.Add(_onlyToDo);
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1f;
            _tools.Add(spacer);
            _enableVoices = new Button(_lines.EnableVoices)
            {
                name = "voices-enable", text = Tr.T("Build voice tables"),
                tooltip = Tr.T("This project only builds the text tables. Voices need their own.")
            };
            _tools.Add(_enableVoices);
            _count.style.unityFontStyleAndWeight = FontStyle.Bold;
            _count.tooltip = Tr.T("Voices that are there and suit their text, out of the lines marked as voiced.");
            _tools.Add(_count);
            _tools.Add(new Button(() => VoiceScriptWindow.Open(_graph))
            {
                name = "voices-export", text = Tr.T("Export…"),
                tooltip = Tr.T("The list of the lines and the script of each character, for voice actors.")
            });

            _list = new MultiColumnListView
            {
                name = "voices-list",
                itemsSource = _rows,
                fixedItemHeight = 42f,
                selectionType = SelectionType.Single,
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly
            };
            _list.style.flexGrow = 1f;
            _list.style.minHeight = 0f;
            AddColumns();
            _list.selectionChanged += _ => OnRowSelected();
            Add(_list);

            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                LocalizedLineTable.Changed += OnLinesChanged;
                LineLanguage.Changed += Refresh;
                LocalizedSoundLoading.Changed += CheckLoadingSoon;
                _lines.Reload();
                Refresh();
                // Later too: a window restored with the Editor attaches before the tables are readable.
                CheckLoading();
                CheckLoadingSoon();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                LocalizedLineTable.Changed -= OnLinesChanged;
                LineLanguage.Changed -= Refresh;
                LocalizedSoundLoading.Changed -= CheckLoadingSoon;
            });
            // Lines are added, removed and given a speaker on the canvas and in the inspector, which don't say so.
            schedule.Execute(() => { if (Signature() != _signature) Refresh(); }).Every(500);
            Refresh();
        }

        /// <summary>The language listed.</summary>
        public string Locale => _lines.Locales.Contains(LineLanguage.Current) ? LineLanguage.Current : _lines.SourceLocale;

        private void OnLinesChanged(BaseGraph graph)
        {
            if (graph == null) _lines.Reload();
            if (graph == null || graph == _graph)
            {
                Refresh();
                CheckLoading();
            }
        }

        // Once the import that raised it is over, and once for a whole batch of them.
        private void CheckLoadingSoon()
        {
            _check ??= schedule.Execute(CheckLoading);
            _check.ExecuteLater(200);
        }

        // Reads every localized sound's import settings: not on each refresh.
        private void CheckLoading()
        {
            var warning = LocalizedSoundLoading.Warning();
            _loading.text = warning ?? string.Empty;
            _loading.style.display = warning == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // ── Lines ────────────────────────────────────────────────────────────────

        /// <summary>
        /// The lines of <paramref name="graph"/> as a reader meets them: from its entry, each branch to its end before the
        /// next one; then the lines nothing leads to.
        /// </summary>
        internal static List<DialogueLineNodeData> InReadingOrder(BaseGraph graph)
        {
            var byId = new Dictionary<string, BaseNodeData>();
            foreach (var node in graph.Nodes)
                if (node != null && !string.IsNullOrEmpty(node.Id)) byId[node.Id] = node;
            var next = graph.Edges.Where(e => e != null && !string.IsNullOrEmpty(e.FromNodeId)).ToLookup(e => e.FromNodeId);

            var lines = new List<DialogueLineNodeData>();
            var seen = new HashSet<string>();
            var toVisit = new Stack<string>();
            if (!string.IsNullOrEmpty(graph.EntryNodeId)) toVisit.Push(graph.EntryNodeId);
            while (toVisit.Count > 0)
            {
                var id = toVisit.Pop();
                if (string.IsNullOrEmpty(id) || !byId.TryGetValue(id, out var node) || !seen.Add(id)) continue;
                if (node is DialogueLineNodeData line) lines.Add(line);

                var edges = next[id].ToList();
                if (node is ChoiceNodeData choice)
                    edges = edges.OrderBy(e => choice.Choices.FindIndex(c => c != null && c.Id == e.PortName)).ToList();
                for (int i = edges.Count - 1; i >= 0; i--) toVisit.Push(edges[i].ToNodeId);
            }
            foreach (var node in graph.Nodes)
                if (node is DialogueLineNodeData line && !string.IsNullOrEmpty(line.Id) && !seen.Contains(line.Id)) lines.Add(line);
            return lines;
        }

        private static string SpeakerOf(DialogueLineNodeData line) => string.IsNullOrEmpty(line.SpeakerKey) ? NoSpeaker : line.SpeakerKey;

        private int Signature()
        {
            unchecked
            {
                int hash = 17;
                foreach (var line in InReadingOrder(_graph))
                    hash = ((hash * 31 + line.Id.GetHashCode()) * 31 + SpeakerOf(line).GetHashCode()) * 31 + (line.Title ?? string.Empty).GetHashCode();
                return hash;
            }
        }

        public void Refresh()
        {
            if (_graph == null) return;   // deleted while open
            _signature = Signature();
            bool usable = _lines.Problem == null;
            Show(_problem, !usable);
            _problem.text = _lines.Problem;
            Show(_build, _lines.CanBuild);
            Show(_tools, usable);
            Show(_list, usable);
            if (!usable) return;

            var locale = Locale;
            var lines = InReadingOrder(_graph);
            _language.choices = _lines.Locales.ToList();
            _language.SetValueWithoutNotify(locale);

            var speakers = new List<string> { AllSpeakers };
            speakers.AddRange(lines.Select(SpeakerOf).Distinct().OrderBy(s => s, StringComparer.OrdinalIgnoreCase));
            _speaker.choices = speakers;
            if (!speakers.Contains(_speaker.value)) _speaker.SetValueWithoutNotify(AllSpeakers);
            var speaker = _speaker.value;
            var listed = lines.Where(l => speaker == AllSpeakers || SpeakerOf(l) == speaker).ToList();

            int voiced = listed.Count(_lines.IsVoiced);
            int recorded = listed.Count(l => _lines.IsVoiced(l) && _lines.GetVoice(locale, l) != null
                                             && _lines.GetStatus(locale, l) != LocalizedLineStatus.VoiceToRedo);
            _count.text = voiced == 0 ? Tr.T("No voiced line") : Tr.F("{0} / {1} voices", recorded, voiced);
            Show(_enableVoices, !_lines.VoicesEnabled);

            var selected = SelectedLineId;
            _rows.Clear();
            _rows.AddRange(listed.Where(l => !_onlyToDo.value || _lines.GetStatus(locale, l) != LocalizedLineStatus.Complete));

            _list.columns["source"].visible = locale != _lines.SourceLocale;
            _list.columns["text"].title = Tr.F("Text ({0})", locale);
            _list.columns["voice"].title = Tr.F("Voice ({0})", locale);
            _list.columns["voice"].visible = _lines.VoicesEnabled;
            _list.columns["take"].visible = _list.columns["note"].visible = _lines.VoicesEnabled && _lines.SupportsTakes;
            _list.RefreshItems();
            SelectLine(selected);
        }

        // ── Selection ────────────────────────────────────────────────────────────

        /// <summary>Selects a line selected elsewhere, without raising <see cref="LineSelected"/>. Any other id clears.</summary>
        public void SelectLine(string nodeId)
        {
            if (_selecting) return;   // the canvas answering a click made here
            int index = string.IsNullOrEmpty(nodeId) ? -1 : _rows.FindIndex(l => l.Id == nodeId);
            if (index == _list.selectedIndex) return;
            _list.SetSelectionWithoutNotify(index < 0 ? Array.Empty<int>() : new[] { index });
            if (index >= 0) _list.ScrollToItem(index);
        }

        private void OnRowSelected()
        {
            if (!(_list.selectedItem is DialogueLineNodeData line)) return;
            _selecting = true;
            try { LineSelected?.Invoke(line.Id); }
            finally { _selecting = false; }
        }

        internal void ClickRow(int index) => _list.SetSelection(index);

        // ── Columns ──────────────────────────────────────────────────────────────

        private void AddColumns()
        {
            AddColumn("speaker", Tr.T("Speaker"), 130f, () => new SpeakerCell(), (cell, line) => cell.Bind(line, _lines.GetStatus(Locale, line)));
            AddColumn("source", Tr.T("Source"), 240f, MakeSourceCell,
                (label, line) => label.text = label.tooltip = _lines.GetText(_lines.SourceLocale, line), stretch: true);
            AddColumn("text", Tr.T("Text"), 280f, () => new TextCell((line, text) => _lines.SetText(Locale, line, text)),
                (cell, line) => cell.Bind(line, _lines.GetText(Locale, line)), stretch: true);
            AddColumn("voice", Tr.T("Voice"), 210f, () => new VoiceCell(this), (cell, line) => cell.Bind(line));
            AddColumn("take", Tr.T("Take"), 110f, () => new TakeCell(this), (cell, line) => cell.Bind(line));
            AddColumn("note", Tr.T("Note"), 180f, () => new TextCell((line, note) => _lines.SetNote(line, note)),
                (cell, line) => cell.Bind(line, _lines.GetNote(line)), stretch: true);
        }

        private void AddColumn<T>(string columnName, string title, float width, Func<T> make, Action<T, DialogueLineNodeData> bind,
            bool stretch = false) where T : VisualElement
            => _list.columns.Add(new Column
            {
                name = columnName, title = title, width = width, minWidth = 60f, stretchable = stretch, sortable = false,
                makeCell = () => make(),
                bindCell = (cell, index) => bind((T)cell, _rows[index])
            });

        private static Label MakeSourceCell()
        {
            var label = new Label();
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.overflow = Overflow.Hidden;
            label.style.maxHeight = 40f;
            label.style.opacity = 0.75f;
            return label;
        }

        private static void Show(VisualElement element, bool show) => element.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

        private sealed class SpeakerCell : VisualElement
        {
            private readonly Label _status = new Label();
            private readonly VisualElement _dot = new VisualElement();
            private readonly Label _name = new Label();

            public SpeakerCell()
            {
                style.flexDirection = FlexDirection.Row;
                style.alignItems = Align.Center;
                style.flexGrow = 1f;
                _status.style.width = 18f;
                _dot.style.width = _dot.style.height = 8f;
                _dot.style.flexShrink = 0f;
                _dot.style.borderTopLeftRadius = _dot.style.borderTopRightRadius =
                    _dot.style.borderBottomLeftRadius = _dot.style.borderBottomRightRadius = 4f;
                _dot.style.marginRight = 4f;
                _name.style.overflow = Overflow.Hidden;
                _name.style.textOverflow = TextOverflow.Ellipsis;
                _name.style.flexShrink = 1f;
                Add(_status);
                Add(_dot);
                Add(_name);
            }

            public void Bind(DialogueLineNodeData line, LocalizedLineStatus status)
            {
                _status.text = LineStatusStyle.Sign(status);
                _status.style.color = LineStatusStyle.Color(status);
                _status.tooltip = LineStatusStyle.Describe(status);
                _dot.style.backgroundColor = DialogueLineNodeView.SpeakerColor(line.SpeakerKey);
                _name.text = _name.tooltip = SpeakerOf(line);
            }
        }

        /// <summary>
        /// A text written when the field loses the focus. The list reuses its cells for other lines while scrolling: what
        /// was being typed still goes to its own line.
        /// </summary>
        internal sealed class TextCell : TextField
        {
            private readonly Action<DialogueLineNodeData, string> _write;
            private DialogueLineNodeData _line;

            public TextCell(Action<DialogueLineNodeData, string> write)
            {
                _write = write;
                multiline = true;
                isDelayed = true;
                style.flexGrow = 1f;
                style.whiteSpace = WhiteSpace.Normal;
                style.maxHeight = 38f;
                this.RegisterValueChangedCallback(e => { if (e.target == this && _line != null) _write(_line, e.newValue); });
            }

            public void Bind(DialogueLineNodeData line, string newText)
            {
                bool typing = text != value;
                if (line == _line && typing) return;
                if (_line != null && typing)
                {
                    var (previous, typed) = (_line, text);
                    schedule.Execute(() => _write(previous, typed));   // not while the list is being filled
                }
                _line = line;
                SetValueWithoutNotify(newText);
                tooltip = newText;
            }
        }

        private sealed class VoiceCell : VisualElement
        {
            private readonly DialogueVoicesPanel _owner;
            private readonly ObjectField _clip = new ObjectField { objectType = typeof(AudioClip), allowSceneObjects = false };
            private readonly VoicePlayButton _play;
            private DialogueLineNodeData _line;

            public VoiceCell(DialogueVoicesPanel owner)
            {
                _owner = owner;
                style.flexDirection = FlexDirection.Row;
                style.alignItems = Align.Center;
                style.flexGrow = 1f;
                _clip.style.flexGrow = 1f;
                _clip.style.flexShrink = 1f;
                _clip.RegisterValueChangedCallback(e =>
                {
                    if (_line == null || _owner._lines.SetVoice(_owner.Locale, _line, e.newValue as AudioClip)) return;
                    EditorFeedback.Notify(this, Tr.T("This voice cannot be assigned: choose an audio file of the project."));
                    Bind(_line);
                });
                Add(_clip);
                _play = new VoicePlayButton(() => _line != null ? _owner._lines.GetVoice(_owner.Locale, _line) : null);
                Add(_play);
            }

            public void Bind(DialogueLineNodeData line)
            {
                _line = line;
                bool voiced = _owner._lines.IsVoiced(line);
                _clip.SetValueWithoutNotify(_owner._lines.GetVoice(_owner.Locale, line));
                style.opacity = voiced ? 1f : 0.5f;
                tooltip = voiced ? string.Empty : Tr.T("Not marked as voiced. Assigning a voice marks it.");
                _play.Refresh();
            }
        }

        private sealed class TakeCell : VisualElement
        {
            private readonly DialogueVoicesPanel _owner;
            private readonly PopupField<VoiceTakeState> _state = new PopupField<VoiceTakeState>(
                new List<VoiceTakeState> { VoiceTakeState.None, VoiceTakeState.Provisional, VoiceTakeState.Final, VoiceTakeState.ToRedo },
                0, LineStatusStyle.Describe, LineStatusStyle.Describe);
            private readonly Label _changed = new Label();
            private DialogueLineNodeData _line;

            public TakeCell(DialogueVoicesPanel owner)
            {
                _owner = owner;
                style.justifyContent = Justify.Center;
                style.flexGrow = 1f;
                _state.RegisterValueChangedCallback(e => { if (_line != null) _owner._lines.SetTakeState(_owner.Locale, _line, e.newValue); });
                Add(_state);
                _changed.text = Tr.T("↻ text changed");
                _changed.style.fontSize = 10f;
                _changed.style.marginLeft = 3f;
                _changed.style.color = LineStatusStyle.Color(LocalizedLineStatus.VoiceToRedo);
                Add(_changed);
            }

            public void Bind(DialogueLineNodeData line)
            {
                _line = line;
                var recorded = _owner._lines.OutdatedRecordedText(_owner.Locale, line);
                Show(_state, _owner._lines.GetVoice(_owner.Locale, line) != null);
                _state.SetValueWithoutNotify(_owner._lines.GetTakeState(_owner.Locale, line));
                Show(_changed, recorded != null);
                _changed.tooltip = recorded != null ? Tr.F("Recorded from: “{0}”", recorded) : string.Empty;
            }
        }
    }
}
