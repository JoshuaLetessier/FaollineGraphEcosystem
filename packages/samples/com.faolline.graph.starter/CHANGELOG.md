# Changelog

All notable changes to **com.faolline.starterGraph** are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/) and the project uses
[Semantic Versioning](https://semver.org/).

Internal verification package — not for distribution; history starts being tracked from 0.4.0.

## [Unreleased]

### Changed — BREAKING
- The package is `com.faolline.graph.starter` (was `com.faolline.startergraph`), its assemblies follow, and the namespace
  `Faolline.StarterGraph` is now `Faolline.Graph.Starter`. Graphs made in v1 open as before.

## [0.12.0]

### Added
- The editor windows and inspectors in French (Preferences > Faolline). Needs `com.faolline.graphlogging` 0.5.0.

## [0.11.0]

### Changed — BREAKING
- The minimum Unity version is now 6000.7 (Unity 6.7). Earlier versions are no longer tested.

## [0.10.0]

### Added — Run panel
- **▶ Run** plays the graph in graphcore's Run panel (choices as buttons, history, Back, Checkpoint, Context tab);
  the toolbar keeps only Run. `StarterGraphEditorPanel.RaiseSignal`, `EnteredNodes`; a signal or timed wait is shown
  as waiting, Continue skips a timed one. Template for a lib's Run session.

### Changed — logs (requires graphlogging ≥ 0.3.0)
- Categories are `StarterGraph.Runtime` / `StarterGraph.Editor` and messages no longer write the `[StarterGraph]` tag by hand
  (graphlogging adds it). Info messages are now off by default (**Faolline ▸ Diagnostics ▸ Log Settings**).
- The generated sample carries its instructions as a sticky note.

Requires graphcore ≥ 0.48.0.

## [0.9.0]

### Changed
- Template for a lib's node look: `StarterNodeStyles` registers the statement's style in graphcore's
  `NodeTypeStyleRegistry` (reusing graphcore's statement look), and `StarterStatementNodeView.OnBuildContent` shows its
  label then `AddDefaultContent()`. The SubGraph node's target label moved to graphcore's body.
- Requires graphcore ≥ 0.47.0.

## [0.8.0]

### Changed — BREAKING: the editor is a panel of the unified Graph Editor window
- `StarterGraphEditorWindow` (an `EditorWindow`) is now **`StarterGraphEditorPanel`**, a `GraphEditorPanel` registered with
  `GraphEditorWindowRegistry.RegisterPanel`: a starter graph opens in a tab of the single **Graph Editor** window
  (**Window ▸ Faolline ▸ Graph Editor**, or double-click the asset) — same toolbar, inspector and Run session.
- Removed: the window class, its static `Open(...)`, its `[OnOpenAsset]` handler and the menu
  **Faolline ▸ Open StarterGraph Editor**.
- A SubGraph node's double-click (or right-click › Open) descends into the target in the same tab, behind a
  breadcrumb — it now goes through `BaseNodeView` (the old `MouseDownEvent` double-click never fired on a GraphView
  node) — starter SubGraph nodes used to only ping the asset. Requires graphcore ≥ 0.46.0.
- Fork procedure (README): a fork renames the panel and points its `RegisterPanel` at its own graph type — no menu or window to rename.

## [0.7.1]

### Fixed
- `StarterStatementNodeData.NodeTypeId` hides `StatementNodeData.NodeTypeId` on purpose; it now says so with
  `new` (CS0108 warning gone).

## [0.7.0]

### Changed — Unity 6000.6 support; minimum Unity raised to 6000.3
- Unity 6000.6 turns `EditorUtility.InstanceIDToObject(int)` into a compile error (CS0619). `StarterGraphEditorWindow` now
  opens a double-clicked asset through the `OnOpenAsset(EntityId, int)` overload and
  `EditorUtility.EntityIdToObject`, available from Unity 6000.3 — `package.json` `unity` raised from 6000.0 to
  6000.3.
- `StarterGraphView` reads the context-menu position with `contentViewContainer.WorldToLocal(evt.mousePosition)`
  instead of the obsolete `VisualElement.transform.matrix`.
- Verified on Unity 6000.3.20f1 and 6000.6.11f1.

## [0.6.1]

### Fixed
- **Template fork procedure no longer causes GUID conflicts.** The README now says to duplicate the folder
  inside Unity (Ctrl+D), not in the file explorer, to delete the copied sample asset (it keeps pointing at
  the original package's scripts) and to regenerate it from the renamed sample builder. It also lists the
  `[Icon]` and the sample builder's `Folder` constant among the things to rename.
- `StarterGraph`'s create menu read `StarterGraph/Test Graph`, a leftover from the graphTest origin; it is
  now `StarterGraph/Starter Graph`.
- The README described the package as a "verification package"; it is the template to fork.
- **Recorded the dependency floors** already in `package.json`: `com.faolline.graphcore` 0.44.0 and
  `com.faolline.graphlogging` 0.2.0, raised by ecosystem-wide syncs without a version bump here.

## [0.6.0]

### Changed
- **Migrated to the shared `com.faolline.graphlogging` facade.** `StarterSampleBuilder` and
  `StarterGraphEditorWindow` now log through `Logging.*` under `StarterGraph`, toggleable from
  `Faolline ▸ Diagnostics ▸ Log Settings`. New dependency: `com.faolline.graphlogging` (0.1.1).

## [0.5.1]

### Fixed
- **Bumped the `com.faolline.graphcore` floor to `0.41.0`.** Stale at `0.38.0` since the 047-graph-soft-links
  merge (`GraphValidatorExtensionRegistry`, GraphLink soft reference).

## [0.5.0]

### Changed
- Bumped `com.faolline.graphcore` floor to `0.35.0` (the identity-vocabulary rename: `SignalName`→`SignalDef`,
  `ParameterName`→`VariableDef`, etc.). `StarterSampleGraph.asset` regenerated so its `FlagCond`/`ToggleFlag`
  reference the renamed `VariableDef` type; `StarterRuntimeTests`/`StarterWindowExecutionTests`/
  `StarterEditorTests` migrated accordingly.

## [0.4.0]

### Changed
- Bumped `com.faolline.graphcore` floor to `0.34.0` (the parameter→variable identity re-base, spec `033`).
  The sample's typed `Flag` parameter — previously a per-graph `ParameterData` declaration — is now a
  `VariableDef` sub-asset referenced by `FlagCond`/`ToggleFlag`, seeded declaration-free via
  `BaseContext.InitFromGraph`'s reference scan.
