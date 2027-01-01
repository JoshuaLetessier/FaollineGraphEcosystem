using System.Collections.Generic;
using System.Linq;
using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;

namespace Faolline.GraphDialogue.Tests
{
    /// <summary>Localization tables in memory: the editor's views are tested without any of Unity's systems.</summary>
    internal sealed class FakeTableStore : ITableStore
    {
        public readonly List<FakeCollection> Tables = new List<FakeCollection>();

        public UnityLocalizationBackend Backend => UnityLocalizationBackend.BuiltIn;
        public bool IsInUse => true;
        public bool SupportsTakes { get; set; } = true;
        public string CollectionsRoot => "Assets/Fake";
        public IReadOnlyList<string> LocaleCodes { get; set; } = new[] { "en", "fr" };
        public string ProjectLocaleCode => "en";
        public IReadOnlyList<ITableCollection> Collections(TableKind kind) => Tables.Where(t => t.Kind == kind).ToList<ITableCollection>();
        public ITableCollection Find(TableKind kind, string name) => Tables.FirstOrDefault(t => t.Kind == kind && t.Name == name);

        /// <summary>None: this system loads its assets through Addressables.</summary>
        public IReadOnlyList<UnityEngine.AudioClip> DirectlyReferencedSounds() => new List<UnityEngine.AudioClip>();

        public ITableCollection Create(TableKind kind, string name, string parentFolder, ITableCollection sibling)
        {
            var table = new FakeCollection(kind, name, LocaleCodes);
            Tables.Add(table);
            return table;
        }

        internal sealed class FakeCollection : ITableCollection
        {
            public readonly TableKind Kind;
            private readonly List<string> _keys = new List<string>();
            private readonly Dictionary<(string, string), string> _texts = new Dictionary<(string, string), string>();
            private readonly Dictionary<(string, string), UnityEngine.Object> _assets = new Dictionary<(string, string), UnityEngine.Object>();
            private readonly Dictionary<(string, string), VoiceTake> _takes = new Dictionary<(string, string), VoiceTake>();
            private readonly Dictionary<string, string> _notes = new Dictionary<string, string>();

            public FakeCollection(TableKind kind, string name, IReadOnlyList<string> locales)
            {
                Kind = kind;
                Name = name;
                Locales = locales;
            }

            public string Name { get; }
            public string AssetPath => "Assets/Fake/" + Name;
            public IReadOnlyList<UnityEngine.Object> Files => new UnityEngine.Object[0];
            public string ReadProblem => null;
            public IReadOnlyList<string> Keys => _keys;
            public IReadOnlyList<string> Locales { get; }
            public bool HasKey(string key) => _keys.Contains(key);
            public bool EnsureKey(string key) { if (!HasKey(key)) _keys.Add(key); return true; }
            public void RemoveKey(string key) => _keys.Remove(key);
            public void AddLocale(string locale) { }
            public string GetText(string locale, string key) => _texts.TryGetValue((locale, key), out var v) ? v : null;
            public void SetText(string locale, string key, string value) => _texts[(locale, key)] = value;
            public UnityEngine.Object GetAsset(string locale, string key) => _assets.TryGetValue((locale, key), out var v) ? v : null;
            public void SetAsset(string locale, string key, UnityEngine.Object asset) => _assets[(locale, key)] = asset;
            public string GetNote(string key) => _notes.TryGetValue(key, out var v) ? v : null;
            public void SetNote(string key, string note) => _notes[key] = note;
            public VoiceTake GetTake(string locale, string key) => _takes.TryGetValue((locale, key), out var v) ? v : null;
            public void SetTake(string locale, string key, VoiceTake take) => _takes[(locale, key)] = take;
            public void MarkDirty() { }
        }
    }
}
