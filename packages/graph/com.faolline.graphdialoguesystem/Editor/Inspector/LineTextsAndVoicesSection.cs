using Faolline.Graph.Localization.Editor;
using Faolline.EditorTools;
using System;
using System.Collections.Generic;
using System.Linq;
using Faolline.Graph;
using Faolline.Graph.Editor;
using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphDialogue.Editor
{
    /// <summary>
    /// The text and voice of one dialogue line, one language at a time, edited straight in the localization tables.
    /// The controls are built once and updated in place: a text is written when its field loses the focus, and
    /// rebuilding then would take away the control that was just clicked.
    /// </summary>
    internal sealed class LineTextsAndVoicesSection : Foldout
    {
        private const string FoldoutPrefKey = "Faolline.GraphDialogue.Editor.TextsAndVoicesOpen";

        private readonly LocalizedLineTable _lines;
        private readonly BaseGraph _graph;
        private readonly BaseNodeData _node;

        private readonly HelpBox _problem = new HelpBox(string.Empty, HelpBoxMessageType.Info) { name = "line-problem" };
        private readonly Button _build;
        private readonly VisualElement _content = new VisualElement { name = "line-content" };
        private readonly VisualElement _chips = new VisualElement { name = "line-languages" };
        private readonly List<Button> _chipButtons = new List<Button>();
        private readonly VisualElement _notLocalized;
        private readonly VisualElement _differs;
        private readonly Label _differsText;
        private readonly Label _source = new Label { name = "line-source" };
        private readonly TextField _text;
        private readonly Toggle _voiced;
        private readonly VisualElement _enableVoices;
        private readonly VisualElement _voiceRow;
        private readonly ObjectField _voice;
        private readonly VoicePlayButton _play;
        private readonly PopupField<VoiceTakeState> _state;
        private readonly VisualElement _outdated;
        private readonly Label _outdatedText;
        private readonly TextField _note;

        public LineTextsAndVoicesSection(LocalizedLineTable lines, BaseGraph graph, BaseNodeData node)
        {
            _lines = lines;
            _graph = graph;
            _node = node;
            name = "line-texts-and-voices";
            text = Tr.T("Texts & Voices");
            style.marginBottom = 8f;
            value = EditorPrefs.GetBool(FoldoutPrefKey, true);
            this.RegisterValueChangedCallback(e => { if (e.target == this) EditorPrefs.SetBool(FoldoutPrefKey, e.newValue); });

            Add(_problem);
            _build = new Button(_lines.Build) { name = "line-build", text = Tr.T("Build tables") };
            Add(_build);
            Add(_content);

            _chips.style.flexDirection = FlexDirection.Row;
            _chips.style.flexWrap = Wrap.Wrap;
            _chips.style.marginBottom = 4f;
            _content.Add(_chips);

            _notLocalized = Message(Tr.T("This line is left out of the localization tables."), out _,
                (Tr.T("Add it"), () => _lines.Localize(_node)));
            _content.Add(_notLocalized);

            _differs = Message(string.Empty, out _differsText,
                (Tr.T("Use the node's title"), () => _lines.SetText(_lines.SourceLocale, _node, _node.Title)),
                (Tr.T("Use the table's text"), () => _lines.SetText(_lines.SourceLocale, _node, _lines.GetText(_lines.SourceLocale, _node))));
            _differs.name = "line-differs";
            _content.Add(_differs);

            _source.style.whiteSpace = WhiteSpace.Normal;
            _source.style.opacity = 0.7f;
            _source.style.marginLeft = 3f;
            _source.style.marginBottom = 3f;
            _source.selection.isSelectable = true;
            _content.Add(_source);

            _text = MultilineField("line-text", e => _lines.SetText(Locale, _node, e));
            _content.Add(_text);

            _voiced = new Toggle(Tr.T("Voiced")) { name = "line-voiced" };
            _voiced.RegisterValueChangedCallback(e => { _lines.SetVoiced(_node, e.newValue); Refresh(); });
            _content.Add(_voiced);

            _enableVoices = Message(Tr.T("This project does not build voice tables yet."), out _, (Tr.T("Build them"), _lines.EnableVoices));
            _enableVoices.name = "line-enable-voices";
            _content.Add(_enableVoices);

            _voiceRow = new VisualElement();
            _voiceRow.style.flexDirection = FlexDirection.Row;
            _voice = new ObjectField { name = "line-voice", objectType = typeof(AudioClip), allowSceneObjects = false };
            _voice.style.flexGrow = 1f;
            _voice.style.flexShrink = 1f;
            _voice.RegisterValueChangedCallback(e => AssignVoice(e.newValue as AudioClip));
            _voiceRow.Add(_voice);
            _play = new VoicePlayButton(() => _lines.GetVoice(Locale, _node));
            _voiceRow.Add(_play);
            _content.Add(_voiceRow);

            _outdated = Message(string.Empty, out _outdatedText, (Tr.T("The voice still fits"), () => _lines.AcceptTextChange(Locale, _node)));
            _outdated.name = "line-outdated";
            _content.Add(_outdated);

            _state = new PopupField<VoiceTakeState>(Tr.T("Take"),
                new List<VoiceTakeState> { VoiceTakeState.None, VoiceTakeState.Provisional, VoiceTakeState.Final, VoiceTakeState.ToRedo },
                0, LineStatusStyle.Describe, LineStatusStyle.Describe) { name = "line-take" };
            _state.RegisterValueChangedCallback(e => _lines.SetTakeState(Locale, _node, e.newValue));
            _content.Add(_state);

            _note = MultilineField("line-note", e => { if (!_lines.SetNote(_node, e)) Refresh(); });
            _note.label = Tr.T("Note");
            _note.tooltip = Tr.T("For whoever records the line (tone, situation). The same in every language.");
            _content.Add(_note);

            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                LocalizedLineTable.Changed += OnLinesChanged;
                LineLanguage.Changed += Refresh;
                Refresh();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                LocalizedLineTable.Changed -= OnLinesChanged;
                LineLanguage.Changed -= Refresh;
            });
            Refresh();
        }

        /// <summary>The language shown: the chosen one, or the source language when the project doesn't have it.</summary>
        public string Locale => _lines.Locales.Contains(LineLanguage.Current) ? LineLanguage.Current : _lines.SourceLocale;

        private void OnLinesChanged(BaseGraph graph)
        {
            if (graph == null) _lines.Reload();
            if (graph == null || graph == _graph) Refresh();
        }

        private void AssignVoice(AudioClip clip)
        {
            if (!_lines.SetVoice(Locale, _node, clip))
                EditorFeedback.Notify(this, Tr.T("This voice cannot be assigned: choose an audio file of the project."));
            Refresh();
        }

        /// <summary>Shows the current values. Never replaces a control.</summary>
        public void Refresh()
        {
            Show(_problem, _lines.Problem != null);
            _problem.text = _lines.Problem;
            Show(_build, _lines.CanBuild);
            Show(_content, _lines.Problem == null);
            if (_lines.Problem != null) return;

            RefreshChips();
            var locale = Locale;
            bool isSource = locale == _lines.SourceLocale;
            bool localized = _lines.IsLocalized(_node);
            bool voiced = _lines.IsVoiced(_node);
            bool voices = _lines.VoicesEnabled;
            var clip = _lines.GetVoice(locale, _node);

            Show(_notLocalized, !localized);
            bool differs = _lines.SourceTextDiffers(_node);
            Show(_differs, differs);
            if (differs)
                _differsText.text = Tr.F("The game shows the table's text: “{0}”. The node's title is: “{1}”.", _lines.GetText(_lines.SourceLocale, _node), _node.Title);

            Show(_source, !isSource);
            _source.text = $"{_lines.SourceLocale}: {_lines.GetText(_lines.SourceLocale, _node)}";
            _text.label = Tr.F("Text ({0})", locale);
            SetUnlessEdited(_text, _lines.GetText(locale, _node));

            bool hasRecordings = _lines.HasRecordings(_node);
            _voiced.SetValueWithoutNotify(voiced);
            _voiced.SetEnabled(!voiced || !hasRecordings);
            _voiced.tooltip = voiced && hasRecordings
                ? Tr.T("This line has a voice or a note. Remove them, in every language, to untick.")
                : Tr.T("This line needs a voice. Assigning one ticks this by itself.");

            Show(_enableVoices, voiced && !voices);
            Show(_voiceRow, voices);
            _voice.label = Tr.F("Voice ({0})", locale);
            _voice.SetValueWithoutNotify(clip);
            _play.Refresh();

            bool takes = _lines.SupportsTakes && voices;
            Show(_state, takes && clip != null);
            _state.SetValueWithoutNotify(_lines.GetTakeState(locale, _node));
            var recorded = _lines.OutdatedRecordedText(locale, _node);
            Show(_outdated, recorded != null);
            _outdatedText.text = Tr.F("The text changed since this recording: “{0}”", recorded);
            Show(_note, takes && voiced);
            SetUnlessEdited(_note, _lines.GetNote(_node));
        }

        private void RefreshChips()
        {
            if (_chipButtons.Count != _lines.Locales.Count || _chipButtons.Where((b, i) => (string)b.userData != _lines.Locales[i]).Any())
            {
                _chips.Clear();
                _chipButtons.Clear();
                foreach (var code in _lines.Locales)
                {
                    var chip = new Button(() => LineLanguage.Current = code) { userData = code };
                    chip.AddToClassList("line-language");
                    _chipButtons.Add(chip);
                    _chips.Add(chip);
                }
            }
            foreach (var chip in _chipButtons)
            {
                var code = (string)chip.userData;
                var status = _lines.GetStatus(code, _node);
                bool current = code == Locale;
                chip.text = $"{code} {LineStatusStyle.Sign(status)}";
                chip.tooltip = $"{code}: {LineStatusStyle.Describe(status)}" + (code == _lines.SourceLocale ? Tr.T(" (source language)") : string.Empty);
                chip.style.color = LineStatusStyle.Color(status);
                chip.style.unityFontStyleAndWeight = current ? FontStyle.Bold : FontStyle.Normal;
                chip.style.borderBottomWidth = 2f;
                chip.style.borderBottomColor = current ? LineStatusStyle.Color(status) : new Color(0f, 0f, 0f, 0f);
            }
        }

        // ── Building blocks ──────────────────────────────────────────────────────

        private static void Show(VisualElement element, bool show) => element.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

        // A refresh can come from the other view while someone types here.
        private static void SetUnlessEdited(TextField field, string value)
        {
            bool focused = field.focusController?.focusedElement is VisualElement element && (element == field || field.Contains(element));
            if (focused && field.text != field.value) return;
            field.SetValueWithoutNotify(value);
        }

        private static TextField MultilineField(string name, Action<string> write)
        {
            var field = new TextField { name = name, multiline = true, isDelayed = true };
            field.style.whiteSpace = WhiteSpace.Normal;
            field.style.flexDirection = FlexDirection.Column;
            field.style.marginBottom = 4f;
            var input = field.Q(className: TextField.inputUssClassName);
            if (input != null) input.style.minHeight = 36f;
            // The field's own label also sends this event, when its text changes.
            field.RegisterValueChangedCallback(e => { if (e.target == field) write(e.newValue); });
            return field;
        }

        private static VisualElement Message(string text, out Label label, params (string label, Action action)[] actions)
        {
            var box = new VisualElement();
            box.style.backgroundColor = new Color(1f, 0.75f, 0.3f, 0.12f);
            box.style.borderLeftWidth = 3f;
            box.style.borderLeftColor = new Color(1f, 0.75f, 0.3f);
            box.style.paddingLeft = 6f;
            box.style.paddingTop = 3f;
            box.style.paddingBottom = 3f;
            box.style.marginTop = 3f;
            box.style.marginBottom = 3f;
            label = new Label(text);
            label.style.whiteSpace = WhiteSpace.Normal;
            box.Add(label);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            foreach (var (title, action) in actions) row.Add(new Button(action) { text = title });
            box.Add(row);
            return box;
        }
    }
}
