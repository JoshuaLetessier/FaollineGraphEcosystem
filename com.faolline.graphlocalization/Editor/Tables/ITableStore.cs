using System.Collections.Generic;

namespace Faolline.GraphLocalization.Editor
{
    internal enum TableKind { Text, Asset }

    /// <summary>
    /// The tables of one of Unity's localization systems. Holds no build rule: <see cref="TableBuild"/> has them all,
    /// so both systems build, check and import the same way. Implementations are discovered by <see cref="TableStores"/>
    /// and need a parameterless constructor.
    /// </summary>
    internal interface ITableStore
    {
        UnityLocalizationBackend Backend { get; }

        /// <summary>Whether the project has settings for this system and was not converted away from it.</summary>
        bool IsInUse { get; }

        /// <summary>
        /// Folder under which every lib's collections live (one subfolder per lib). Differs per system: a converted
        /// project keeps its old tables, and both systems name the collection asset the same.
        /// </summary>
        string CollectionsRoot { get; }

        /// <summary>Whether the tables can hold a note per key and a <see cref="VoiceTake"/> per cell.</summary>
        bool SupportsTakes { get; }

        /// <summary>The project's locale codes, in their configured order.</summary>
        IReadOnlyList<string> LocaleCodes { get; }

        /// <summary>The project's default locale code, or null.</summary>
        string ProjectLocaleCode { get; }

        IReadOnlyList<ITableCollection> Collections(TableKind kind);

        ITableCollection Find(TableKind kind, string name);

        /// <summary>
        /// Creates a collection in <c>{parentFolder}/{name}</c>, loaded and packaged the same way as
        /// <paramref name="sibling"/> when the system lets the project choose (null: the project's default).
        /// </summary>
        ITableCollection Create(TableKind kind, string name, string parentFolder, ITableCollection sibling);

        /// <summary>
        /// The sounds the tables reference directly, each once: those Unity loads along with the tables when their import
        /// preloads them.
        /// </summary>
        IReadOnlyList<UnityEngine.AudioClip> DirectlyReferencedSounds();
    }

    /// <summary>A recording, in one language: where it stands and the text it was recorded from.</summary>
    internal sealed class VoiceTake
    {
        public VoiceTakeState State;
        public string RecordedText;
    }

    /// <summary>One table collection: a set of keys, and a table of cells per locale.</summary>
    internal interface ITableCollection
    {
        string Name { get; }
        string AssetPath { get; }

        /// <summary>The asset files of the collection, the collection itself last.</summary>
        IReadOnlyList<UnityEngine.Object> Files { get; }

        /// <summary>Why the game cannot read the tables, with what to do about it; null when it can.</summary>
        string ReadProblem { get; }

        IReadOnlyList<string> Keys { get; }
        bool HasKey(string key);

        /// <summary>
        /// Adds a key if missing. False when it could not be added. In an asset collection the key also gets an empty
        /// cell when the system would otherwise show it as a text to fill in.
        /// </summary>
        bool EnsureKey(string key);

        /// <summary>Removes a key and its cells in every locale.</summary>
        void RemoveKey(string key);

        /// <summary>The locales this collection has a table for.</summary>
        IReadOnlyList<string> Locales { get; }
        void AddLocale(string locale);

        /// <summary>The text of a cell, or null when the cell does not exist.</summary>
        string GetText(string locale, string key);

        /// <summary>Writes a cell of an existing key.</summary>
        void SetText(string locale, string key, string value);

        /// <summary>The asset of a cell, or null.</summary>
        UnityEngine.Object GetAsset(string locale, string key);

        /// <summary>
        /// Assigns the asset of an existing key, or empties the cell (null). The asset has to be saved in the project.
        /// It is stored the way the cell already stores its own.
        /// </summary>
        void SetAsset(string locale, string key, UnityEngine.Object asset);

        /// <summary>The note of a key, shared by every language; null when it has none or they are not supported.</summary>
        string GetNote(string key);

        /// <summary>Writes the note of an existing key; null or empty removes it.</summary>
        void SetNote(string key, string note);

        /// <summary>What is known of a cell's recording; null when nothing is.</summary>
        VoiceTake GetTake(string locale, string key);

        /// <summary>Writes a cell's recording information; null removes it.</summary>
        void SetTake(string locale, string key, VoiceTake take);

        void MarkDirty();
    }
}
