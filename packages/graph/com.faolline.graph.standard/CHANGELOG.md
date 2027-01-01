# Changelog

All notable changes to **com.faolline.graphstandard** are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Changed — BREAKING
- The package is `com.faolline.graph.standard` (was `com.faolline.graphstandard`), its assemblies follow, and the namespace
  `Faolline.GraphStandard` is now `Faolline.Graph.Standard`.

## [0.22.0]

### Removed — BREAKING
- The obsolete `Faolline.GraphStandard.Legacy` collection actions. Use those of `Faolline.GraphCore`, which have the
  same fields.

An asset still made with a removed class shows *Missing script*. Close Unity and replace, in the `.asset` file, the
`guid` of its `m_Script` line; its values are kept:

| Action | Old guid | New guid |
|---|---|---|
| `AddToCollectionAction` | `7978f4f2fbf251d46ad1941756469c5d` | `6c2c5e984338aff4bb73181e1c0c0b62` |
| `RemoveFromCollectionAction` | `4cacd7ed1b3420b478905f4878a0a1b2` | `8dc0002e5e41b5c4da94f4455c466510` |
| `ClearCollectionAction` | `63613dc2194b73249b824e4614061b49` | `f9a129cc166e5cf40891879a4f021161` |

## [0.21.0]

### Changed — BREAKING
- The minimum Unity version is now 6000.7 (Unity 6.7). Earlier versions are no longer tested.

## [0.20.0]

### Removed — edge conditions (graphcore 0.48.0)
- `GraphBuilderBase.Edge(from, to, port, condition)` and `GraphNodeBuilder.To(target, port, condition)`: code that
  uses them no longer compiles. Branch through `AddRouter()`.

### Added
- **`GraphBuilderBase.AddRouter()`**: a Choice the run resolves by itself (`ChoiceNodeData.IsRouter`).
- **`ReactiveEvaluator.ShowInEditor()`**: shows an evaluation run on the canvas outside Play.

### Changed
- `FlowRunner` forks from a Choice only along the branches whose condition passes (from a router, only the first
  passing one); before, it ignored branch conditions. Other nodes fork along every edge.

### Changed — logs (requires graphlogging ≥ 0.3.0)
- Categories are `GraphStandard.Runtime` / `GraphStandard.Editor` and messages no longer write the `[GraphStandard]` tag by hand
  (graphlogging adds it). Info messages are now off by default (**Faolline ▸ Diagnostics ▸ Log Settings**).
- Reaching the `FlowRunner` fire cap is an error.

Requires graphcore ≥ 0.48.0.

## [0.19.0]

### Added
- **`GraphNodeBuilder.Await(SignalDef)`** and **`Await(params SignalDef[])`** — await `SignalDef` assets in the
  node's asset slot (the one the visual editor shows and `ContextTrigger`/`RaiseSignalAction` raise by GUID). With
  several, the first fills that slot and the others the OR list (`AwaitSignals`), de-duplicated; nulls warn and are
  skipped. Before, `Await(signal)` went through the implicit string conversion and stored the GUID as a raw string.
  Requires graphcore ≥ 0.45.0 (`BaseNodeData.AwaitSignalAsset`).

### Changed — BREAKING (small)
- The back-compat subclasses **`AddToCollectionAction`, `ClearCollectionAction`, `RemoveFromCollectionAction`**
  moved to the namespace **`Faolline.GraphStandard.Legacy`** and are **`[Obsolete]`**. A file importing both
  `Faolline.GraphCore` and `Faolline.GraphStandard` (the normal case — `GraphBuilder` lives here) got a CS0104
  ambiguity on each of these names; they now resolve to the GraphCore types. Assets reference the script by its
  `.meta` GUID, not its namespace, so assets created with the old types keep loading. Code naming
  `Faolline.GraphStandard.AddToCollectionAction` (or Clear/Remove) explicitly must switch to the GraphCore type.

## [0.18.0]

### Changed
- **Migrated to the shared `com.faolline.graphlogging` facade.** `GraphBuilderBase`, `GraphNodeBuilder`,
  `FlowRunner`, `ReactiveEvaluator`, and `GraphAssetBuilder` (Editor) now log through `Logging.*` under
  `GraphStandard`, toggleable from `Faolline ▸ Diagnostics ▸ Log Settings`. New dependency:
  `com.faolline.graphlogging` (0.1.1).

## [0.17.2]

### Fixed
- **`GraphBuilderBase.AddGraphLink` broke Player-target compilation.** graphcore 0.41.0 made
  `GraphLinkNodeData.TargetGraph` `#if UNITY_EDITOR`-only (it's GUID-backed and never dereferenced
  at runtime — see graphcore's own changelog), but this method's `TargetGraph = target` assignment
  had no matching guard. It compiled fine for the Editor target (where every EditMode test runs,
  which is why the whole 047-graph-soft-links test pass never caught it) but failed to compile for
  any Player build target — exactly what Addressables' Analyze tooling needs to simulate. Found by
  external testing against a real Player build, not by this repo's own test suite. `AddGraphLink`
  is now `#if UNITY_EDITOR` itself (its only real caller was already an EditMode test); nothing at
  runtime could meaningfully use a `GraphLinkNodeData`'s target anyway.

## [0.17.1]

### Fixed
- **Bumped the `com.faolline.graphcore` floor to `0.41.0`.** Stale at `0.38.0` since the 047-graph-soft-links
  merge (`GraphValidatorExtensionRegistry`, GraphLink soft reference).

## [0.17.0]

### Changed
- Bumped `com.faolline.graphcore` floor to `0.35.0` (the identity-vocabulary rename: `SignalName`→`SignalDef`,
  `CollectionName`→`CollectionDef`, `ParameterName`→`VariableDef`, etc.). No graphstandard-specific behaviour
  change — `CollectionContainsCondition`/`CollectionCountAtLeastCondition`/`CollectionItemCountAtLeastCondition`
  updated to reference the renamed graphcore types.

## [0.16.0]

### Added
- **`CollectionItemCountAtLeastCondition`** — gates on a SPECIFIC entry's quantity (e.g. "has at least 3
  potions"), reading `BaseContext.CollectionItemCount` (graphcore 0.32.0's stacking API). The per-item
  counterpart of `CollectionCountAtLeastCondition`, which counts DISTINCT entries instead.

### Changed
- Dependency floor `com.faolline.graphcore` `0.27.0` → `0.32.0` (stacking/quantities API).

## [0.15.1]

### Changed
- **Editor assembly is now `autoReferenced`** — a consumer editor script without its own asmdef can call the
  editor tooling directly (previously reachable only via reflection). No code change.

## [0.15.0]

### Added
- **`GraphNodeBuilder.Await(params string[])`** — multi-signal OR await for the code-first path. The first
  name becomes the primary await, the rest go to graphcore 0.27.0's `BaseNodeData.AwaitSignalNamesExtra`
  (plain strings, so a built graph saved to an asset keeps its multi-await). The runner resumes on the first
  awaited signal that passes the resume conditions. The single-string `Await` keeps its exact behaviour.
- **`ReactiveEvaluator.DetachEditorProbe()` / `FlowRunner.DetachEditorProbe()`** — unregister the engine's
  editor live-state probe. A host that discards an engine (teardown, rebuilding it over the same graph) must
  call this so the dead engine's probe does not shadow the new one in the graph editor. No-op in player builds.

### Changed
- **Dependency floor `com.faolline.graphcore` `0.20.0` → `0.27.0`** (the builder writes
  `AwaitSignalNamesExtra`).

### Fixed
- Removed a duplicated XML doc block on `GraphBuilderBase.Edge`.

## [0.14.0]

### Added
- **`GraphBuilder.AddGraphLink(target, note)`** — fluent builder support for the non-executing
  `GraphLinkNodeData` documentary reference, replacing the raw `graph.AddNode(new GraphLinkNodeData{…})`
  boilerplate. Left unconnected by default (it is authoring metadata, never run). (Cryptique dogfood backlog.)

## [0.13.0]

### Added
- **`RemoveFromCollectionAction`** — removes a configured value from a context collection. Symmetric
  counterpart of `AddToCollectionAction`. `Create > Faolline/Actions/Remove From Collection`.
- **`ClearCollectionAction`** — empties a context collection. `Create > Faolline/Actions/Clear Collection`.

## [0.12.1]

### Changed
- **Documented the auto-GUID node id on `GraphNodeBuilder`.** Clarified on the class summary that every added node
  gets a generated GUID id and that you must call `.Id("…")` to give a stable, readable id when runtime code (or a
  save key, or another graph) addresses the node by string — easy to forget. Doc-only. Cryptique rebuild finding.

## [0.12.0]

### Removed (breaking)
- **The back-compat primitive subclasses are gone.** `BoolCondition`, `IntCondition`, `FloatCondition`,
  `StringCondition`, `AlwaysTrueCondition`, `AlwaysFalseCondition`, `SetBoolAction`, `SetIntAction`,
  `SetFloatAction`, `SetStringAction`, `LogAction` (the thin subclasses kept in 0.10.3 / 0.11.0) were removed now
  that the canonical implementations live in GraphCore. **Use `Faolline.GraphCore.*` directly.** This fully
  eliminates the CS0104 ambiguity with `GraphDialogue.*`. Existing assets typed as the old `GraphStandard.*`
  primitives must be re-pointed to the GraphCore type (the in-repo sample was regenerated). The domain-neutral
  collection nodes (`CollectionContains…`, `CollectionCountAtLeast…`, `AddToCollectionAction`) remain here.

### Changed
- **The primitive condition/action set now subclasses the canonical GraphCore types** (following the bool pair in
  0.10.3): `IntCondition`, `FloatCondition`, `StringCondition`, `AlwaysTrueCondition`, `AlwaysFalseCondition`,
  `SetIntAction`, `SetFloatAction`, `SetStringAction`, `LogAction` are now thin back-compat subclasses of
  `Faolline.GraphCore.*`. Public surface and behaviour are unchanged (fields/properties inherited; warnings now
  carry a `[GraphCore]` prefix, `LogAction` logs `[GraphCore] …`). Existing `GraphStandard/…` assets and code keep
  working. The domain-neutral collection nodes (`CollectionContains…`, `AddToCollectionAction`) stay here.

### Removed (source-breaking)
- **`Faolline.GraphStandard.ComparisonOperator` was removed** — it is now `Faolline.GraphCore.ComparisonOperator`
  (same names/values, so serialized enum values in existing assets are unaffected). Source that referenced the
  enum by its old namespace must switch to `Faolline.GraphCore.ComparisonOperator`. Requires graphcore `0.17.0`.

### Changed
- **`BoolCondition` / `SetBoolAction` now subclass the canonical GraphCore types** (the implementation was hoisted
  to `Faolline.GraphCore.BoolCondition` / `SetBoolAction`). Public surface and behaviour are unchanged
  (`ParameterKey` / `ExpectedValue` / `WarnOnMissing` are inherited; the absent-key warning now carries a
  `[GraphCore]` prefix). Existing `GraphStandard/…` assets and code keep working; new graphs should prefer the
  GraphCore types. Resolves the CS0104 ambiguity with `GraphDialogue.*` for consumers importing both. Requires
  graphcore `0.16.0`.

### Changed
- **Scalar conditions are silent on an absent key by default.** `BoolCondition`, `IntCondition`,
  `FloatCondition` and `StringCondition` now read a missing parameter key as `false` *without* logging — matching
  the collection conditions, which were already silent. An optional `WarnOnMissing` toggle (default `false`)
  opts back into the previous warning when a configurator wants it. A *wrong-typed* value still always warns (a
  real misconfiguration, not an absence). Backlog finding #2.

### Fixed
- **`GraphAssetBuilder.Save` now sweeps sub-asset references generically.** It reflects over every
  `BaseCondition` / `BaseAction` field (single or `List<>`) on the graph itself and on any node subclass, so a
  downstream lib's own node type (e.g. a quest objective's completion condition + reward) is persisted as a
  self-contained sub-asset without the builder knowing the type. Previously only the universal
  OnEnter/OnExit/Entry/Resume hooks (and choice conditions) were collected. Backlog finding #3.

## [0.10.1]

### Changed
- **Dependency floor alignment (chore).** Bumped the `com.faolline.graphcore` floor to `0.14.0` to match the
  current ecosystem. No code change.

## [0.10.0]

### Added
- **Domain-neutral standard nodes promoted here** — the generic set/compare/log conditions & actions that were
  only available prefixed in starterGraph (`Starter*`) / graphTest (`Test*`) now have a single canonical home:
  conditions `IntCondition`, `FloatCondition`, `StringCondition`, `BoolCondition`, `AlwaysTrueCondition`,
  `AlwaysFalseCondition` (+ the `ComparisonOperator` enum), and actions `SetIntAction`, `SetFloatAction`,
  `SetStringAction`, `SetBoolAction`, `LogAction`. All `[CreateAssetMenu]` under `GraphStandard/…`, operating
  purely on `BaseContext` + a string key (nothing domain-specific). `[GraphStandard]` log prefix.

### Notes
- Additive (MINOR); graphcore untouched. Purely additive — starterGraph keeps its copies as the template and
  graphTest keeps its as the sandbox fixtures; this just gives the buffer lib its canonical set/compare/log set.
  6 EditMode tests.

## [0.9.0]

### Added
- **Live run-cursor probes (editor)** — `ReactiveEvaluator` and `FlowRunner` self-register a graphcore
  `IGraphRunProbe` while playing, so the graph editor window paints their live state on the open graph (the
  reactive, cursor-less counterpart of the Linear cursor): reactive nodes show Locked / Available / Completed,
  flow nodes show the fired set (Completed) with the most-recent fire pulsing. Editor-only (`#if UNITY_EDITOR`),
  compiled out of player builds; the engines' execution logic is untouched (they notify via their existing
  events). `FlowRunner` now keeps its graph reference for the probe.

### Notes
- Additive (MINOR); graphcore untouched. Pairs with graphcore 0.10.0's live run-cursor seam.

## [0.8.0]

### Added
- **`GraphNodeBuilder.Id(string)`** — override a node's auto-GUID with a stable, readable id (e.g. `"room_hub"`)
  so runtime code can address that exact node of a built/authored graph by a known id. Call before wiring edges
  (edges read the id when created); empty is ignored. From round-6 dogfooding (authoring assets in code needed
  stable ids to address the hub / subgraph nodes; the consumer had to hand-assemble to control them).

### Notes
- Additive (MINOR); graphcore untouched. Round-7 refinement branch.

## [0.7.0]

### Added
- **`GraphNodeBuilder.ResumeWhen(params BaseCondition[])`** — fluent authoring of an await node's resume gate
  (graphcore 0.7.0): `AddStatement(...).Await("exit").ResumeWhen(cond)`. Appends to the node's
  `ResumeConditions` (all must pass for a matching signal to resume; a failing gate keeps the node parked,
  re-armable). Mirrors `When` (entry conditions).

### Changed
- Dependency: `com.faolline.graphcore` `0.6.0 → 0.7.0` (the guarded-await capability the sugar targets).

### Notes
- Additive (MINOR); append-only. From round-4 dogfooding (option ii — gate a Linear signal on context state,
  in-graph).

## [0.6.0]

### Added
- **`ReactiveEvaluator.OnNodeLocked`** — a symmetric re-lock event (`Action<string>`), the Locked-state
  counterpart of `OnNodeAvailable`/`OnNodeCompleted`. Fires on a backward transition during `Reevaluate`
  (step-back / replay drops the completed-set below a node's threshold) and once per initially-Locked node
  during `Start()`, so a host can react to re-locking without inferring it. Routed through the existing
  emission choke point — identical firing semantics to the other two events; derivation unchanged.

### Changed
- **README** — the reactive-hosting section now leads with `MarkCompleted` (own the evaluator) and states
  explicitly that `MarkCompleted` and the `OnCollectionChanged → Reevaluate` bridge are **alternatives**, not
  to be combined (the bridge is only for the *action-writes-the-set* path; combining double-evaluates). From
  round-4 dogfooding (a consumer needed a re-read to see the two paths were exclusive).

### Notes
- Additive (MINOR); graphcore + gameflow untouched; existing public API append-only.

## [0.5.0]

### Added
- **Universal collection primitives** (Runtime) — authorable standard nodes/edges for graphcore's string-set
  collections, promoting what previously lived only in the `graphTest` fixtures into the real lib:
  - **`AddToCollectionAction`** (`GraphStandard/Actions/Add To Collection`): a node enter/exit action that
    records a configured value into a configured collection key. Idempotent; a graceful no-op on empty
    key/value.
  - **`CollectionContainsCondition`** (`GraphStandard/Conditions/Collection Contains`): satisfied when the
    collection contains a configured value (absent key ⇒ false).
  - **`CollectionCountAtLeastCondition`** (`GraphStandard/Conditions/Collection Count At Least`): satisfied
    when the collection's count reaches a threshold — how a "k-of-N done unlocks this" gate is expressed on a
    Linear edge (threshold 0 ⇒ always true; absent key ⇒ count 0).

### Notes
- Additive (MINOR); graphcore + gameflow + graphTest untouched (the graphTest collection fixtures remain as the
  reactive-engine test reference). From round-3 dogfooding (the slice-5 boot-seam growth path made usable).
- **Reactive-hosting pattern** (README): a Linear flow records completion through `AddToCollectionAction` into a
  shared *completed-set*; a `ReactiveEvaluator` over the **same** context (k-of-N via `requiredCounts`) derives
  the unlocks; the consumer bridges with a two-line `BaseContext.OnCollectionChanged(key, _ => evaluator.Reevaluate())`,
  and shares the context with the driver via the gameflow `Boot(context, registry)` seam. No bespoke action,
  condition, or engine needed. A turnkey wrapper that owns the evaluator is deferred until dogfooding justifies it.

## [0.4.0]

### Added
- **`GraphBuilder<TGraph>`** (Runtime): a public fluent, code-first builder for any `BaseGraph` subclass over
  graphcore's universal types — `AddStart/AddStatement/AddChoice/AddSubGraph/AddEnd` return a node handle
  (`Title/At/OnEnter/OnExit/When/Await/Wait/Checkpoint/Choice/AsEntry/To`); `Edge`/`Build`. Auto-GUID ids,
  auto-column positions; choice edges route by choice title. Adds no runtime behavior. Replaces the
  GUID/`AddNode`/`AddEdge` boilerplate consumers previously copied from an internal sample.
- **`GraphAssetBuilder.Save(graph, path)`** (new Editor assembly `com.faolline.graphstandard.Editor`):
  persists a graph as an asset with its attached actions/conditions as sub-assets (only objects not already
  persisted), self-contained and reloadable.

### Notes
- Additive (MINOR); graphcore untouched. From round-2 dogfooding — code-first graph construction was the
  remaining ergonomic gap (hit in both rounds).

## [0.3.0]

### Added
- **Flow engine** (`FlowRunner`) — the third execution engine: cursor-less and multi-active. Firing a node
  runs its `OnEnterActions`, emits `OnNodeFired`, then **forks** to every condition-passing outgoing edge; a
  node with multiple incoming edges **joins** on a k-of-N rendezvous (default = all incoming = AND).
  Re-pass is intentional (cycles bounded by a fire-count safety cap that warns); per-node **one-shot** marks
  fire at most once until `Reset`. Join thresholds and one-shot are constructor config — graphcore untouched.

### Fixed
- `FlowRunner` join bookkeeping now uses a stable per-edge token assigned at construction instead of
  `BaseEdgeData.Id`. A graph built in code with empty edge ids previously collapsed distinct incoming edges
  into one bucket, deadlocking an AND-join (or firing an OR-join too eagerly).
- `FlowRunner` cascade is now driven by an explicit work queue instead of recursion, so a deep or wide flow
  cannot overflow the call stack before reaching the safety cap.

## [0.2.0]

### Added
- **Generic threshold join** for the Reactive engine: `ReactiveEvaluator` takes an optional
  `requiredCounts` map (node id → k). A node becomes Available when at least *k* of its *N* prerequisites are
  Completed. `k = N` is AND (the default for any unlisted node), `k = 1` is OR, `1 < k < N` is N-of-M,
  `k ≤ 0` is ungated, `k > N` never auto-available. Additive and source-compatible — all 0.1.0 callers keep
  the default AND behavior.

## [0.1.0]

### Added
- Initial release of the buffer library above `com.faolline.graphcore`.
- **Reactive engine** (`ReactiveEvaluator`, `ReactiveNodeState`): cursor-less prerequisite/progression DAG.
  Reads each edge as a prerequisite and derives `Locked | Available | Completed` from graph topology plus a
  completed-set collection on the shared `BaseContext`. `MarkCompleted` cascades unlocks and raises
  `OnNodeAvailable` / `OnNodeCompleted`; `Start` emits the initial state; `Reevaluate` re-derives idempotently
  after a host step-back.
