# Feature Specification: Every localization tool works on Unity's built-in localization

**Feature Branch**: `063-builtin-localization` (on top of `062-unity-6.7-fixes`)
**Created**: 2026-12-14
**Status**: Implemented (2026-12-14), not merged. D3 (text and voice in separate tables) to revisit later
**Input**: "the goal is not only to move to the new Unity version, but to do it without losing a single useful tool of
our ecosystem".

## Context

Unity 6.7 has localization built into the Editor (Resource Tables, `Unity.Localization`). Our Unity backend only
knows the `com.unity.localization` package. Since 062, a converted project keeps its texts and voices in game, but
every authoring tool stops with a warning: no build, no carry-over, no graph/table check, no CSV import. A new 6.7
project without the package only has our CSV backend.

This feature gives the built-in localization a backend of its own, with every tool the package backend has.

## What was verified on 6000.7.0f1 (copy of the dev project, 2026-12-14)

| Need | Result |
|---|---|
| Create collections, locales, keys, texts, assets from script | Works with the public API only, no localization package needed for direct references |
| Collection names | Unity's conversion keeps ours, so the manifest stays valid |
| Synchronous read at the first frame | Works, editor Play mode and Win64 player |
| Key known but untranslated in the selected language | The key is listed, so "untranslated" and "unknown" stay distinguishable |
| Fallback to another language | No fallback is configured by default; reading the other locale's table works |
| Localized voice | Works, editor and player |
| Text containing braces | Kept as is (entries are not Smart by default) |
| Moving a collection asset | Still found by name |
| Tables loaded separately through Addressables | Works in the player; in the editor, see the Unity bug below |

**Unity bug found**: when the editor starts, the localization settings are loaded before the package's code. The
Addressables content source is dropped from memory, and its tables read as missing in Play mode until the settings
asset is unloaded and loaded again (verified workaround). Seen in batch mode; not yet checked in an interactive session.

**API limit**: the content source of an existing collection cannot be changed from script. It can only be chosen
before creation.

## Tools that must survive

| Tool | Today (package) | Target (built-in) |
|---|---|---|
| Build All Tables, auto-build on save | yes | same |
| One table per graph, one per speaker/global group, folder layout | yes | same names and folders |
| Never overwrite a filled cell; seed the source language | yes | same |
| Carry translations when a key moves or a graph is renamed | yes | same |
| Report orphan collections, remove orphan keys | yes | same |
| Asset tables per type (Audio, Sprite…), flagged nodes only | yes | same |
| Coverage per language, Permissive / Warn / Strict | yes | same |
| Check / Update Graph Texts, `GraphTextSync` API | yes | same |
| CSV batch import (dialogues, speakers routing) | yes | same command line, same result |
| Language picker of the graph editors | yes | same |
| Runtime: targeted lookup, `#key`, strict modes, language change, fallback, voices | yes | same |
| Tables packaged per chapter with Addressables | yes | yes, through Unity's Addressables content source |
| Dashboard, settings, module selector, samples | yes | same; texts mention both systems |
| CSV backend | yes | untouched |

## User Scenarios & Testing

### User Story 1 — A 6.7 project builds and plays with the built-in localization (P1)

1. Given a 6.7 project with built-in locales and no localization package, when the mode is Unity Localization and
   the tables are built, then every graph text is in a Resource Table and the game shows it.
2. Building twice changes nothing the second time, including the manifest.
3. Every row of the table above has a test on the built-in backend with the same expected result as on the package.

### User Story 2 — Converting an existing project loses nothing (P1)

1. Given a project built with the package, when it is converted with Unity's wizard and *Build All Tables* is run,
   then the build continues on the converted tables: no text, translation or asset is lost, no duplicate collection.
2. New texts added afterwards reach the game.
3. **Faolline ▸ Localization ▸ Verify Conversion** compares the old tables (when they were kept) with the new ones,
   key by key and language by language, and lists every difference. It writes nothing.
4. Separately packaged tables stay separately packaged.

### User Story 3 — Projects on the package keep working (P1)

6.3, 6.6, and 6.7 projects that did not convert behave exactly as before.

## Requirements

- **FR-001** The new backend compiles only when the built-in module is present, without `com.unity.localization`.
  Addressables support is added only when the package is there too.
- **FR-002** The rules of the build (plan, carry, seed, orphans, coverage, source language) exist once, shared by
  both backends. Only table access differs.
- **FR-003** The backend is chosen automatically in *Unity Localization* mode: built-in when the project was
  converted or has no package settings, otherwise the package. The manifest records which one built it, so the
  game does not guess.
- **FR-004** Collection and manifest names do not change.
- **FR-005** A new collection takes the content source of the lib's existing collections, else the one selected in
  Unity's localization settings.
- **FR-006** The settings asset is reloaded when the editor starts with a content source missing (Unity bug above).
- **FR-007** The 062 guard disappears for converted projects handled by the new backend.
- **FR-008** Public API of graphlocalization is unchanged; additions only.

## Decisions

- **D1** Keep both backends. The package backend stays for 6.3, 6.6 and unconverted 6.7 projects; nobody is forced to
  convert. *Alternative*: built-in only, which drops everything below 6.7.
- **D2** Unity's wizard does the conversion (it keeps names, ids, voices and Google Sheets links); we only verify the
  result. *Alternative*: our own converter, duplicating Unity's.
- **D3** Text and asset collections stay separate (`X_Text`, `X_Audio`), although the built-in format could merge
  them. It keeps the manifest, the per-type packaging and converted projects valid.
- **D4** No new setting for the content source: Unity's own setting is used (FR-005).

## Known discomfort, to revisit after this feature

D3 leaves a line's text and its voice in two tables, so Unity's window never shows them side by side. They share the
same key, and a built-in table holds one value per key and language, so merging them would mean new keys. A lighter
option: show both together in the dialogue editor, tables unchanged.

## Out of scope

- Smart Strings authoring, per-platform variants, Unity's UI Toolkit bindings.
- Removing the package backend.
