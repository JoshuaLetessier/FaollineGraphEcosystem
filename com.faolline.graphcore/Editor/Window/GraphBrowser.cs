using Faolline.GraphLogging.Editor;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// The "Open graph" list of the unified <see cref="GraphEditorWindow"/>: every graph asset of the project whose
    /// type has a registered panel, with a search field, a type filter and the recently opened graphs first. A click
    /// (or Enter) picks a graph through <see cref="GraphChosen"/>.
    /// </summary>
    public sealed class GraphBrowser : VisualElement
    {
        /// <summary>One graph asset, described without loading it.</summary>
        public readonly struct Entry
        {
            public readonly string Guid;
            public readonly string Path;
            public readonly string Name;
            public readonly Type GraphType;

            public Entry(string guid, string path, string name, Type graphType)
            {
                Guid = guid; Path = path; Name = name; GraphType = graphType;
            }
        }

        private static string AllTypes => Tr.T("All types");
        private const string RecentPrefKey = "Faolline.GraphCore.GraphEditor.Recent";
        private const int MaxRecent = 10;

        private readonly TextField _search;
        private readonly DropdownField _typeFilter;
        private readonly ListView _list;
        private readonly Label _emptyLabel;
        private readonly List<Entry> _shown = new List<Entry>();
        private List<Entry> _all = new List<Entry>();
        private List<Type> _types = new List<Type>();

        /// <summary>Raised with the loaded graph asset the user picked.</summary>
        public event Action<BaseGraph> GraphChosen;

        public GraphBrowser()
        {
            style.flexGrow = 1f;
            style.flexDirection = FlexDirection.Column;

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.marginBottom = 4f;

            _search = new TextField { tooltip = Tr.T("Filter by graph name or path.") };
            _search.style.flexGrow = 1f;
            _search.RegisterValueChangedCallback(_ => ApplyFilter());
            _search.RegisterCallback<KeyDownEvent>(OnSearchKey, TrickleDown.TrickleDown);
            header.Add(_search);

            _typeFilter = new DropdownField { tooltip = Tr.T("Only show one kind of graph.") };
            _typeFilter.style.minWidth = 130f;
            _typeFilter.RegisterValueChangedCallback(_ => ApplyFilter());
            header.Add(_typeFilter);
            Add(header);

            _list = new ListView(_shown, 22f, MakeRow, BindRow)
            {
                selectionType = SelectionType.Single
            };
            _list.style.flexGrow = 1f;
            _list.itemsChosen += items => { foreach (var o in items) { Choose((Entry)o); break; } };
            Add(_list);

            _emptyLabel = new Label(Tr.T("No graph matches."));
            _emptyLabel.style.opacity = 0.6f;
            _emptyLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _emptyLabel.style.marginTop = 12f;
            Add(_emptyLabel);

            Reload();
        }

        /// <summary>Focuses the search field (call once the browser is on screen).</summary>
        public void FocusSearch() => _search.Focus();

        /// <summary>Re-scans the project's graph assets and the registered graph types.</summary>
        public void Reload()
        {
            _types = GraphEditorWindowRegistry.PanelGraphTypes.OrderBy(t => t.Name).ToList();
            var choices = new List<string> { AllTypes };
            choices.AddRange(_types.Select(DisplayType));
            _typeFilter.choices = choices;
            if (!choices.Contains(_typeFilter.value)) _typeFilter.SetValueWithoutNotify(AllTypes);

            _all = FindGraphs();
            ApplyFilter();
        }

        /// <summary>
        /// The list logic, kept pure for tests: entries whose name or path contains <paramref name="search"/>
        /// (case-insensitive) and whose type is <paramref name="typeFilter"/> or derives from it (null = all);
        /// recently opened first, in <paramref name="recentGuids"/> order, then the rest by name.
        /// </summary>
        public static List<Entry> Filter(IEnumerable<Entry> all, string search, Type typeFilter, IList<string> recentGuids)
        {
            search = (search ?? string.Empty).Trim();
            var recent = recentGuids ?? Array.Empty<string>();
            return all
                .Where(e => typeFilter == null || (e.GraphType != null && typeFilter.IsAssignableFrom(e.GraphType)))
                .Where(e => search.Length == 0
                            || (e.Name ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                            || (e.Path ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(e => { int i = recent.IndexOf(e.Guid); return i < 0 ? int.MaxValue : i; })
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>The recently opened graph GUIDs, most recent first.</summary>
        public static List<string> RecentGuids()
        {
            var raw = EditorPrefs.GetString(RecentPrefKey, string.Empty);
            return raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        /// <summary>Records <paramref name="graph"/> as the most recently opened graph.</summary>
        public static void NoteOpened(BaseGraph graph)
        {
            if (graph == null) return;
            var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(graph));
            if (string.IsNullOrEmpty(guid)) return;   // an in-memory graph has no asset to remember
            var list = RecentGuids();
            list.Remove(guid);
            list.Insert(0, guid);
            if (list.Count > MaxRecent) list.RemoveRange(MaxRecent, list.Count - MaxRecent);
            EditorPrefs.SetString(RecentPrefKey, string.Join(";", list));
        }

        /// <summary>The recently opened graphs that still exist, most recent first.</summary>
        public static List<BaseGraph> RecentGraphs(int max)
        {
            var result = new List<BaseGraph>();
            foreach (var guid in RecentGuids())
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var graph = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<BaseGraph>(path);
                if (graph != null && GraphEditorWindowRegistry.HasPanel(graph.GetType())) result.Add(graph);
                if (result.Count >= max) break;
            }
            return result;
        }

        /// <summary>"QuestGraph" → "Quest", "GameFlowGraph" → "GameFlow".</summary>
        public static string DisplayType(Type graphType)
        {
            var n = graphType?.Name ?? "?";
            return n.EndsWith("Graph", StringComparison.Ordinal) && n.Length > 5 ? n.Substring(0, n.Length - 5) : n;
        }

        private static List<Entry> FindGraphs()
        {
            var result = new List<Entry>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(BaseGraph)))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var type = AssetDatabase.GetMainAssetTypeAtPath(path);
                if (type == null || !typeof(BaseGraph).IsAssignableFrom(type)) continue;
                if (!GraphEditorWindowRegistry.HasPanel(type)) continue;
                result.Add(new Entry(guid, path, System.IO.Path.GetFileNameWithoutExtension(path), type));
            }
            return result;
        }

        private void ApplyFilter()
        {
            Type filter = null;
            if (_typeFilter.value != AllTypes)
                filter = _types.FirstOrDefault(t => DisplayType(t) == _typeFilter.value);

            _shown.Clear();
            _shown.AddRange(Filter(_all, _search.value, filter, RecentGuids()));
            _list.RefreshItems();
            _emptyLabel.style.display = _shown.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private VisualElement MakeRow()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.paddingLeft = 4f;

            var name = new Label { name = "name" };
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            name.style.minWidth = 160f;
            row.Add(name);

            var kind = new Label { name = "kind" };
            kind.style.minWidth = 80f;
            kind.style.opacity = 0.8f;
            row.Add(kind);

            var path = new Label { name = "path" };
            path.style.opacity = 0.5f;
            path.style.flexShrink = 1f;
            path.style.overflow = Overflow.Hidden;
            row.Add(path);

            row.RegisterCallback<ClickEvent>(_ =>
            {
                if (row.userData is Entry e) Choose(e);
            });
            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            var e = _shown[index];
            row.userData = e;
            var recent = RecentGuids().Contains(e.Guid);
            row.Q<Label>("name").text = (recent ? "★ " : string.Empty) + e.Name;
            row.Q<Label>("kind").text = DisplayType(e.GraphType);
            row.Q<Label>("path").text = e.Path;
            row.tooltip = e.Path;
        }

        private void OnSearchKey(KeyDownEvent evt)
        {
            if ((evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) && _shown.Count > 0)
            {
                Choose(_shown[0]);
                evt.StopPropagation();
            }
        }

        private void Choose(Entry e)
        {
            var graph = AssetDatabase.LoadAssetAtPath<BaseGraph>(e.Path);
            if (graph != null) GraphChosen?.Invoke(graph);
        }
    }
}
