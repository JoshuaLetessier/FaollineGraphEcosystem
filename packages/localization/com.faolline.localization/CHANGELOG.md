# Changelog

All notable changes to **com.faolline.graphlocalization** are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Changed — BREAKING
- The package is `com.faolline.localization` (was `com.faolline.graphlocalization`), its assemblies follow, and the
  namespace `Faolline.GraphLocalization` is now `Faolline.Localization`. Type names, menus and assets are unchanged.
- `ILocalizedGraph`, `GraphLocalizationFlags`, `LocalizedLineTable` and the inspector section are in
  `com.faolline.graph.localization`. This package no longer depends on `com.faolline.graph.core`.

## [0.17.0]

### Added
- The editor windows and inspectors in French (Preferences > Faolline). Needs `com.faolline.graphlogging` 0.5.0.

## [0.16.0]

### Added
- With `com.faolline.accessibility` 0.6.0 installed, its audit lists the voices loaded at launch.
- `LocalizedSoundLoading.PreloadedPaths()`.

## [0.15.0]

### Added
- A warning, logged before a build and returned by `LocalizedSoundLoading.Warning()`, when localized sounds are
  referenced directly and preloaded, and so all loaded at launch.

## [0.14.0]

### Changed — BREAKING
- The minimum Unity version is now 6000.7 (Unity 6.7). Earlier versions are no longer tested.

## [0.13.0]

### Added
- **`LocalizationSettings.VoiceLocale`**: voices in another language than the texts (README, *Voices in another language
  than the texts*). `ILocaleScopedLocalizedAssetProvider` and a `TableScopedLookup.ResolveAsset` overload with a locale;
  both Unity providers support them, other providers answer in the active language as before.
- **`LocalizedLineTable`** (editor): the texts and voices of a graph's nodes, read and written together with Undo. On
  Unity 6.7's built-in localization also take states, the text a voice was recorded from (`VoiceTakeState`,
  `VoiceTakeMetadata`) and recording notes.
- `AudioPreview` (listen to a clip outside Play mode), `EditorVoiceProvider` (voices of an editor run),
  `LocalizationInspectorExtension.HideFlags` (a lib whose inspector already edits some flags of a node).

### Fixed
- **Unticking an asset type (e.g. *Audio*) and building deleted the assigned assets.** They are kept and reported, until
  the node is deleted or the cells emptied.
- **Renaming a graph lost its voices and other localized assets**: they are carried into the new table, like the texts.
- The build warns when nodes ask for localized assets while *Unity Table Mode* only builds the text tables. It said
  nothing, and no voice table appeared.

## [0.12.0]

### Added — Unity 6.7's built-in localization
- **The `UnityLocalization` mode works on the localization built into Unity 6.7** (Resource Tables), without the
  `com.unity.localization` package, with every tool: build, carried translations, orphan and coverage reports,
  *Check / Update Graph Texts*, CSV batch import (same command line), language picker, texts and voices in game.
  The package keeps working as before on 6.3, 6.6 and 6.7; the one your project uses is chosen automatically and shown
  in the settings inspector and the dashboard.
- **Converted projects** (*Upgrade to Built-in Localization*) keep building on the converted tables.
  **Faolline ▸ Localization ▸ Verify Conversion To Built-in Localization** compares them with the old ones, text by
  text and asset by asset. See the README, *Unity 6.7 and the built-in localization*.
- Unity's conversion puts every table in one folder: the Editor offers to file them in the same subfolders as before.
- `BuiltInLocalizationProvider`, `BuiltInLocalizedAssetProvider`, `UnityLocalizationBackend`, and
  `GraphLocalizationManifest.UnityBackend`: which system the tables were built with.
- The build warns when the game could not read a table (asynchronous or missing content source).
- Workaround for a Unity 6.7.0 bug that drops the Addressables content source from Unity's settings when the Editor
  starts: voices and texts read as missing in Play mode, and the next save lost the setting.

### Fixed
- In a project converted to the built-in localization but not rebuilt yet, localized assets are found again and an
  untranslated text falls back to another language instead of showing `#key`.
- The runtime providers are kept by managed code stripping.

### Changed
- `TranslationImportBatch` is now in the main Editor assembly (same full name and command line).
- The build's orphan warning also lists asset tables (voices, sprites) no key uses any more.
- Asset tables found outside their lib's folder are moved into it by the build, as text tables already were.

## [0.11.1]

### Changed — logs (requires graphlogging ≥ 0.3.0)
- Categories are `GraphLocalization.Runtime` / `GraphLocalization.Editor` and messages no longer write the `[GraphLocalization]` tag by hand
  (graphlogging adds it). Info messages are now off by default (**Faolline ▸ Diagnostics ▸ Log Settings**). The functional areas
  (`GraphLocalization.Validation`, `.AutoBuild`…) keep their names.
- The result of an action you asked for (assets created) is always printed.

## [0.11.0]

### Added
- **Graph texts checked against their tables (`GraphTextSync`).** The build fills empty cells only and never
  overwrites a filled one: the table is the reference, and a graph text (a node `Title`, a speaker name…) is only the
  seed copied on the key's first build. A graph text edited afterwards never reached the game, and nothing said so.
  Every build now compares each key's graph text (`DefaultHint`) with the source-language cell of its table and logs
  **one warning per lib** listing the mismatches (category `GraphLocalization.Validation`). Whitespace around the
  text and `
`/`
` are ignored; an empty cell is not a mismatch. Nothing is ever written by the check.
- **Menus** *Faolline ▸ Localization ▸ Check Graph Texts Against Tables* (same report, no build) and *Update Graph
  Texts From Tables* (copies the table texts back into the graphs, with Undo and a confirmation).
- **API** for a project validator: `GraphTextSync.FindDrifts()`, `Compare`, `ReadTableTexts`, `Apply(drift)`,
  `ApplyAll(drifts)`, `FormatReport`; `GraphTextDrift` (lib, graph, table, key, both texts).
- **Write-back hooks**: `BaseGraphLocalizationAdapter<TGraph>` now implements the new `IGraphTextWriter` and exposes
  `ApplyGraphText(TGraph, GraphTextDrift)` / `ApplyGlobalText(GraphTextDrift)` (default: write nothing) and
  `WriteGraphText(TGraph, GraphTextDrift)` for a graph you already hold. An adapter without them still gets its
  mismatches reported.
- **`LocalizationDatabase.Tables(libName)`** (+ `LocalizationTableKeys`): the tables a build writes and their keys.
  The CSV exporter and the Unity syncer now both use it, so "which table holds a key" has one definition.
- `CsvLocalizationExporter.ReadSourceTexts(...)`, `UnityLocalizationSyncer.ReadSourceTexts(...)`: read-only access
  to the source-language cell of each key, in the table the build files it under.

### Changed
- README: new section *The table is the reference*.

## [0.10.0]

### BREAKING
- **Global keys get one lib-scoped table per group; `Global_Text` is gone.** Keys not tied to one graph (speaker
  names) used to share a single, lib-agnostic `Global_Text` collection, so a project packaging its content per
  chapter (e.g. one Addressables group per chapter) could not split them. `AddGlobalKey` now takes an optional
  `group`; the Unity syncer builds one collection per group, `{Lib}_{Group}_Text` (default group `Global`), under
  `Collections/{Lib}/_Global/`, and the CSV exporter one file per group, `{Lib}_{Group}.csv`.
  **Migration is automatic**: on the first build, existing translations follow their key into the new table(s)
  (see *carry-over* below); the old `Global_Text` / `{Lib}_Global.csv` is reported as no longer produced and is
  never deleted for you — delete it once checked. Scripts referring to `Global_Text` by name must be updated.
- **`TranslationImportBatch -speakersCsv` routes rows by key** instead of importing into `Global_Text`: each row
  goes into the collection holding its key (keys held by no collection, or by several, are reported and skipped;
  the other rows are still imported; exit code 1).

### Added
- **Table-targeted lookups** — `ITableScopedLocalizationProvider` / `ITableScopedLocalizedAssetProvider` (optional
  companions of the existing provider interfaces) and the `TableScopedLookup` dispatch helper. A caller that knows
  a key's table asks that table only; providers that don't implement the companion keep their classic behavior, so
  existing custom providers are unaffected. `UnityLocalizationProvider` / `UnityLocalizedAssetProvider` implement
  them: a targeted lookup opens **only** that table's collection(s) — previously the first lookup of a key could
  load every collection of the project in turn. A table absent from the manifest (e.g. a graph renamed `X(Clone)`
  by `Instantiate`) falls back to the classic search, warned once per table.
- **`LocalizationTableNames`** — the single naming rule shared by the build, the translation import and the
  runtime (`ForGraph`, `ForGroup`, `TextCollection`, `AssetCollection`, `Sanitize`…). Platform-stable: it no
  longer uses `Path.GetInvalidFileNameChars()` (whose result differs per platform) but the fixed Windows set, so
  existing Windows-built names are unchanged.
- **Translation carry-over** — when a key moves to another table of the same lib (group change, graph rename,
  the legacy shared table), the syncer and the CSV exporter fill its empty cells from the table it left; a value
  already present in the target is never overwritten. (String tables / CSV only — asset-table entries are not
  carried.)
- **`LocalizationCsv`** — shared RFC4180 parse/escape (replaces the two "kept in sync" copies in the CSV provider
  and the exporter); **`GlobalKeyCsvRouter`** — pure key → collection routing behind `-speakersCsv`.
- `LocalizationDatabase.GlobalKeysByGroup()`; `LocalizationKeyEntry.Group`. Group spellings that differ only by
  letter case (or sanitize alike) share one table, with a warning.
- `UnityLocalizedAssetProvider(assetCollections, textCollections)` constructor (used by
  `LocalizationSettingsAsset`), so a targeted asset lookup can tell a known table without asset tables from an
  unknown one.
- New test assembly `com.faolline.graphlocalization.Localization.Unity.Tests.EditMode` — the Unity Localization
  adapter (syncer, providers, translation import) had no automated test before.

### Fixed
- **`TranslationImportBatch` imported no translation from a `Key,en,fr` CSV.** It used Unity's default CSV column
  mapping, which only recognizes Unity's own `French(fr)` headers — dialogue-studio's (and this lib's) bare locale
  codes matched nothing, so every imported entry was left empty, silently. Columns are now mapped from the file's
  own header (bare code or `Name(code)`); a column matching no project locale is reported. The imported tables
  are also saved before the batch exits.

## [0.9.1]

### Fixed
- `LocalizationBuilderCore` rewrote the (committed) `GraphLocalizationManifest` asset — bumping
  `LastBuildTime` and calling `SetDirty`/`SaveAssets` — on every auto-build, even when the exported
  collections/CSV files/counts hadn't actually changed. Since `LocalizationAutoBuilder` reruns the build
  on every graph asset save, this forced a commit-worthy diff on nearly every save. `BuildForAdapter` now
  diffs the newly-computed artifacts against what the manifest already holds and only writes (and bumps
  `LastBuildTime`) when something actually changed; `BuildAll` skips `SetDirty`/`SaveAssets` entirely when
  no lib's entry changed.

## [0.9.0]

### Added
- **`TranslationImportBatch`** (`Localization.Unity/Editor/Batch`) — `-executeMethod` entry point that
  imports externally-authored translation CSVs (Dialogue Studio's export format: `Key` + one column per
  locale, RFC4180) into the String Table Collections `UnityLocalizationSyncer` already created for the
  project's graphs. `-dialogueTranslationsDir <path>` imports every `*.csv` in the folder into
  `{fileNameWithoutExtension}_Text` (the same sanitized-name convention the syncer used to create the
  collection); `-speakersCsv <path>` imports into the fixed `Global_Text` collection. At least one of the
  two is required. Never creates a collection itself — an import targeting a collection that doesn't
  exist yet (its graph was never generated/synced) is reported as a failure, not silently skipped nor
  auto-created, matching this ecosystem's "never guess" precedent. Exits 0 only if every requested import
  succeeded.

## [0.8.0]

### Changed
- **Removed low-value auto-fired `Debug.Log` noise.** `LocalizationBuilderCore`'s per-lib "Phase 1"/
  "Mode is CSV, skipping"/"Phase 2 complete" lines, `CsvLocalizationExporter`'s per-lib coverage dump,
  and `UnityLocalizationSyncer`'s "Sync complete" report all fired on every single autobuild (i.e. on
  every graph save when Auto Build On Save is enabled), flooding the console with routine progress
  narration. Genuine problems (translation gaps) were already separately reported via `LogWarning`/
  `LogError` right next to each of these and are unaffected.
- **Every remaining `Debug.Log`/`LogWarning`/`LogError` call now routes through the new
  `com.faolline.graphlogging` package's `Logging.Info/Warning/Error(category, message)`.** Three
  categories: `GraphLocalization.AutoBuild` (the two lines an autosave now prints — "Auto-rebuilding
  tables..." and "Done. N lib(s) processed." — plus one-time asset-creation notices),
  `GraphLocalization.Validation` (every build-time config/coverage-gap warning and error, editor-side),
  `GraphLocalization.Playback` (the two runtime warnings: missing key during playback, Unity Localization
  provider fallback). Each is independently toggleable from `Faolline ▸ Diagnostics ▸ Log Settings` —
  `Error` calls are never gated, matching this package's existing `Strict` validation precedent. New
  dependency: `com.faolline.graphlogging` (0.1.0) — a zero-dependency T0 leaf, chosen specifically so this
  package keeps its own zero-dependency, install-alone status (see `ARCHITECTURE.md`).

### Fixed
- **Orphan Unity Localization collections are no longer silently dropped from the log.** They were only
  ever surfaced inside `UnityLocalizationSyncer`'s removed "Sync complete" report; now reported directly
  as a warning when found, so removing the noisy summary didn't also remove the one genuinely
  actionable piece of information it carried.

## [0.7.2]

### Fixed
- **`UnityLocalizationSyncer.EnsureLibFolder` could fail to create `Assets/Localization/Collections`
  on the very first sync.** When neither `Assets/Localization` nor `.../Collections` existed yet, a
  single conditional `CreateFolder` call created only `Assets/Localization`, never `Collections`
  underneath it in the same pass — the next `CreateFolder(CollectionsRoot, libName)` call then
  failed with Unity's own "Failed to create folder" (its parent didn't exist), self-healing only on
  the following sync. Now creates each folder level explicitly, one at a time.

### Added
- **`Auto Build On Save` is now visible in the Localization Settings inspector.** `LocalizationSettingsAsset.AutoBuild`
  was already read by `LocalizationAutoBuilder` to gate the on-save rebuild, but the custom inspector
  never drew the field — there was no way to toggle it from the Editor.

## [0.7.1]

### Fixed
- **`ScanAndIndex` no longer logs on every call.** The per-adapter `Debug.Log` fired even when
  `ScanAndIndex` was called for read-only purposes, notably `LocalizationDashboardWindow.Refresh()`
  on `OnEnable`/`OnFocus` — which reruns on every domain reload (Play/Stop), spamming the console.
  The real build path (`LocalizationBuilderCore`) already logs its own per-adapter summary, so this
  log was redundant there too.

## [0.7.0]

### Added
- **`Unity Source Locale` setting.** UnityLocalization mode now declares which locale the authored text is
  written in (`LocalizationSettingsAsset.UnitySourceLocale`), like CSV mode's first-locale convention. The
  syncer resolves: explicit setting → Project Locale → first configured locale, and the last fallback now
  WARNS — it is an alphabetical accident that silently filed French authored text under 'en'.
  (Consumer dogfood finding.)

### Fixed
- **`UnityLocalizationProvider` self-initializes and stops failing silently.** Unity Localization loads its
  locales asynchronously; before that, `SetLocale`/`CurrentLocale` silently no-oped — worst in a player
  build, where an early `SetLocale` from a boot script never applied. The provider now blocks once on
  `InitializationOperation` before touching locales, and `SetLocale` warns when the locale is unknown or
  none are available. (Consumer dogfood finding.)

### Changed
- **Editor assemblies are now `autoReferenced`** (main + Localization.Unity.Editor), so consumer editor
  scripts without an asmdef can reach the build/validation entry points.

## [0.6.2]

### Changed
- **Missing-key reaction now belongs to the StrictMode owner, not the provider.**
  `CsvLocalizationProvider.Resolve` no longer logs a warning on a missing key — it returns the `#key`
  marker silently (the marker IS the signal). Previously `Permissive` was never actually silent, the
  warning double-logged next to `DialoguePresenter`'s own Audit warning, and a UI re-resolving per frame
  could spam the console. `LocalizationSettings.Resolve` now applies `StrictMode` itself: Permissive is
  silent, Audit warns once per key+locale, Strict throws `LocalizationException` — the same semantics
  `DialoguePresenter` already had.

## [0.6.1]

### Fixed
- **Multi-line CSV values no longer corrupt the round-trip.** `CsvLocalizationExporter.Escape` correctly
  quoted fields containing newlines, but both CSV readers (`CsvLocalizationProvider` and the exporter's own
  merge-preserve parser) split the text on `\n` BEFORE parsing quotes — so a translation containing a line
  break (multi-line dialogue text, or a translator's spreadsheet cell) broke the row on the next read:
  unresolvable keys at runtime and corrupted/dropped rows on the next rebuild. Both readers now use a
  full-text RFC4180 tokenizer (quoted fields may contain commas, doubled quotes, and newlines), and
  `Escape` also quotes fields containing `\r`.
- **`LocalizationContext` statics reset on Play.** With Enter Play Mode Options (domain reload disabled), the
  ambient settings survived the Edit/Play boundary, so a session reused whatever provider edit-mode tooling
  last left there instead of loading fresh from the settings asset. A
  `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` reset (editor-only) clears it.

## [0.6.0]

### Changed (breaking)
- **Localization flags are now inline on the graph, not a companion asset.** The per-graph
  `GraphLocalizationData` ScriptableObject (one `_Localization.asset` beside every graph) and
  `GraphLocalizationDataUtility` are **removed**. A graph opts into localization by implementing the new
  `ILocalizedGraph` and holding a serialized `GraphLocalizationFlags` field — the same self-contained
  subclass-extension pattern as `DialogueGraph.Speakers`, so graphcore stays localization-agnostic and there
  are no orphan companion files. The inspector section, auto-builder, and per-lib adapters read/write the
  inline flags. Re-set flags in the graph inspector (they persist into the graph asset).

### Added
- **`GraphLocalizationFlags`** (embeddable serializable) + **`ILocalizedGraph`** interface.

## [0.5.0]

### Added
- **One Asset Table per flag type.** The build now generates separate Asset Table collections per
  `LocalizedAssetFlags` type (Text, Audio, Image, …) instead of one catch-all — so the consumer imports only the
  asset types a graph actually uses. Collection names shortened to `GraphName_Text`, `GraphName_Audio`.
- **Per-node `LocalizedAssetMode` / `LocalizedAssetFlags` filtering.** The build respects each node's flags: a
  node that only needs Text won't generate Audio table entries. `LocalizedAssetFlags` is the canonical `[Flags]`
  enum (extracted from graphcore).
- **Auto-create settings + auto-rebuild on graph save.** Saving a graph with the localization window open triggers
  a rebuild if settings exist; if no `LocalizationSettingsAsset` exists, one is created automatically.
- **`SetLocale()` on `ILocalizationProvider`.** The provider contract now supports switching locales at runtime
  (previously locale was set at construction only).
- **Dashboard counts quest/objective key types** so quest graphs show meaningful coverage numbers.

### Changed
- **`LocalizationDatabase` is now transient, not a persisted asset.** The database was a `ScriptableObject` saved
  to disk but only consumed by the build step — it is now created on-the-fly during a build and discarded. One
  fewer asset to track. The `UnityLocalizationTableName` field (also unused) was removed.
- **Stale `Metadata` references removed** from `BaseGraphLocalizationAdapter`.
- **Derive Unity collection prefix from `libName`** for consistency across libs.
- **Prevent auto-builder infinite loop** when settings trigger a rebuild that triggers another save.

### Fixed
- **Manifest asset collection naming** aligned with the per-flag-type tables.
- **Asset tables sit next to string table** — no extra subfolder.

## [0.4.0]

### Added
- **Locale catalog for language pickers.** `LocalizationLocaleCatalog.AvailableLocales()` (editor) returns the
  project's configured locale codes for the active mode — the Unity Localization locales (Project Settings ▸
  Localization) in UnityLocalization mode, otherwise the CSV locale columns; never empty (falls back to `en`).
  Backed by a new `UnityLocalizationSyncer.GetAvailableLocaleCodes()` in the gated Unity adapter, reached by the
  same reflection seam the table builder uses (so the core keeps no compile-time dependency on
  com.unity.localization). Lets editor tools offer a real language dropdown instead of a free-text locale code.
  +3 EditMode tests.

## [0.3.0]

### Added
- **Configurable `ResourcesRoot`** on `LocalizationSettingsAsset` (default `Assets/Resources`) — the build
  (`Faolline ▸ Localization ▸ Build All Tables`) now writes the `GraphLocalizationManifest` and per-lib
  `LocalizationDatabase` assets under this root instead of a hardcoded `Assets/Resources`, so a consumer can
  keep them inside their own game folder (e.g. `Assets/MyGame/Resources`). Must be (or be under) a `Resources`
  folder — the runtime loads these by name via `Resources.Load`; the build warns if it is not, and creates the
  folder hierarchy as needed. (CSV output folder was already configurable.)

### Notes
- Additive (MINOR). From round-6 dogfooding (the build forced two infra assets outside the consumer's game
  folder). Round-7 refinement branch.

## [0.2.0]

### Added
- Localized **asset** resolution: `ILocalizedAssetProvider` + `UnityLocalizedAssetProvider` over Unity
  Localization **Asset Tables** (resolve an asset by the same key as the text, per locale).
- Build manifest records Asset Table collections; **Tables To Generate** setting (Text / Asset / Both)
  controls whether the build also produces mirror Asset Tables (`…_Assets`, same keys).
- Each collection is kept in its own subfolder under `Collections/<lib>/<graph>/`.

## [0.1.0]

### Added
- Provider-agnostic localization: `ILocalizationProvider`, `CsvLocalizationProvider` (with `Append`
  to merge several CSVs), `LocalizationContext`, `LocalizationSettings(+Asset)`, strict/validation modes.
- Optional `UnityLocalizationProvider` (gated by `GRAPHLOCALIZATION_UNITY_LOCALIZATION`) that searches
  every collection in the build manifest and falls back across locales to the source text.
- Build pipeline auto-discovered via `TypeCache` (`IGraphLocalizationAdapter`): per-graph CSV files and
  per-graph Unity String Table collections, indexed by a `GraphLocalizationManifest` in `Resources`.
- Localization **Dashboard** window (coverage per lib/locale).

### Fixed
- Runtime now actually constructs the Unity provider (previously dead code behind an `#if`), so
  UnityLocalization mode resolves keys across per-graph collections instead of falling back to `#key`.
