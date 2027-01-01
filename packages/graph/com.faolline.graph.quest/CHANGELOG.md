# Changelog

All notable changes to **com.faolline.graphquest** are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Changed — BREAKING
- The package is `com.faolline.graph.quest` (was `com.faolline.graphquest`), its assemblies follow, and the namespace
  `Faolline.GraphQuest` is now `Faolline.Graph.Quest`. Graphs made in v1 open as before; menus are unchanged.

## [0.20.0]

### Added
- The editor windows and inspectors in French (Preferences > Faolline). Needs `com.faolline.graphlogging` 0.5.0.

## [0.19.0]

### Changed — BREAKING
- The minimum Unity version is now 6000.7 (Unity 6.7). Earlier versions are no longer tested.

## [0.18.1]

### Fixed
- `QuestSampleBuilder.CreateSample()` saves under **`Assets/GraphQuestSamples`**. It wrote inside the package's
  folder in this repository's layout, so it failed in any other project. Orphan `Samples.meta` removed.

## [0.18.0]

### Added — Run in the editor
- **▶ Run** evaluates the quest outside Play: objectives listed in the Run panel (an active one completed by hand with
  its button), their states on the canvas, a log of the changes, and the Context tab to drive the conditions.
- `QuestEvaluator.ShowInEditor()`.

### Changed — logs (requires graphlogging ≥ 0.3.0)
- Categories are `GraphQuest.Runtime` / `GraphQuest.Editor` and messages no longer write the `[GraphQuest]` tag by hand
  (graphlogging adds it). Info messages are now off by default (**Faolline ▸ Diagnostics ▸ Log Settings**).
- The generated sample carries its instructions as a sticky note.

Requires graphcore ≥ 0.48.0 and graphstandard ≥ 0.20.0.

## [0.17.0]

### Changed
- The objective node has its own canvas identity (blue header, target icon, *OBJECTIVE* tag: `QuestNodeStyles`).
- Its body summarises it: description, how it completes (condition or progress count), fail condition, time limit,
  reward, k-of-N prerequisite rule (`ObjectiveNodeView.PrerequisiteRule`), and *optional* / *hidden* / *entry* / *end*
  chips (the entry / end marks were a text line).
- Requires graphcore ≥ 0.47.0.

## [0.16.0]

### Changed — BREAKING: the editor is a panel of the unified Graph Editor window
- `QuestGraphEditorWindow` (an `EditorWindow`) is now **`QuestGraphEditorPanel`**, a `GraphEditorPanel` registered with
  `GraphEditorWindowRegistry.RegisterPanel`: a quest opens in a tab of the single **Graph Editor** window
  (**Window ▸ Faolline ▸ Graph Editor**, or double-click the asset) — same toolbar, inspector.
- Removed: the window class, its static `Open(...)`, its `[OnOpenAsset]` handler and the menu
  **Faolline ▸ Open Quest Graph Editor**. The test hook `LoadGraphForTest` is replaced by the panel's public `LoadGraph`.
- Requires graphcore ≥ 0.46.0.

## [0.15.0]

### Added
- **`QuestBuilder.Build()` lays the objectives out** for the editor: each objective goes in the column of its
  longest prerequisite chain (right of everything it requires), rows in declaration order (320 × 180 px). Before,
  every node of a built quest sat at (0,0) and a quest saved as an asset opened as one pile. Runtime unchanged.

## [0.14.0]

### Changed — Unity 6000.6 support; minimum Unity raised to 6000.3
- Unity 6000.6 turns `EditorUtility.InstanceIDToObject(int)` into a compile error (CS0619). `QuestGraphEditorWindow` now
  opens a double-clicked asset through the `OnOpenAsset(EntityId, int)` overload and
  `EditorUtility.EntityIdToObject`, available from Unity 6000.3 — `package.json` `unity` raised from 6000.0 to
  6000.3.
- `QuestGraphView` reads the context-menu position with `contentViewContainer.WorldToLocal(evt.mousePosition)`
  instead of the obsolete `VisualElement.transform.matrix`.
- Verified on Unity 6000.3.20f1 and 6000.6.11f1.

## [0.13.0]

### Added
- **Graph-text write-back** for the new graphlocalization check: `QuestGraphLocalizationAdapter` copies a table text
  back into the quest's `DisplayName` / `Description` or the objective's `Title` / `Description`, under the same
  effective quest id (`QuestId`, else `GraphId`) as the keys.

### Changed
- README: the quest/objective texts only seed the tables on their first build; edit them in the table afterwards.
- Floor `com.faolline.graphlocalization` → 0.11.0 (`ApplyGraphText` hook).

## [0.12.1]

### Changed
- **`QuestEvaluator` looks journal texts up in the quest's own table** (quest name/description, objective names and
  descriptions). With a table-aware backend (Unity Localization) displaying a quest no longer loads other tables —
  previously, in a project with dialogues too, it could load every dialogue table first. With the CSV backend or a
  custom provider nothing changes. No API change.
- Floor: `com.faolline.graphlocalization` → `0.10.0`.

## [0.12.0]

### Changed
- **Migrated to the shared `com.faolline.graphlogging` facade.** `QuestEvaluator`'s k-of-N warning
  (`GraphQuest.Runtime`) and `QuestGraphValidator`/`QuestSampleBuilder` (`GraphQuest.Editor`) now log
  through `Logging.*` instead of `Debug.*`, toggleable from `Faolline ▸ Diagnostics ▸ Log Settings`.
  New dependency: `com.faolline.graphlogging` (0.1.1).

## [0.11.2]

### Fixed
- **Bumped the `com.faolline.graphcore` floor to `0.41.0`.** Stale at `0.38.0` since the 047-graph-soft-links
  merge (`GraphValidatorExtensionRegistry`, GraphLink soft reference).

## [0.11.1]

### Fixed
- **Bumped stale dependency floors**: `com.faolline.graphstandard` `0.15.0` → `0.17.0`,
  `com.faolline.graphlocalization` `0.6.0` → `0.7.0`. Found during an ecosystem-wide version-drift sweep. No
  code change here.

## [0.11.0]

### Changed
- Bumped `com.faolline.graphcore` floor to `0.35.0` (the identity-vocabulary rename: `SignalName`→`SignalDef`,
  `ParameterName`→`VariableDef`, `GetAllParameters`→`GetAllVariables`, etc.). No quest-specific behaviour
  change — `ObjectiveNodeData`, `QuestEvaluator`, and the sample builder updated to reference the renamed
  graphcore types/API.

## [0.10.0]

### Changed
- Bumped `com.faolline.graphcore` floor to `0.34.0` (the parameter→variable identity re-base, spec `033`).
  No quest-specific behaviour change — quest conditions/rewards reference graphcore's stock
  actions/conditions directly rather than shipping their own.

## [0.9.2]

### Fixed
- **`QuestEvaluator.ResolveWithFallback` no longer mistakes a genuine translation for a missing key just
  because it starts with `#`.** It compared `resolved.StartsWith("#")` instead of the exact `"#{key}"`
  missing-key marker for that specific key — a translated quest/objective name or description starting with
  `#` (a hashtag, "#1 Hunter", a room number) was silently replaced by the authored fallback text instead of
  showing the real translation. Now compares the exact marker, matching how `LocalizationSettings.Resolve`
  already does it.

## [0.9.1]

### Changed
- **Editor assembly is now `autoReferenced`** — a consumer editor script without its own asmdef can call
  `QuestGraphValidator` directly (previously reachable only via reflection). No code change.

## [0.9.0]

### Added
- **`QuestEvaluator.DetachEditorProbe()`** — pass-through to the wrapped `ReactiveEvaluator` (graphstandard
  0.15.0), for hosts that tear an evaluator down and rebuild it over the same quest graph. Pair with
  `DisableAutoEvaluate` on teardown.

### Changed
- **Dependency floor `com.faolline.graphstandard` `0.12.1` → `0.15.0`** (uses
  `ReactiveEvaluator.DetachEditorProbe`).

## [0.8.0]

### Changed
- **`QuestGraph` carries localization flags inline** (implements `ILocalizedGraph` with a serialized
  `GraphLocalizationFlags` field), replacing the removed per-graph `GraphLocalizationData` companion asset;
  `QuestGraphLocalizationAdapter` reads the graph's inline flags. Requires graphlocalization ≥ 0.6.0. Re-set
  per-objective asset flags in the graph inspector if you used them.

## [0.7.0]

### Added
- **`QuestEvaluator.ResetObjective(id)`** — rewinds a SINGLE objective (the granular counterpart to `Reset`):
  clears it from the completed/failed/rewarded sets and disarms its time limit, so it returns to Active/Locked
  and its one-shot reward can fire again, leaving siblings and other quests untouched. Enables per-objective
  retry (e.g. a timed objective the player can re-attempt). Rewinds the quest's own bookkeeping only — reset
  the world inputs the conditions read for a genuine retry. (Cryptique dogfood backlog.)

## [0.6.0]

### Added
- **Readable quest keys in Context Watch.** `QuestContextLabelResolver` registers with graphcore's
  `ContextKeyLabelRegistry` (0.25.0) so the Context Watch window shows quest/objective titles instead of raw
  scoped keys and guids: `quest_completed:<id>` → "Quest '…' · completed", objective guids → objective titles,
  `quest_done` entries → quest titles, the `quest_deadline:…` param → quest + objective. Requires graphcore ≥ 0.25.0.

## [0.5.0]

### Fixed
- **Auto-evaluate now reacts to raised signals.** `EnableAutoEvaluate` previously only subscribed to
  parameter and collection changes, so a quest gated purely on `SignalRaisedCondition` stayed frozen (a
  signal is neither a parameter nor a collection). It now also subscribes to `BaseContext.OnAnySignalRaised`
  (graphcore 0.23.0), so signal-only quests derive automatically. Requires graphcore ≥ 0.23.0.
- **Localization adapter keys off the effective quest id, not the raw QuestId.** A quest authored with no
  explicit `QuestId` (relying on the `GraphId` fallback) made `QuestGraphLocalizationAdapter` emit no keys,
  while `QuestEvaluator` looked up `quest_<GraphId>` — a permanent localization-audit miss. Both now resolve
  the id through the new `QuestGraph.ResolveQuestId()` (QuestId, else GraphId), so emitted and queried keys
  can never drift.

### Added
- **`QuestGraph.ResolveQuestId()`** — the single source of truth for a quest's effective logical id.
- **`QuestGraphValidator` (Editor) — static quest-aware validation.** A quest is a reactive objective DAG with
  no Start/End, so the core `GraphValidator` does not apply. The new validator reports the quest authoring
  mistakes that otherwise fail silently at runtime: no objectives (Error), an objective with no Completion
  Condition that can never auto-complete (Warning), an unreachable k-of-N prerequisite gate (Error), and an
  unreachable or non-positive `Threshold` completion rule (Error / Warning). Reuses graphcore's
  `GraphValidationReport` / `GraphIssue`. Menu: `Faolline ▸ Quest ▸ Validate Selected Quest`.

## [0.4.0]

### Added
- **Quantified objectives.** `ObjectiveNodeData` gains `ProgressCollectionKey` (a context collection whose
  count drives the display) and `ProgressTarget` (the goal, e.g. 10). `ObjectiveView` surfaces `Progress`
  (current count) and `ProgressTarget` so a journal can show "3/10 wolves". `HasProgress` is true when
  configured. The completion condition remains independent (may be a `CollectionCountAtLeastCondition` or
  any other `BaseCondition`).
- **`Abandon()` — player-initiated quest drop.** New `QuestState.Abandoned` (value 4), distinct from
  `Failed` (condition-driven) and `Reset` (replay). Persisted in an abandoned-set in the context. An
  abandoned quest short-circuits evaluation (no further state changes until `Reset`). `IsAbandoned` property
  on `QuestEvaluator`. `Reset` clears the abandoned state along with completed/failed/rewarded.

## [0.3.0]

### Added
- **`AnyRequired` + `Threshold` completion rules.** Quest-level completion now supports three modes: `AllRequired`
  (default — every non-optional objective must complete), `AnyRequired` (a single required objective completing
  finishes the quest), and `Threshold(n)` (at least *n* required objectives must complete). Set via
  `QuestBuilder.CompletionRule(...)`. Gives designers a one-liner for "do any of these" or "do 3 of 5" quests
  without k-of-N workarounds at the objective level.

### Changed
- **Ecosystem-wide documentation pass** — tooltips, headers, `[HelpURL]` on key types, README updates.
- **Align `package.json` with ecosystem conventions** (add `author`, remove empty URLs).

## [0.2.0]

### Added
- **Auto-wire localization from `LocalizationContext`.** When a `LocalizationContext` is present the quest
  evaluator automatically resolves its localization provider — journal `DisplayName` / `Description` are localized
  with no manual wiring.
- **Generic localization adapter + deterministic quest keys.** `QuestLocalizationAdapter` implements
  `IGraphLocalizationAdapter` so the localization build discovers quest graphs and generates keys deterministically
  (`quest_<questId>_obj_<objectiveId>_name`, etc.). Per-node `LocalizedAssetFlags` respected.
- **`ContextWatch` auto-evaluate** — `QuestEvaluator` can subscribe to context changes and re-evaluate
  automatically, so the host doesn't need to call `Evaluate()` after every context write.

### Changed
- **Per-node `LocalizedAssetFlags` support** following graphcore 0.19.0; the quest localization adapter respects
  per-node flags for asset table filtering.
- **`QuestBuilder` edge `PortName` aligned** with `ObjectiveNodeView` for consistency between code-first and
  editor-authored quests.
- **All inspectors route through `BuildNoSelectionContent`** for consistent panel behavior.
- **`NodeId` populated on `LocalizationKeyEntry`** in the quest localization adapter.
- **Manifest asset collection naming** fixed for quest graphs.
- **Sample quest asset removed** from localization dashboard (it polluted the coverage counts).

## [0.1.5]

### Changed
- **Quest editor registers for GraphLink navigation.** `QuestGraphEditorWindow` now registers itself with
  `GraphEditorWindowRegistry` (and exposes `Open(QuestGraph)`), so double-clicking a `GraphLinkNodeData` that
  targets a `QuestGraph` opens it in the Quest editor. Dependency floor: graphcore `0.17.0` → `0.18.0`. No
  runtime/API change to the quest library itself.

## [0.1.4]

### Changed
- **`QuestEvaluator` now warns on an unreachable k-of-N gate.** When an objective's `RequiresAtLeast(count, …)`
  is larger than its number of prerequisites, the objective can never unlock (stays Locked forever) — that used to
  be a silent footgun. The evaluator now logs a `[GraphQuest]` warning at construction naming the objective and the
  count vs prerequisite mismatch. No behaviour change otherwise. Dogfood finding.

## [0.1.3]

### Changed
- **Documented the k-of-N quest-completion trap on `ObjectiveBuilder.RequiresAtLeast`.** A quest only reaches
  `Completed` when ALL its non-optional objectives are complete, so for a "do k of N" quest the N counted
  sub-objectives must be marked `Optional()` (with one required join objective carrying `RequiresAtLeast(k, …)`)
  — otherwise the quest waits for all N. Also notes that `count` greater than the prerequisite count leaves the
  join permanently Locked. Doc-only; surfaced by a dogfood that modelled the N relics as required objectives.

## [0.1.2]

### Changed
- **Sample now builds the canonical GraphCore primitive nodes.** `QuestSampleBuilder` (and the regenerated
  `SampleQuest.asset`) use `Faolline.GraphCore.BoolCondition` / `SetBoolAction` directly, following the removal of
  the `GraphStandard.*` back-compat subclasses. Dependency floors bumped: graphcore `0.14.0` → `0.17.0`,
  graphstandard `0.10.1` → `0.12.0`. No runtime/API change to the quest library itself.

## [0.1.1]

### Added
- **Entry / terminal objective cues in the editor.** A quest has no Start/End node (it is a reactive objective
  DAG — no traversal cursor), so the Quest Graph editor now marks each objective that is an **entry** (no
  prerequisite) or **terminal** (nothing depends on it) right on the node, so the begin/end of the DAG reads at a
  glance (cues refresh on Save / ↻ Refresh after edges change). New `QuestGraphView.HasPrerequisite` /
  `HasDependent` topology helpers; the README documents why there is no Start/End. +1 EditMode test.

## [0.1.0]

### Added
- **Initial release — quests & objectives derived from the shared context.** A domain library above graphcore +
  graphstandard. Quests (`QuestGraph`) hold objectives (`ObjectiveNodeData`) whose states
  (`Locked`/`Active`/`Completed`/`Failed`) are derived from a `BaseContext`:
  - **Prerequisite gating** (linear chains AND DAGs) delegated to graphstandard's `ReactiveEvaluator` — objectives
    are nodes, prerequisites are edges; "back" is a re-pass, not an undo.
  - **Completion / fail conditions** are graphcore `BaseCondition`s; **rewards** are graphcore `BaseAction`s fired
    **exactly once** on the completed transition (guarded by a context "rewarded" set). No new condition language.
  - **Code-first fluent builder** (`QuestBuilder` / `ObjectiveBuilder`); cyclic prerequisites are rejected at
    `Build()` with a `[GraphQuest]` diagnostic. Prerequisites are all-of-N (`Requires`) or **k-of-N**
    (`RequiresAtLeast(k, …)`) — the latter surfaces graphstandard's `ReactiveEvaluator` k-of-N gating, so a
    "do 2 of these 3" gate needs no synthetic counter objective.
  - **`QuestEvaluator.Reset()`** clears a quest's progress for replay (its scoped completed/failed/rewarded sets
    only — other quests sharing the context are untouched), so one-shot rewards can fire again.
  - **Journal data layer** for a consumer quest-log UI: per-objective `DisplayName` (via `.Named(...)`, backed by
    `BaseNodeData.Title`) and `Description` (`.Describe(...)`), quest-level `DisplayName`/`Description`, and
    `QuestEvaluator.GetObjectives()` → `ObjectiveView` snapshots (id + label + description + required + state) plus
    `RequiredCompleted`/`RequiredTotal` progress — so the consumer needs no id→label table of its own. The library
    ships the data; the in-game UI stays consumer territory.
  - **Localized journal text.** `QuestEvaluator.UseLocalization(ILocalizationProvider)` treats objective/quest
    `DisplayName` + `Description` as localization KEYS resolved through the provider's current locale (else they
    stay literal). Uses graphlocalization's neutral abstraction (the CSV provider works without Unity
    Localization). Adds a `com.faolline.graphlocalization` 0.4.0 dependency.
  - **Quest-level** unlock condition + completion reward + `AllRequired` completion rule.
  - **Time-limited objectives.** `ObjectiveBuilder.WithTimeLimit(seconds)` + `ObjectiveNodeData.TimeLimitSeconds`:
    an Active objective Fails if not Completed within the limit. Enforced only when the host ticks
    `QuestEvaluator.Evaluate(now)` with a game clock (`Evaluate()` ignores timers); completing on the deadline tick
    still wins. `GetRemainingSeconds(id)` powers a countdown UI; the deadline is a context param (persists/reverts;
    `Reset()` re-arms it).
  - **Cross-quest chaining.** Each evaluator syncs its quest's id in/out of a shared `CompletedQuests` context set
    as it completes/un-completes; a quest can gate its unlock on other quests via `UnlockAfter(...questIds)` (or
    `QuestCompletedCondition.For(...)`). Derived from the context, so it persists through graphsave and reverts on a
    context revert; evaluate prerequisite quests before the ones chained after them.
  - **Persistence for free**: all state lives in `BaseContext` collections, so a `com.faolline.graphsave` context
    snapshot round-trips quest progress with no quest-specific snapshot type and **no runtime graphsave
    dependency**.
  - **Host seam**: `QuestEvaluator` runs against any `BaseContext` (e.g. a gameflow host's `GameFlowContext`) with
    **no dependency on gameflow**.
  - **Visual quest editor** (`com.faolline.graphquest.Editor`): a `QuestGraphEditorWindow` (open via
    `Faolline ▸ Open Quest Graph Editor` or by double-clicking a `QuestGraph` asset) with objective nodes, drawable
    prerequisite edges (From→To = "To requires From"), and an inspector for objective fields (display name,
    description, required, k-of-N prereqs, time limit, completion/fail conditions, reward) and quest-level metadata
    including the **Quest Id** (the stable id `UnlockAfter` / `QuestCompletedCondition` reference — so cross-quest
    chaining is fully authorable in the window). `QuestCompletedCondition` has a `[CreateAssetMenu]`
    (`Create ▸ GraphQuest ▸ Conditions ▸ Quest Completed`) so the chaining condition is creatable as an asset.
    `QuestGraph` has a `[CreateAssetMenu]`
    (`Create ▸ GraphQuest ▸ Quest Graph`), and `Faolline ▸ GraphQuest ▸ Create Sample Quest` builds a ready-made
    "The Keep Escape" sample asset (chain + optional objective + rewards, all sub-assets). An editor-authored quest
    with no `QuestId` scopes its state by the graph's stable `GraphId`.
- Dependencies: `com.faolline.graphcore` 0.14.0, `com.faolline.graphstandard` 0.10.1.

### Notes
- v1 is code-first; the visual quest editor and an in-game quest journal/tracker UI are deferred (libs ship data +
  seams only). EditMode-tested.
