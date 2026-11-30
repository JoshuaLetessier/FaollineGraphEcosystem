using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Faolline.GraphCore.Editor
{
    /// <summary>
    /// Named start values for an editor Run ("quest done", "no gold"…): variables and collections saved per graph in
    /// the local EditorPrefs, one of them selected and applied to every Run / Restart of that graph. Local to the
    /// machine, never in the graph asset.
    /// </summary>
    public static class RunScenarios
    {
        [Serializable]
        private sealed class Store { public List<Scenario> Scenarios = new List<Scenario>(); public string Selected; }

        [Serializable]
        private sealed class Scenario
        {
            public string Name;
            public List<Value> Variables = new List<Value>();
            public List<Bag> Collections = new List<Bag>();
        }

        [Serializable]
        private sealed class Value { public string Key; public string Type; public string Text; }

        [Serializable]
        private sealed class Bag { public string Key; public List<string> Items = new List<string>(); public List<int> Counts = new List<int>(); }

        private const string PrefPrefix = "Faolline.GraphCore.RunScenarios.";

        /// <summary>The EditorPrefs key of <paramref name="graph"/>'s scenarios: its asset GUID, or its name.</summary>
        public static string GraphKey(BaseGraph graph)
        {
            if (graph == null) return null;
            var path = AssetDatabase.GetAssetPath(graph);
            var guid = string.IsNullOrEmpty(path) ? null : AssetDatabase.AssetPathToGUID(path);
            return PrefPrefix + (string.IsNullOrEmpty(guid) ? "mem:" + graph.name : guid);
        }

        private static Store Load(BaseGraph graph)
        {
            var key = GraphKey(graph);
            if (key == null) return new Store();
            var json = EditorPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(json)) return new Store();
            try { return JsonUtility.FromJson<Store>(json) ?? new Store(); }
            catch { return new Store(); }
        }

        private static void Save(BaseGraph graph, Store store)
        {
            var key = GraphKey(graph);
            if (key == null) return;
            if (store.Scenarios.Count == 0 && string.IsNullOrEmpty(store.Selected)) EditorPrefs.DeleteKey(key);
            else EditorPrefs.SetString(key, JsonUtility.ToJson(store));
        }

        /// <summary>The scenario names saved for <paramref name="graph"/>, in creation order.</summary>
        public static List<string> Names(BaseGraph graph)
        {
            var names = new List<string>();
            foreach (var s in Load(graph).Scenarios) names.Add(s.Name);
            return names;
        }

        /// <summary>The scenario applied at each Run of <paramref name="graph"/>, or null (the graph's own defaults).</summary>
        public static string Selected(BaseGraph graph)
        {
            var store = Load(graph);
            return store.Scenarios.Exists(s => s.Name == store.Selected) ? store.Selected : null;
        }

        /// <summary>Selects the scenario applied at each Run (null: none).</summary>
        public static void Select(BaseGraph graph, string name)
        {
            var store = Load(graph);
            store.Selected = name;
            Save(graph, store);
        }

        /// <summary>Saves <paramref name="context"/>'s variables and collections as <paramref name="name"/> (replacing one of that name).</summary>
        public static void SaveFrom(BaseGraph graph, string name, BaseContext context)
        {
            if (graph == null || string.IsNullOrWhiteSpace(name) || context == null) return;
            name = name.Trim();
            var scenario = new Scenario { Name = name };
            foreach (var kv in context.GetAllVariables())
            {
                var type = TypeName(kv.Value);
                if (type == null) continue;
                scenario.Variables.Add(new Value { Key = kv.Key, Type = type, Text = Format(kv.Value) });
            }
            foreach (var kv in context.GetAllCollections())
            {
                var bag = new Bag { Key = kv.Key };
                foreach (var (item, count) in context.GetCollectionWithCounts(kv.Key))
                {
                    bag.Items.Add(item);
                    bag.Counts.Add(count);
                }
                scenario.Collections.Add(bag);
            }
            var store = Load(graph);
            store.Scenarios.RemoveAll(s => s.Name == name);
            store.Scenarios.Add(scenario);
            store.Selected = name;
            Save(graph, store);
        }

        /// <summary>Deletes the scenario <paramref name="name"/> (and unselects it).</summary>
        public static void Delete(BaseGraph graph, string name)
        {
            var store = Load(graph);
            store.Scenarios.RemoveAll(s => s.Name == name);
            if (store.Selected == name) store.Selected = null;
            Save(graph, store);
        }

        /// <summary>
        /// Writes the selected scenario of <paramref name="graph"/> into <paramref name="context"/> (variables set,
        /// collections replaced). Returns the scenario name, or null when none is selected.
        /// </summary>
        public static string ApplySelected(BaseGraph graph, BaseContext context)
        {
            var name = Selected(graph);
            if (name == null || context == null) return null;
            var scenario = Load(graph).Scenarios.Find(s => s.Name == name);
            foreach (var v in scenario.Variables) SetTyped(context, v.Key, v.Type, v.Text);
            foreach (var bag in scenario.Collections)
            {
                context.ClearCollection(bag.Key);
                for (int i = 0; i < bag.Items.Count; i++)
                    context.AddToCollection(bag.Key, bag.Items[i], i < bag.Counts.Count ? Mathf.Max(1, bag.Counts[i]) : 1);
            }
            return name;
        }

        /// <summary>Forgets every scenario of <paramref name="graph"/> (tests).</summary>
        public static void Clear(BaseGraph graph)
        {
            var key = GraphKey(graph);
            if (key != null) EditorPrefs.DeleteKey(key);
        }

        private static string TypeName(object value)
        {
            switch (value)
            {
                case bool _: return "bool";
                case int _: return "int";
                case float _: return "float";
                case string _: return "string";
                default: return null;
            }
        }

        private static string Format(object value)
            => value is float f ? f.ToString("R", CultureInfo.InvariantCulture) : Convert.ToString(value, CultureInfo.InvariantCulture);

        private static void SetTyped(BaseContext context, string key, string type, string text)
        {
            switch (type)
            {
                case "bool": context.Set(key, text == "True" || text == "true"); break;
                case "int": if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)) context.Set(key, i); break;
                case "float": if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) context.Set(key, f); break;
                case "string": context.Set(key, text ?? string.Empty); break;
            }
        }
    }
}
