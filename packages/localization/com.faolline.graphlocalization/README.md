# com.faolline.graphlocalization

**Version**: 0.17.0 — **Unity**: 6000.7+ — **Depends on**: `com.faolline.graph.core` ≥ 0.51.0, `com.faolline.foundation.editor` ≥ 0.1.0

Provider-agnostic localization for the Faolline graph ecosystem. Resolves localized text at runtime
through a pluggable `ILocalizationProvider`, and builds translation tables from your graphs at edit
time (CSV or Unity's own localization tables). Other libs (e.g. `com.faolline.graphdialoguesystem`)
resolve their text through this package without taking a hard dependency on any specific backend.

---

## Installation

Use the **module selector** (recommended): install `com.faolline.graph.core`, then
**Window ▸ Faolline ▸ Graph Ecosystem Modules** and tick *Graph Localization*.

Or add it directly — **Package Manager ▸ + ▸ Add package from git URL**:

```
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/localization/com.faolline.graphlocalization#master
```

Pin `#master` to a tag (e.g. `#graphlocalization-v0.1.0`) for reproducible installs.

---

## Concepts

| Type | Role |
|------|------|
| `ILocalizationProvider` | Resolves a key → localized string for a locale. |
| `CsvLocalizationProvider` | Self-contained provider parsing a `Key,locale1,locale2,…` CSV. Merge several with `Append`. |
| `UnityLocalizationProvider` | Reads the tables of the **com.unity.localization** package (compiled only when it is installed). Searches all collections in the manifest and falls back across locales. |
| `BuiltInLocalizationProvider` | The same over the localization built into **Unity 6.7** (no package needed). |
| `LocalizationContext` | Ambient `Current` settings (provider + locale + strict mode). |
| `LocalizationSettingsAsset` | Project-wide config (mode, locales, validation, strict mode); creates the runtime provider. |
| `GraphLocalizationManifest` | Build-time index (in `Resources`) of the collections/CSV files produced per lib, so the runtime provider can resolve keys spread across per-graph files. |
| `LocalizationDatabase` | Per-lib index of keys (built from graphs by adapters). |
| `IGraphLocalizationAdapter` | Implement (parameterless ctor) to feed your graphs' keys into the build — **auto-discovered** via `TypeCache`. |

---

## Build workflow

1. **Faolline ▸ Localization ▸ Build All Tables** — scans every adapter, writes a per-lib
   `LocalizationDatabase`, then exports to the configured backend:
   - **Csv** → one CSV per graph under `Assets/Localization/Csv/<lib>/`
   - **UnityLocalization** → one table collection per graph (+ one per global-key group, under `_Global`), in
     `Assets/Localization/ResourceTables/<lib>/` with Unity 6.7's built-in localization, in
     `Assets/Localization/Collections/<lib>/` with the `com.unity.localization` package
   - both indexed by `Assets/Resources/GraphLocalizationManifest.asset`
2. **Faolline ▸ Localization ▸ Dashboard** — review coverage per lib/locale.
3. Translate the empty entries, rebuild as graphs change.

### The table is the reference

The build only fills **empty** cells and never overwrites a filled one. The text an adapter reports for a key (its
`DefaultHint`: a node `Title`, a speaker name…) is a **seed**: it is copied into the source-language cell the first
time the key is built, and the table is the reference from then on — the runtime only reads the table. Edit texts in
the table, not in the graph.

A graph text that no longer matches its table (the graph view is out of date, or someone edited the graph instead of
the table) is reported, never fixed silently:

- every build logs one warning per lib listing the mismatches (category `GraphLocalization.Validation`);
- **Faolline ▸ Localization ▸ Check Graph Texts Against Tables** gives the same report without building;
- **Faolline ▸ Localization ▸ Update Graph Texts From Tables** copies the table text back into the graphs (Undo).

The source language is the one the build pre-fills: the settings' Unity Source Locale (else the Project Locale, else
the first locale) for Unity Localization, the first CSV locale for CSV. Surrounding whitespace and line-ending style
are ignored; an empty cell is not a mismatch (the next build fills it).

From code (e.g. a project content validator):

```csharp
var drifts = GraphTextSync.FindDrifts();                 // Faolline.GraphLocalization.Editor
foreach (var d in drifts)
    Debug.LogWarning($"{d.GraphName} / {d.Key}: graph '{d.GraphText}' ≠ table '{d.TableText}'");
GraphTextSync.Apply(drifts[0]);                          // one fix: table text → graph (Undo + save)
GraphTextSync.ApplyAll(drifts);                          // or all of them
```

The write-back goes through the lib's adapter: `BaseGraphLocalizationAdapter<TGraph>` subclasses override
`ApplyGraphText(TGraph, GraphTextDrift)` (and `ApplyGlobalText(GraphTextDrift)` for global keys); an adapter without
them reports its mismatches but leaves them alone.

### Modes

- **Backend** (`LocalizationSettingsAsset.Mode`): `Csv` (default) or `UnityLocalization`.
- **Build validation** (`LocaleValidationMode`): `Permissive` / `Warn` (default) / `Strict`.
- **Runtime strictness** (`LocalizationStrictMode`): `Permissive` / `Audit` (default) / `Strict`.

### Unity 6.7 and the built-in localization

Unity 6.7 has its own localization (Resource Tables), without a package. The `UnityLocalization` mode works with both,
with the same tools and the same results: build, carried translations, coverage, *Check / Update Graph Texts*, CSV
import, language picker, voices, per-chapter tables. The system is chosen for you, and shown in the settings inspector
and the dashboard:

| Project | Tables |
|---|---|
| Unity before 6.7 | `com.unity.localization` |
| Unity 6.7+, package installed with its settings, not converted | `com.unity.localization` |
| Unity 6.7+, converted, or without the package | built-in |

**A new 6.7 project**: create the settings and the languages in *Project Settings ▸ Localization*, set the mode to
`UnityLocalization`, build.

**Converting an existing project** is optional. Unity's conversion cannot be undone, so start from a committed
project:

1. Run Unity's *Upgrade to Built-in Localization*. Leave *Delete old collections* **off**: step 3 needs them.
2. Unity puts every table together in one folder. Choose **File Tables** when asked: they go back to the same
   subfolders as before, under `Assets/Localization/ResourceTables/`.
3. **Faolline ▸ Localization ▸ Verify Conversion To Built-in Localization** compares every text and asset with the old
   tables and lists what differs. It changes nothing.
4. **Build All Tables**. It continues on the converted tables, and lists those no graph uses any more.
5. Delete `Assets/Localization/Collections` once everything is verified.

If you package tables per chapter with *Addressable Group Rules*, choose *Keep Addressables* in the wizard and set the
rule's **Resource Tables Resolver** as your String/Asset Tables ones: until then Unity groups the converted tables by
language.

Good to know:

- Texts and their voices stay in separate tables (`X_Text`, `X_Audio`): they share the same key, and the game can load
  voices in another language than the texts. The dialogue editor shows and edits them together.
- Content sources: Direct References, Resources and Addressables work. *Data Files (JSON)* only loads
  asynchronously, while graph texts are read at once: the build warns about it.
- New tables use the same content source as the lib's other tables, else the one selected in Unity's settings.
- Unity 6.7.0 can drop the Addressables content source from its settings when the Editor starts. This package
  restores it.

### CLI batch import — unattended / CI (UnityLocalization backend, 0.9.0)

`TranslationImportBatch.Run` via `-executeMethod` imports externally-authored translation CSVs (e.g. from
a dialogue tool's export) into the table collections the build already created — it never creates
a collection itself, so importing into one that doesn't exist yet fails loudly instead of skipping silently:

```
Unity.exe -batchmode -quit -projectPath <path> \
  -executeMethod Faolline.GraphLocalization.Unity.Editor.TranslationImportBatch.Run \
  -dialogueTranslationsDir Assets/Data/Translations \
  -speakersCsv Assets/Data/Translations/speakers.csv
```

`-dialogueTranslationsDir <path>` imports every `*.csv` in the folder into the collection of the graph the
file is named after (`LocalizationTableNames.ForGraph`, the same rule the graph sync used to create it);
`-speakersCsv <path>` takes a single CSV of global keys (e.g. a dialogue tool's `speakers.csv`) and routes
each row to the collection holding its key — speaker names live in one collection per group (see *Global keys
& groups* below). A key held by no collection, or by several, is reported and skipped; the other rows are still
imported. Locale columns are matched by locale code (`fr`, or Unity's own `French(fr)` header); a column
matching no project locale is reported. At least one of the two flags is required. Exits `0` only if every
requested import succeeded. The command is the same for both of Unity's localization systems.

---

## Runtime usage

```csharp
// Resolve through the ambient context (configured by the settings asset):
string text = LocalizationContext.Resolve("line_intro");

// Or inject a provider explicitly:
var provider = new CsvLocalizationProvider(csvText, "en");
string greeting = provider.Resolve("speaker_npc_mayor", "en");
```

### Table-targeted lookups (separately-packaged tables, e.g. Addressables)

Keys live in many tables: one per graph (`{graph}_Text`) and one per global-key group (`{Lib}_{Group}_Text`).
A caller that knows a key's table should ask that table only, so tables packaged separately (say, one Addressables
group per chapter) are never loaded for nothing:

```csharp
// Opens only DLG_001_Text with a table-aware backend; any other provider gets the classic Resolve(key, locale).
string text = TableScopedLookup.Resolve(provider, LocalizationTableNames.ForGraph("DLG_001"), "line_abc", locale);
```

- `ITableScopedLocalizationProvider` / `ITableScopedLocalizedAssetProvider` are **optional** companions of the
  provider interfaces — existing custom providers keep working unchanged. The Unity Localization providers
  implement them; the CSV provider (which loads everything up front anyway) does not need to.
- A key missing from its designated table is a missing text (the `#key` marker) — no other table is searched. A
  table the build manifest doesn't know (e.g. a graph renamed `X(Clone)` by `Instantiate`) falls back to the
  classic search, warned once per table.
- The dialogue and quest libs already pass their tables (owning graph, speaker group, quest graph).
- Assigning tables to Addressables groups stays your project's configuration (Unity's *Addressable Group Rules*); this lib only produces separable tables and stops loading them all.

### Asset Tables & per-node filtering

- **One Asset Table per flag type**: localized assets (audio, sprites, etc.) are organized into separate
  tables by flag type, so each asset kind has its own build/resolution pipeline.
- **Per-node `LocalizedAssetFlags` filtering**: nodes declare which asset flags they use; the build and
  runtime resolve only the relevant asset tables for each node, avoiding unnecessary lookups.
- **The settings must build them**: set *Unity Table Mode* to **Both**. With *Text*, the build warns when nodes ask for
  assets.
- **An assigned asset is never dropped for a ticked-off box**: the build keeps it and says so. It goes away with its
  node, or when you empty the cell. Renaming a graph carries its assets into the new table, like its texts.

### Voices in another language than the texts

```csharp
LocalizationContext.Current.CurrentLocale = "fr";   // French texts
LocalizationContext.Current.VoiceLocale   = "en";   // English voices; null (default): the language of the texts
```

Read for every line, so a change applies from the next one. A line without a voice in that language follows the
fallback languages set in Unity's localization settings, else it stays silent. Your options menu saves the player's
choice. A custom asset provider supports it by implementing `ILocaleScopedLocalizedAssetProvider`.

### Voices and memory

With Unity's default settings (*Direct References*, sounds imported with **Preload Audio Data**), every voice of every
language is loaded at launch. Measured on a phone, 2 200 voices of 3.8 s (mono, 44.1 kHz), audio memory:

| Setup | At launch | After 120 lines |
|---|---|---|
| Direct References, default import | 675 MB | 675 MB |
| Direct References, Preload Audio Data off | 1 MB | 12 MB |
| Addressables, default import | 1 MB | 51 MB |

- **By default, keep Direct References and untick Preload Audio Data** on the voice files. A voice is then loaded when
  its line plays it. On the same phone that took 18 ms for a 3.8 s voice (27 ms at most, over 30 voices), on the main
  thread; longer voices were not measured.
- **Use Addressables** to download languages separately, to update voices without republishing the game, or when the
  project already uses it. It does not need the import change to stay light at launch.

The editor's *Voices* list and the build warn when sounds are loaded at launch. `com.faolline.graphdialoguesystem`
unloads the voices of a dialogue once it is over; if you play voices yourself, `AudioClip.UnloadAudioData` frees them
(`Resources.UnloadUnusedAssets` does not).

### Texts and voices in a graph lib's editor

`LocalizedLineTable` (editor) reads and writes the text, voice, take and note of a graph's nodes in their two tables as
one, with Undo. The dialogue inspector and its *Voices* list are built on it. With Unity 6.7's built-in localization it
also stores, per voice, its state (*Provisional*, *Final*, *To redo*) and the text it was recorded from, and one note per
line (Unity's own *Comment*). The `com.unity.localization` package tables hold texts and voices only.

### Provider API

- **`SetLocale()` on `ILocalizationProvider`**: change the active locale at runtime without
  reconstructing the provider. Implementations update their resolution and notify subscribers.
- **Auto-create settings + auto-rebuild on graph save**: the first build auto-creates a
  `LocalizationSettingsAsset` if none exists, and saving a graph in the editor triggers an automatic
  table rebuild (toggle: `LocalizationSettingsAsset.AutoBuild`, default **on** — disable it for large
  projects where the rebuild is slow) so translations stay in sync with authoring changes.

---

To extend the build, subclass `BaseGraphLocalizationAdapter<TGraph>` (auto-discovered via `TypeCache`,
parameterless ctor) — it handles the `AssetDatabase` scan for every `TGraph` asset, you only extract keys:

```csharp
public sealed class MyAdapter : BaseGraphLocalizationAdapter<MyGraph>
{
    public override string LibName => "MyLib";

    protected override int ExtractGraphKeys(MyGraph graph, LocalizationGraphEntry entry)
    {
        // walk graph.Nodes, entry.AddKey(...) per key, return the count added
    }
}
```

### Global keys & groups

For keys not tied to a specific graph (e.g. speaker names), override
`ExtractGlobalKeys(LocalizationDatabase)` too, calling `database.AddGlobalKey(key, type, hint, group)`. Each
group becomes its own table — `{Lib}_{Group}_Text` (Unity) / `{Lib}_{Group}.csv` (CSV), default group `Global` —
so global keys can be split and packaged like per-graph ones. When a key moves to another table of the same lib
(group change, graph rename, or the pre-0.10 single `Global_Text`), the build carries its existing translations
into the new table; the table it left is reported, never deleted for you.

Implementing the lower-level `IGraphLocalizationAdapter`
directly is still possible if you need full control over `ScanAndIndex` — every real adapter in the
ecosystem (dialogue, quest) uses the `BaseGraphLocalizationAdapter<TGraph>` path instead.
