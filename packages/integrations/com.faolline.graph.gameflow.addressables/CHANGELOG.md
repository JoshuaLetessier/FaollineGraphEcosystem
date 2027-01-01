# Changelog

All notable changes to **com.faolline.graphgameflow.addressables** are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Changed — BREAKING
- The package is `com.faolline.graph.gameflow.addressables` (was `com.faolline.graphgameflow.addressables`), its assemblies follow, and the namespace
  `Faolline.GraphGameFlow.Addressables` is now `Faolline.Graph.GameFlow.Addressables`. Assets, scenes and prefabs made in v1 keep their components.

## [0.8.0]

### Changed — BREAKING
- The minimum Unity version is now 6000.7 (Unity 6.7). Earlier versions are no longer tested.

## [0.7.2]

### Fixed
- The PlayMode tests find their scenes when the package is installed from git: their path was this repository's.

## [0.7.1]

### Changed — logs (requires graphlogging ≥ 0.3.0)
- Categories are `GraphGameFlow.Runtime` / `GraphGameFlow.Editor` and messages no longer write the `[GraphGameFlow]` tag by hand
  (graphlogging adds it). Info messages are now off by default (**Faolline ▸ Diagnostics ▸ Log Settings**).
- Marking an asset as Addressable always reports it.

## [0.7.0]

### Changed — `AddressablesGraphCatalog.Release` implements `IGraphCatalog.Release`

graphgameflow 0.19.0 adds `Release(string graphId)` to `IGraphCatalog`, so a host can release a resolved
graph without knowing which catalog it uses. `AddressablesGraphCatalog.Release` already did what the
interface now asks (release every handle held for the key, warn when there is none); its behaviour is
unchanged. New PlayMode test `GraphCatalogReleasePlayModeTests`: two resolves of the same key, one release
through the interface, and the Addressables operation is actually destroyed.

Dependency floor: `com.faolline.graphgameflow` raised to `0.19.0`.

## [0.6.3]

### Fixed — unloading a scene that was already gone reported a success

`AddressablesSceneLoader` keeps a key → handle map of the scenes it loaded, and only `UnloadScene` removed
entries from it. A scene can be unloaded without it, though: a `Single`-mode load unloads every other scene,
and so does a direct `SceneManager.UnloadSceneAsync`. Addressables then releases that load's handle itself,
the entry stays behind, and a later `UnloadScene` on that key ran `Addressables.UnloadSceneAsync` on a dead
handle. That call doesn't throw: it completes immediately, so the loader raised `SceneUnloadCompleted` and
`UnloadCompletedSignal` without unloading anything. If another loader had loaded the same scene again in the
meantime, that instance stayed loaded while the flow was told it was gone.

- After a `Single`-mode load, the loader forgets every scene that is no longer loaded.
- `UnloadScene` on a scene that has since been unloaded some other way fails like any other refused unload
  (`[GraphGameFlow]` error, `SceneUnloadFailed`, `UnloadFailedSignal`) and drops the entry.

Found while auditing Cryptique's Addressables use (reported as a hypothesis; confirmed by two new PlayMode
tests in `AddressablesSceneLoaderPlayModeTests`, both red before the fix).

## [0.6.2]

### Fixed — a failed Addressables load was never released

A failed `AsyncOperationHandle` still holds the caller's reference: Addressables never destroys the operation
until it is released. Three places dropped that handle on the failure path without releasing it:

- **`AddressablesGraphCatalog.Resolve`** — a failed (or null-result) resolve was never stored in the handle
  map, so `Release(graphId)` could not reach it either. Each failed resolve leaked one operation.
- **`AddressablesSceneLoader.LoadScene`** — same for a failed scene load: it never reaches the loaded-scenes
  map, so no later `UnloadScene` could release it.
- **`PreloadNextChapterAction`** — worse than a leak: the `AssetReference` kept holding the failed handle and
  refuses to load again while it does ("Attempting to load AssetReference that has already been loaded"),
  so a failed preload could never be retried — executing the action again also threw on the invalid handle
  it got back.

All three now release the handle as soon as the failure is known, before logging it and raising the failure
callback/event/signal. Covered by new PlayMode tests (`FailedLoadReleasePlayModeTests`) that route a key to
a test-only provider failing on demand, and check that the failed operation is actually destroyed.

## [0.6.1]

### Fixed — "Mark as Addressable" moved already-grouped assets into the default group

Found in Cryptique: zone graphs split into per-chapter groups ended up in `Default Local Group`.
`AddressablesGraphKeyProvider.Promote` and `AddressablesSceneKeyProvider.Promote` both called
`CreateOrMoveEntry(guid, DefaultGroup)`, which MOVES an existing entry, so promoting an asset that was
already Addressable silently pulled it out of its group. Both now go through a shared
`AddressableEntryPromotion` rule:

- an asset that already has an explicit entry keeps its group; only its address changes;
- a new entry goes into the group of its nearest Addressable ancestor folder;
- only when no ancestor folder is Addressable does it fall back to the default group.

The log line now names the group the entry ended up in. Promoting a path with no asset behind it logs a
warning instead of throwing a `NullReferenceException`.

## [0.6.0]

### Changed
- **Migrated to the shared `com.faolline.graphlogging` facade.** `AddressablesSceneLoader`,
  `AddressablesGraphCatalog`, `PreloadNextChapterAction`, and the Editor key-provider tools now log
  through `Logging.*`, toggleable from `Faolline ▸ Diagnostics ▸ Log Settings`. New dependency:
  `com.faolline.graphlogging` (0.1.1).

## [0.5.2]

### Fixed — concurrent `Resolve` of the same `graphId` silently leaked a handle

Found in a second dogfooding round against a dedicated Addressables test project: calling
`AddressablesGraphCatalog.Resolve` twice for the same `graphId` before either completed — both
succeeded, but the second completion overwrote the first's stored handle, so one of the two
Addressables-refcounted handles was never reachable by `Release` again. Narrow (only the exact
concurrent-same-key case), not a common usage pattern, but a real leak. `_handles` now maps each
`graphId` to a list of handles; `Release` releases all of them.

## [0.5.1]

### Fixed — two gaps found dogfooding 0.5.0 against a dedicated Addressables test project

- **`PreloadNextChapterAction.SignalDriver`** — new public property (was write-only via the
  serialized field, with no setter). A graph built in code had no way to target a specific driver;
  it always fell back to `GraphFlowDriver.Active`, which depends on `PersistAcrossScenes` having
  been set before `Awake()` — a real ergonomics gap, not the signal-delivery bug it first looked
  like. Mirrors `AddressablesSceneLoader.SignalDriver` exactly.
- **`AddressablesGraphCatalog.Release(graphId)`** — new method. Neither `AddressablesGraphCatalog`
  nor `PreloadNextChapterAction` ever released its Addressables handle after resolving, unlike
  `AddressablesSceneLoader`; a resolved/preloaded graph stayed in memory indefinitely with no way to
  free it. `AddressablesGraphCatalog` now tracks its handles (mirroring `AddressablesSceneLoader`'s
  own loaded-scenes dictionary) and exposes `Release`; `PreloadNextChapterAction` gained
  `ReleaseNextChapter()` (delegates to `AssetReference.ReleaseAsset()`).

## [0.5.0]

### Added — graph-side Addressables adapter (soft chapter preloading)

- **`AddressablesGraphCatalog`** — `IGraphCatalog` (graphgameflow 0.17.0) resolving a `graphId` to a
  `BaseGraph` via `Addressables.LoadAssetAsync`, mirroring `AddressablesSceneLoader`'s shape.
- **`AddressablesGraphKeyProvider`** — `IGraphKeySourceProvider` mirroring `AddressablesSceneKeyProvider`,
  filtered to `BaseGraph`-typed Addressable entries; self-registers into `GraphKeySourceRegistry`.
- **`PreloadNextChapterAction`** — `BaseAction` carrying a soft `AssetReferenceT<BaseGraph>` (never a
  build-time dependency of the graph that owns it). Triggers an early asynchronous load of the next
  chapter; on completion sets `GameFlowContext.PendingNextGraph` and optionally raises a completion/failure
  `SignalDef`, supporting both the early-trigger-then-reboot and park-on-signal usage forms — no change
  to `BaseRunner`.

### Changed
- Dependency floor: `com.faolline.graphgameflow` raised to `0.17.0` (required for `IGraphCatalog`/
  `GraphKeySourceRegistry`).

## [0.4.0]

### Added
- **`com.faolline.graphgameflow.addressables.Editor`** — new Editor sub-assembly. `AddressablesSceneKeyProvider`
  registers with `graphgameflow`'s new `SceneKeySourceRegistry` seam (`graphgameflow` 0.16.0) so registered
  Addressable scene addresses show up as a dropdown on the `LoadSceneAction`/`UnloadSceneAction` inspectors,
  alongside a "Mark as Addressable" button to promote a plain project scene in one click. `graphgameflow`
  core stays external-dependency-free — this adapter package owns the only reference to
  `UnityEditor.AddressableAssets`, per the ecosystem's port/adapter rule (see `ARCHITECTURE.md`).

### Fixed
- **Bumped the `com.faolline.graphgameflow` floor to `0.16.0`** (needed for `SceneKeySourceRegistry`).

## [0.3.2]

### Fixed
- **Bumped the `com.faolline.graphgameflow` floor to `0.15.1`.** Stale at `0.15.0` — one patch behind. Found
  while fixing graphsave's corrupt-file/long-slot-name hardening. No code change here.

## [0.3.1]

### Fixed
- **Bumped the `com.faolline.graphgameflow` floor to `0.15.0`.** Stale at `0.13.1` — two floor-worthy core
  releases behind (0.14.0's `LoadedScenes` registry, 0.15.0's instant-failure signal-ordering fix this very
  package's own `AddressablesSceneLoader` relies on). Found during an ecosystem-wide version-drift sweep; the
  same category of bug as the earlier `0.12.0` floor fix, recurring because a floor isn't automatically kept
  in sync when the depended-on package moves — see the ecosystem audit notes for the general pattern. No
  code change here.

## [0.3.0]

### Fixed
- **An Addressables load that fails INSTANTLY (invalid/unregistered key) could raise `LoadFailedSignal` too
  early to be caught live.** Mirrors `AsyncSceneLoader` 0.15.0's fix: `handle.Status != Succeeded` can be
  known within the same synchronous call stack as `LoadSceneAction.Execute()`, before an awaiting node
  placed right after the load node had even parked. `LoadRoutine`/`UnloadRoutine` now defer their failure
  branch by one frame, so the signal delivers live in the common case without needing
  `BaseNodeData.ResumeIfSignalAlreadyRaised` as the only recovery path.

### Added
- **`AddressablesSceneLoader.StuckOperationWarningAfter` / `OperationTakingTooLong`** — same diagnostic as
  `AsyncSceneLoader` 0.15.0: logs a warning (and raises an event) if a single load/unload has been in flight
  longer than a configurable threshold (default 15s; 0 disables it), without ever altering the flow.

## [0.2.0]

### Added
- **`AddressablesSceneLoader.LoadFailedSignal`/`UnloadFailedSignal`.** Found via independent testing on a
  fresh isolated project (see this package's own dogfood notes): a load that fails (invalid key, bundle
  missing from a real packed build…) never raised `LoadCompletedSignal`, so a flow parked on an await-signal
  node waiting for it stalled forever with no escape route. Mirrors `AsyncSceneLoader` 0.14.0's fix: new
  `SceneLoadFailed`/`SceneUnloadFailed` C# events (key, then a human-readable reason) and, if
  `LoadFailedSignal`/`UnloadFailedSignal` are set, the matching signal raised with a `"{key}: {reason}"`
  string payload. Add the failure signal as a second `AwaitSignalNamesExtra` entry alongside the completion
  signal on the same await node — a failure resumes the flow instead of stalling it. No graphgameflow core
  change needed (the multi-signal await already existed).

## [0.1.1]

### Fixed
- **Bumped the `com.faolline.graphgameflow` floor to `0.13.1`.** Versions below that still carry the
  `LoadSceneAction.SetActiveOnLoad` bug where activation silently never fired for a key-based loader —
  exactly this package's `AddressablesSceneLoader`. The stale `0.12.0` floor let a consumer install this
  bridge against a core version where `SetActiveOnLoad` never actually worked with it. No code change here;
  the fix lives in `graphgameflow` itself.

## [0.1.0]

### Added
- **`AddressablesSceneLoader`: an `ISceneLoader`/`ISceneUnloader` backed by `com.unity.addressables`.**
  Loads a scene by Addressable key (address/label/GUID) instead of a Build Settings entry — no other change
  needed to `LoadSceneAction`/`UnloadSceneAction`, which only depend on the seam interfaces. Mirrors
  `AsyncSceneLoader`'s full contract: FIFO request queue (never drops a concurrent request), progress +
  lifecycle events (`SceneLoadStarted`/`Progress`/`Ready`/`Completed`, `SceneUnloadStarted`/`Completed`),
  a manual activation gate (`AutoActivate`/`ActivateReadyScene`/`MinimumDisplayDuration`), optional
  `LoadCompletedSignal`/`UnloadCompletedSignal` raised into a `GraphFlowDriver` (key as payload) so a flow
  can await its scene operations with zero manual wiring, and opt-in `PauseDriverWhileLoading`. New package
  (T3 adapter tier, alongside `graphsave.savesystem`) so Addressables is never forced on a consumer of the
  core `graphgameflow` package.
