using Faolline.GraphLogging.Editor;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// The Context tab of the <see cref="RunPanel"/>: the run's variables (editable live — a Back restores the
    /// earlier values), its collections (add / remove items), the signals the current node waits for (Raise) and
    /// those already raised, and the start values (<see cref="RunScenarios"/>) applied at each Run / Restart.
    /// A lib binds it (<see cref="Bind"/>) and handles <see cref="SignalRaiseRequested"/> (raise through its session)
    /// and <see cref="ValueEdited"/> (re-show the step: a choice may have become available).
    /// </summary>
    public sealed class RunContextView : VisualElement
    {
        /// <summary>A value was edited (already written to the context).</summary>
        public event Action ValueEdited;

        /// <summary>Raise this signal through the session (the lib's runner / player, so the run resumes).</summary>
        public event Action<string> SignalRaiseRequested;

        private BaseContext _context;
        private BaseGraph _graph;
        private BaseNodeData _node;
        private readonly Dictionary<string, string> _names = new Dictionary<string, string>();
        private readonly Dictionary<string, VariableType> _declared = new Dictionary<string, VariableType>();
        private BaseGraph _namesFor;

        private readonly VisualElement _scenarioRow;
        private readonly VisualElement _variables;
        private readonly VisualElement _collections;
        private readonly VisualElement _signals;

        /// <summary>The context shown (tests).</summary>
        public BaseContext Context => _context;

        public RunContextView()
        {
            name = "run-context";
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            Add(scroll);
            _scenarioRow = Section(scroll, Tr.T("START VALUES"));
            _variables = Section(scroll, Tr.T("VARIABLES"));
            _collections = Section(scroll, Tr.T("COLLECTIONS"));
            _signals = Section(scroll, Tr.T("SIGNALS"));
        }

        private static VisualElement Section(VisualElement parent, string title)
        {
            var header = new Label(title);
            header.style.fontSize = 9;
            header.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.style.color = new Color(1f, 1f, 1f, 0.45f);
            header.style.marginTop = 6f;
            parent.Add(header);
            var body = new VisualElement();
            parent.Add(body);
            return body;
        }

        /// <summary>Shows <paramref name="context"/> for a run of <paramref name="graph"/> standing on <paramref name="currentNode"/>.</summary>
        public void Bind(BaseContext context, BaseGraph graph, BaseNodeData currentNode)
        {
            _context = context;
            _graph = graph;
            _node = currentNode;
            if (_namesFor != graph) BuildNames(graph);
            Rebuild();
        }

        // Display names for GUID keys: the project's VariableDef / CollectionDef / SignalDef assets, and the graph's
        // own variables (so a declared variable shows even before the run writes it).
        private void BuildNames(BaseGraph graph)
        {
            _namesFor = graph;
            _names.Clear();
            _declared.Clear();
            foreach (var type in new[] { "VariableDef", "CollectionDef", "SignalDef" })
                foreach (var guid in AssetDatabase.FindAssets("t:" + type))
                {
                    var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                    switch (asset)
                    {
                        case VariableDef v when !string.IsNullOrEmpty(v.Key): _names[v.Key] = v.DisplayName; break;
                        case CollectionDef c when !string.IsNullOrEmpty(c.Key): _names[c.Key] = c.name; break;
                        case SignalDef s when !string.IsNullOrEmpty(s.Key): _names[s.Key] = s.DisplayName; break;
                    }
                }
            if (graph != null)
                foreach (var v in GraphVariableScanner.Collect(graph))
                    if (v != null && !string.IsNullOrEmpty(v.Key))
                    {
                        _names[v.Key] = v.DisplayName;
                        _declared[v.Key] = v.Type;
                    }
        }

        /// <summary>The readable name of a key (its definition's name), or the key itself.</summary>
        public string NameOf(string key) => key != null && _names.TryGetValue(key, out var n) ? n : key;

        /// <summary>Redraws from the bound context.</summary>
        public void Rebuild()
        {
            BuildScenarioRow();
            BuildVariables();
            BuildCollections();
            BuildSignals();
        }

        // ── Start values ─────────────────────────────────────────────────────

        private void BuildScenarioRow()
        {
            _scenarioRow.Clear();
            if (_graph == null) return;
            var row = Row(_scenarioRow);
            var names = RunScenarios.Names(_graph);
            var choices = new List<string> { Tr.T("(graph defaults)") };
            choices.AddRange(names);
            var selected = RunScenarios.Selected(_graph) ?? choices[0];
            var popup = new PopupField<string>(choices, selected)
            {
                tooltip = Tr.T("Values written into the context at each Run / Restart (saved on this machine only).")
            };
            popup.style.flexGrow = 1f;
            popup.RegisterValueChangedCallback(e => RunScenarios.Select(_graph, e.newValue == choices[0] ? null : e.newValue));
            row.Add(popup);
            if (selected != choices[0])
                row.Add(new Button(() => { RunScenarios.Delete(_graph, selected); BuildScenarioRow(); })
                    { text = "✕", tooltip = Tr.T("Delete these start values.") });

            var saveRow = Row(_scenarioRow);
            var nameField = new TextField { value = string.Empty, tooltip = Tr.T("Name of the start values to save.") };
            nameField.style.flexGrow = 1f;
            saveRow.Add(nameField);
            saveRow.Add(new Button(() =>
            {
                if (string.IsNullOrWhiteSpace(nameField.value) || _context == null) return;
                RunScenarios.SaveFrom(_graph, nameField.value, _context);
                BuildScenarioRow();
            }) { text = Tr.T("Save current"), tooltip = Tr.T("Save the values below as start values (applied from the next Run / Restart).") });
        }

        // ── Variables ────────────────────────────────────────────────────────

        private void BuildVariables()
        {
            _variables.Clear();
            if (_context == null) return;
            var values = _context.GetAllVariables();
            var keys = new List<string>(values.Keys);
            foreach (var key in _declared.Keys) if (!values.ContainsKey(key)) keys.Add(key);
            keys.Sort((a, b) => string.Compare(NameOf(a), NameOf(b), StringComparison.OrdinalIgnoreCase));
            if (keys.Count == 0) { _variables.Add(Hint(Tr.T("No variables."))); return; }
            foreach (var key in keys)
            {
                values.TryGetValue(key, out var value);
                _variables.Add(VariableField(key, value));
            }
        }

        private VisualElement VariableField(string key, object value)
        {
            var label = NameOf(key);
            var type = value != null ? value.GetType() : TypeOf(key);
            VisualElement field;
            if (type == typeof(bool))
            {
                var t = new Toggle(label) { value = value is bool b && b };
                t.RegisterValueChangedCallback(e => Write(key, e.newValue));
                field = t;
            }
            else if (type == typeof(int))
            {
                var f = new IntegerField(label) { value = value is int i ? i : 0, isDelayed = true };
                f.RegisterValueChangedCallback(e => Write(key, e.newValue));
                field = f;
            }
            else if (type == typeof(float))
            {
                var f = new FloatField(label) { value = value is float x ? x : 0f, isDelayed = true };
                f.RegisterValueChangedCallback(e => Write(key, e.newValue));
                field = f;
            }
            else if (type == typeof(string))
            {
                var f = new TextField(label) { value = value as string ?? string.Empty, isDelayed = true };
                f.RegisterValueChangedCallback(e => Write(key, e.newValue));
                field = f;
            }
            else
            {
                // Vector / Color values: shown, not edited here (a text field would change their type).
                var f = new TextField(label) { value = value != null ? value.ToString() : "(unset)" };
                f.SetEnabled(false);
                field = f;
            }
            field.name = "var-" + key;
            field.tooltip = key == label ? key : $"{label} ({key})";
            return field;
        }

        private Type TypeOf(string key)
        {
            if (!_declared.TryGetValue(key, out var t)) return typeof(string);
            switch (t)
            {
                case VariableType.Bool: return typeof(bool);
                case VariableType.Int: return typeof(int);
                case VariableType.Float: return typeof(float);
                case VariableType.String: return typeof(string);
                case VariableType.Vector2: return typeof(Vector2);
                case VariableType.Vector3: return typeof(Vector3);
                default: return typeof(Color);
            }
        }

        /// <summary>Writes a variable into the run's context (as the Context tab does) and tells the lib.</summary>
        public void Write<T>(string key, T value)
        {
            if (_context == null) return;
            _context.Set(key, value);
            ValueEdited?.Invoke();
        }

        // ── Collections ──────────────────────────────────────────────────────

        private void BuildCollections()
        {
            _collections.Clear();
            if (_context == null) return;
            var all = _context.GetAllCollections();
            if (all.Count == 0) _collections.Add(Hint(Tr.T("No collections.")));
            foreach (var kv in all)
            {
                var key = kv.Key;
                var title = new Label(NameOf(key));
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
                title.style.marginTop = 2f;
                _collections.Add(title);
                foreach (var (item, count) in _context.GetCollectionWithCounts(key))
                {
                    var row = Row(_collections);
                    var it = new Label(count > 1 ? $"{item} ×{count}" : item);
                    it.style.flexGrow = 1f;
                    row.Add(it);
                    var captured = item;
                    row.Add(new Button(() => RemoveItem(key, captured)) { text = "−", tooltip = Tr.T("Remove one.") });
                }
                var addRow = Row(_collections);
                var field = new TextField { tooltip = Tr.T("Item to add.") };
                field.style.flexGrow = 1f;
                addRow.Add(field);
                addRow.Add(new Button(() => { if (!string.IsNullOrWhiteSpace(field.value)) AddItem(key, field.value.Trim()); })
                    { text = "+", tooltip = Tr.T("Add this item.") });
            }
        }

        /// <summary>Adds an item to a collection of the run (as the Context tab does).</summary>
        public void AddItem(string key, string item)
        {
            if (_context == null) return;
            _context.AddToCollection(key, item);
            ValueEdited?.Invoke();
        }

        /// <summary>Removes one of an item from a collection of the run (as the Context tab does).</summary>
        public void RemoveItem(string key, string item)
        {
            if (_context == null) return;
            _context.RemoveFromCollection(key, item);
            ValueEdited?.Invoke();
        }

        // ── Signals ──────────────────────────────────────────────────────────

        private void BuildSignals()
        {
            _signals.Clear();
            if (_context == null) return;
            var awaited = BaseNodeView.AwaitedSignals(_node);
            foreach (var signal in awaited)
            {
                var row = Row(_signals);
                var l = new Label("awaits " + NameOf(signal));
                l.style.flexGrow = 1f;
                row.Add(l);
                var captured = signal;
                row.Add(new Button(() => SignalRaiseRequested?.Invoke(captured)) { text = Tr.T("Raise"), tooltip = Tr.T("Raise it now: the run resumes.") });
            }
            var anyRow = Row(_signals);
            var field = new TextField { tooltip = Tr.T("Any signal name to raise.") };
            field.style.flexGrow = 1f;
            anyRow.Add(field);
            anyRow.Add(new Button(() => { if (!string.IsNullOrWhiteSpace(field.value)) SignalRaiseRequested?.Invoke(field.value.Trim()); })
                { text = Tr.T("Raise"), tooltip = Tr.T("Raise this signal.") });

            var raised = _context.GetAllRaisedSignals();
            if (raised.Count > 0)
            {
                var names = new List<string>();
                foreach (var s in raised) names.Add(NameOf(s));
                var l = Hint("raised: " + string.Join(", ", names));
                l.style.whiteSpace = WhiteSpace.Normal;
                _signals.Add(l);
            }
        }

        /// <summary>The signals the current node waits for, as the Raise buttons list them (tests).</summary>
        public IReadOnlyList<string> AwaitedSignals => BaseNodeView.AwaitedSignals(_node);

        private static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            parent.Add(row);
            return row;
        }

        private static Label Hint(string text)
        {
            var l = new Label(text);
            l.style.opacity = 0.5f;
            l.style.fontSize = 10;
            return l;
        }
    }
}
