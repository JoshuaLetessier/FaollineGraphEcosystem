using Faolline.GraphLocalization;
using Faolline.GraphLocalization.Editor;
using System;
using System.Collections.Generic;
using System.Linq;
using Faolline.Graph;
using UnityEditor;
using UnityEngine;

namespace Faolline.Graph.Localization.Editor
{
    /// <summary>What a spoken line still lacks in one language.</summary>
    public enum LocalizedLineStatus
    {
        Complete,
        MissingText,
        MissingVoice,
        /// <summary>The voice is marked <see cref="VoiceTakeState.ToRedo"/>, or its text changed since it was recorded.</summary>
        VoiceToRedo
    }

    /// <summary>
    /// The texts and voices of one graph's nodes, read from and written to its localization tables: the two tables Unity
    /// keeps apart (<c>{graph}_Text</c> and <c>{graph}_Audio</c>) seen as one, for a graph lib's editor UI. The same
    /// files as Unity's own table window, so both can be used.
    /// <para>
    /// Every write can be undone and is saved with the project (the graph editor's Save). Views refresh on
    /// <see cref="Changed"/>.
    /// </para>
    /// </summary>
    public sealed class LocalizedLineTable
    {
        private readonly BaseGraph _graph;
        private readonly Func<BaseNodeData, string> _keyOf;
        private readonly ITableStore _store;
        private readonly LocalizationSettingsAsset _settings;
        private readonly Action _build;

        private ITableCollection _texts;
        private ITableCollection _voices;

        /// <summary>
        /// Raised after a write, with its graph; with null when an Undo, a Redo or a build may have changed any of them
        /// (a build can also create tables: <see cref="Reload"/>).
        /// </summary>
        public static event Action<BaseGraph> Changed;

        static LocalizedLineTable()
        {
            Undo.undoRedoPerformed += () => Changed?.Invoke(null);
            LocalizationBuilderCore.TablesBuilt += () => Changed?.Invoke(null);
        }

        /// <param name="keyOf">The localization key of a node's text, also the one of its voice.</param>
        public LocalizedLineTable(BaseGraph graph, Func<BaseNodeData, string> keyOf)
            : this(graph, keyOf, LocalizationSettingsLoader.Load(), TableStores.Active, LocalizationBuilderCore.BuildAll) { }

        internal LocalizedLineTable(BaseGraph graph, Func<BaseNodeData, string> keyOf, LocalizationSettingsAsset settings,
            ITableStore store, Action build)
        {
            _graph = graph;
            _keyOf = keyOf;
            _settings = settings;
            _store = store;
            _build = build;
            Reload();
        }

        /// <summary>Looks the graph's tables up again (after a build, or a renamed graph).</summary>
        public void Reload()
        {
            _texts = _voices = null;
            Locales = Array.Empty<string>();
            SourceLocale = null;
            CanBuild = false;
            Problem = FindProblem();
            if (_store == null || _graph == null) return;

            Locales = _store.LocaleCodes;
            if (Locales.Count > 0) SourceLocale = TableBuild.SourceLocale(_store, string.Empty, _settings != null ? _settings.UnitySourceLocale : null, warn: false);
            if (Problem != null) return;

            var table = LocalizationTableNames.ForGraph(_graph.name);
            _texts = _store.Find(TableKind.Text, LocalizationTableNames.TextCollection(table));
            _voices = _store.Find(TableKind.Asset, LocalizationTableNames.AssetCollection(table, "Audio"));
            if (_texts != null) return;
            Problem = "This graph has no localization table yet.";
            CanBuild = true;
        }

        private string FindProblem()
        {
            if (_graph == null) return "No graph.";
            if (_settings == null || _settings.Mode != LocalizationMode.UnityLocalization)
                return "The texts are in CSV files. To edit them here, with their voices, set the mode of the localization " +
                       "settings to Unity Localization.";
            if (_store == null) return "This project has no Unity localization: install com.unity.localization, or use Unity 6.7 or later.";
            if (_store.LocaleCodes.Count == 0) return "No language: add them in Project Settings ▸ Localization.";
            if (!_settings.GeneratesStringTables) return "The localization settings only build the voice tables: set Unity Table Mode to Both.";
            return EditorUtility.IsPersistent(_graph) ? null : "Save this graph as an asset first.";
        }

        // ── State ────────────────────────────────────────────────────────────────

        /// <summary>Why the texts cannot be edited, with what to do about it; null when they can.</summary>
        public string Problem { get; private set; }

        /// <summary>Whether <see cref="Build"/> solves <see cref="Problem"/>.</summary>
        public bool CanBuild { get; private set; }

        /// <summary>Whether the project builds voice tables. When false, <see cref="EnableVoices"/> turns them on.</summary>
        public bool VoicesEnabled => _settings != null && _settings.GeneratesAssetTables;

        /// <summary>Whether notes and take states can be stored: with the localization built into Unity 6.7 and later.</summary>
        public bool SupportsTakes => _store != null && _store.SupportsTakes;

        /// <summary>The project's languages, in their configured order.</summary>
        public IReadOnlyList<string> Locales { get; private set; }

        /// <summary>The language the graph is written in.</summary>
        public string SourceLocale { get; private set; }

        /// <summary>Builds the project's localization tables, then opens this graph's.</summary>
        public void Build()
        {
            _build();
            Reload();
            Changed?.Invoke(_graph);
        }

        /// <summary>Makes the project build the voice tables next to the text ones, then builds them.</summary>
        public void EnableVoices()
        {
            if (_settings == null || VoicesEnabled) return;
            var settings = new SerializedObject(_settings);
            settings.FindProperty("_unityTableMode").intValue = (int)UnityTableMode.Both;
            settings.ApplyModifiedProperties();
            Build();
        }

        // ── Nodes ────────────────────────────────────────────────────────────────

        private LocalizedAssetFlags Flags(BaseNodeData node)
            => _graph is ILocalizedGraph localized && node != null ? localized.LocalizationFlags.GetFlags(node.Id) : LocalizedAssetFlags.None;

        private void AddFlags(BaseNodeData node, LocalizedAssetFlags added)
        {
            var flags = Flags(node);
            if ((flags & added) != added) SetFlags(node, flags | added);
        }

        private void SetFlags(BaseNodeData node, LocalizedAssetFlags flags)
        {
            if (!(_graph is ILocalizedGraph localized) || node == null) return;
            RecordGraph("Edit Line Localization");
            localized.LocalizationFlags.SetFlags(node.Id, flags);
            EditorUtility.SetDirty(_graph);
        }

        private void RecordGraph(string name) => Undo.RegisterCompleteObjectUndo(_graph, name);

        /// <summary>False when the node's text is left out of the tables (its Text flag is off).</summary>
        public bool IsLocalized(BaseNodeData node) => (Flags(node) & LocalizedAssetFlags.Text) != 0;

        /// <summary>Puts the node's text in the tables again.</summary>
        public void Localize(BaseNodeData node)
        {
            AddFlags(node, LocalizedAssetFlags.Text);
            Changed?.Invoke(_graph);
        }

        /// <summary>Whether the node is expected to have a voice.</summary>
        public bool IsVoiced(BaseNodeData node) => (Flags(node) & LocalizedAssetFlags.Audio) != 0;

        /// <summary>Sets whether the node needs a voice. Refused (false) for a node that has a voice or a note: remove them first.</summary>
        public bool SetVoiced(BaseNodeData node, bool voiced)
        {
            if (node == null || (!voiced && HasRecordings(node))) return false;
            if (voiced) AddFlags(node, LocalizedAssetFlags.Audio);
            else SetFlags(node, Flags(node) & ~LocalizedAssetFlags.Audio);
            Changed?.Invoke(_graph);
            return true;
        }

        /// <summary>Whether the node has a voice in any language, or a note.</summary>
        public bool HasRecordings(BaseNodeData node)
            => !string.IsNullOrEmpty(GetNote(node)) || Locales.Any(l => GetVoice(l, node) != null);

        // ── Texts ────────────────────────────────────────────────────────────────

        /// <summary>
        /// The node's text in <paramref name="locale"/>, empty when it has none. In the source language, a text the
        /// tables don't have yet is the node's title: the next build puts it there.
        /// </summary>
        public string GetText(string locale, BaseNodeData node)
        {
            var key = Key(node);
            if (key == null) return string.Empty;
            var text = _texts?.GetText(locale, key);
            return string.IsNullOrEmpty(text) && locale == SourceLocale ? node.Title ?? string.Empty : text ?? string.Empty;
        }

        /// <summary>Writes the node's text. In the source language the node's title follows, so the two never differ.</summary>
        public void SetText(string locale, BaseNodeData node, string text)
        {
            var key = Key(node);
            if (_texts == null || key == null || GetText(locale, node) == (text ?? string.Empty) && !SourceTextDiffers(node)) return;

            AddFlags(node, LocalizedAssetFlags.Text);
            if (locale == SourceLocale && node.Title != text)
            {
                RecordGraph("Edit Line Text");
                node.Title = text;
                EditorUtility.SetDirty(_graph);
            }
            Write(_texts, locale, key, "Edit Line Text", () => _texts.SetText(locale, key, text ?? string.Empty));
        }

        /// <summary>
        /// Whether the node's title no longer is the text of the tables, which is the one the game shows. Happens when
        /// either is edited on its own. <see cref="SetText"/> in the source language brings them together.
        /// </summary>
        public bool SourceTextDiffers(BaseNodeData node)
        {
            var key = Key(node);
            var text = key != null && SourceLocale != null ? _texts?.GetText(SourceLocale, key) : null;
            return !string.IsNullOrEmpty(text) && GraphTextSync.Comparable(text) != GraphTextSync.Comparable(node.Title);
        }

        // ── Voices ───────────────────────────────────────────────────────────────

        public AudioClip GetVoice(string locale, BaseNodeData node)
        {
            var key = Key(node);
            return key != null ? _voices?.GetAsset(locale, key) as AudioClip : null;
        }

        /// <summary>
        /// Assigns the node's voice in <paramref name="locale"/>, or removes it (null). Marks the node as voiced, builds
        /// the voice table when the graph has none, and starts a new take: provisional, recorded from the current text.
        /// False when the voice could not be stored (<see cref="VoicesEnabled"/>, or a clip that is not a project asset).
        /// </summary>
        public bool SetVoice(string locale, BaseNodeData node, AudioClip clip)
        {
            var key = Key(node);
            if (key == null || (clip != null && !EditorUtility.IsPersistent(clip))) return false;
            if (clip == null && _voices == null) return true;
            if (!EnsureVoiceCell(node, key)) return false;

            Write(_voices, locale, key, clip != null ? "Assign Voice" : "Remove Voice", () =>
            {
                _voices.SetAsset(locale, key, clip);
                _voices.SetTake(locale, key, clip == null ? null
                    : new VoiceTake { State = VoiceTakeState.Provisional, RecordedText = GetText(locale, node) });
            });
            return true;
        }

        private bool EnsureVoiceCell(BaseNodeData node, string key)
        {
            if (Problem != null || !VoicesEnabled) return false;
            AddFlags(node, LocalizedAssetFlags.Text | LocalizedAssetFlags.Audio);
            if (_voices == null) Build();
            return _voices != null;
        }

        /// <summary>The note for whoever records the node, the same in every language; empty when there is none.</summary>
        public string GetNote(BaseNodeData node)
        {
            var key = Key(node);
            return (key != null ? _voices?.GetNote(key) : null) ?? string.Empty;
        }

        /// <summary>Writes the recording note. Marks the node as voiced. False when it could not be stored.</summary>
        public bool SetNote(BaseNodeData node, string note)
        {
            var key = Key(node);
            if (key == null || !SupportsTakes) return false;
            if (GetNote(node) == (note ?? string.Empty)) return true;
            if (!EnsureVoiceCell(node, key)) return false;
            Write(_voices, null, key, "Edit Recording Note", () => _voices.SetNote(key, note));
            return true;
        }

        /// <summary><see cref="VoiceTakeState.None"/> without a voice, or for one assigned in Unity's table window.</summary>
        public VoiceTakeState GetTakeState(string locale, BaseNodeData node)
            => GetVoice(locale, node) != null ? _voices.GetTake(locale, Key(node))?.State ?? VoiceTakeState.None : VoiceTakeState.None;

        public void SetTakeState(string locale, BaseNodeData node, VoiceTakeState state)
            => EditTake(locale, node, "Edit Take State", take => take.State = state);

        /// <summary>The text the voice was recorded from, when it is no longer the node's one; null otherwise.</summary>
        public string OutdatedRecordedText(string locale, BaseNodeData node)
        {
            if (GetVoice(locale, node) == null) return null;
            var recorded = _voices.GetTake(locale, Key(node))?.RecordedText;
            return recorded != null && GraphTextSync.Comparable(recorded) != GraphTextSync.Comparable(GetText(locale, node)) ? recorded : null;
        }

        /// <summary>The voice still suits the text, although it changed: compare with the current one from now on.</summary>
        public void AcceptTextChange(string locale, BaseNodeData node)
            => EditTake(locale, node, "Keep Voice", take => take.RecordedText = GetText(locale, node));

        private void EditTake(string locale, BaseNodeData node, string undoName, Action<VoiceTake> edit)
        {
            if (!SupportsTakes || GetVoice(locale, node) == null) return;
            var key = Key(node);
            // A voice assigned in Unity's window has no take yet: it is tracked from now on.
            var take = _voices.GetTake(locale, key) ?? new VoiceTake { RecordedText = GetText(locale, node) };
            edit(take);
            Write(_voices, locale, key, undoName, () => _voices.SetTake(locale, key, take));
        }

        public LocalizedLineStatus GetStatus(string locale, BaseNodeData node)
        {
            if (string.IsNullOrEmpty(GetText(locale, node))) return LocalizedLineStatus.MissingText;
            if (GetVoice(locale, node) == null)
                return IsVoiced(node) ? LocalizedLineStatus.MissingVoice : LocalizedLineStatus.Complete;
            return GetTakeState(locale, node) == VoiceTakeState.ToRedo || OutdatedRecordedText(locale, node) != null
                ? LocalizedLineStatus.VoiceToRedo
                : LocalizedLineStatus.Complete;
        }

        // ── Writing ──────────────────────────────────────────────────────────────

        private string Key(BaseNodeData node)
        {
            var key = node != null ? _keyOf(node) : null;
            return string.IsNullOrEmpty(key) ? null : key;
        }

        private void Write(ITableCollection collection, string locale, string key, string undoName, Action write)
        {
            if (locale != null && !collection.Locales.Contains(locale)) collection.AddLocale(locale);
            Undo.RegisterCompleteObjectUndo(collection.Files.Where(f => f != null).ToArray(), undoName);
            if (!collection.EnsureKey(key)) return;
            write();
            collection.MarkDirty();
            Changed?.Invoke(_graph);
        }
    }
}
