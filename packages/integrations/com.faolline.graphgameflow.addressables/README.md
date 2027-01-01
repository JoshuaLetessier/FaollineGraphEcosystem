# Faolline GraphGameFlow — Addressables Bridge

**Version**: 0.8.0 — **Unity**: 6000.7+ — **Depends on**: `com.faolline.graphgameflow` ≥ 0.20.0, `com.unity.addressables` ≥ 2.2.2, `com.faolline.graphlogging` ≥ 0.3.0

Optional T3 adapter: an `ISceneLoader`/`ISceneUnloader` (from `com.faolline.graphgameflow`) backed by
`com.unity.addressables`, so `LoadSceneAction`/`UnloadSceneAction` can load a scene by **Addressable key**
instead of a **Build Settings** entry. Install this only if your project uses Addressables; graphgameflow
core stays dependency-free either way — this bridge exists precisely so Addressables is never forced on a
consumer who doesn't use it.

---

## Usage

```csharp
[SerializeField] private AddressablesSceneLoader _loader;   // component in your persistent bootstrap scene
[SerializeField] private GraphFlowDriver _flow;

void Awake() => _flow.SceneLoader = _loader;   // AddressablesSceneLoader is ISceneLoader/ISceneUnloader-compatible
```

Then on a `LoadSceneAction`/`UnloadSceneAction`, set **Scene Name** to the scene's **Addressable key**
(address, label, or GUID) — not necessarily its file name — and skip the Build Settings step entirely. With
this package installed, the inspector shows a "Build Settings / Addressable" toolbar: switch to
**Addressable** to pick from registered scene addresses via a dropdown instead of typing the key by hand, and
use **Mark as Addressable** to promote a plain project scene into an Addressable entry in one click.

**Mark as Addressable** (scenes here, graphs in `GraphKeyRegistryWindow`) never reorganises your groups: an
asset that is already an entry keeps its group and only gets the new address; a new entry goes into the group
of its nearest Addressable ancestor folder, and only falls back to the default group when there is none.

`AddressablesSceneLoader` mirrors `AsyncSceneLoader`'s whole contract, so it is a drop-in swap wherever an
async loader is wanted:

- **Queued, never dropped**: concurrent load/unload requests join a FIFO queue drained serially.
  `IsLoading` / `PendingCount` expose the state.
- **Progress + lifecycle events**: `SceneLoadStarted`, `SceneLoadProgress(key, 0..1)`, `SceneLoadReady`,
  `SceneLoadCompleted`, `SceneUnloadStarted`, `SceneUnloadCompleted` — all keyed by the Addressable key.
- **Manual activation gate**: `AutoActivate = false` holds a loaded scene ready-but-inactive until
  `ActivateReadyScene()` is called (a fade-out, a "press to continue" beat); `MinimumDisplayDuration` avoids
  a one-frame flash.
- **Completion signals**: `LoadCompletedSignal` / `UnloadCompletedSignal` (`SignalDef`) + `SignalDriver`
  raise each completion into a `GraphFlowDriver` (key as string payload) — park the flow on an await-signal
  node right after the scene action and it resumes exactly when the operation lands. No manual event wiring.
- **Failure signals**: a failed load/unload (invalid key, missing content build…) never raises its
  completion signal, so a node awaiting only that would park forever. Set `LoadFailedSignal` /
  `UnloadFailedSignal` too, and add them as a SECOND `AwaitSignalNamesExtra` entry alongside the completion
  signal (graphcore's await-signal already resolves on any one of several — logical OR) — a failure resumes
  the flow instead of stalling it. Payload is `"{key}: {reason}"`, naming both what failed and why. Plain
  C# events `SceneLoadFailed`/`SceneUnloadFailed` (key, then reason) are also available. An invalid key can
  fail synchronously — the failure signal is deliberately delayed by one frame so it still delivers live to
  a node that just parked, rather than needing `BaseNodeData.ResumeIfSignalAlreadyRaised` to recover it (a
  useful backup for manually-advanced flows regardless). `SceneAwaitSetup.ConfigureLoadAwait` (in
  `com.faolline.graphgameflow`) sets up an await node for all of this in one call.
- **`StuckOperationWarningAfter`**: logs a warning (and raises `OperationTakingTooLong`) if a single
  load/unload has been in flight longer than a configurable threshold (default 15s; 0 disables it) — for the
  different failure shape signals can't help with, a request that never resolves to success OR failure at
  all. Diagnostic only; never alters the flow.
- **`PauseDriverWhileLoading`**: freezes the target driver's time (a parked timed wait holds) while the
  queue is busy, resuming it when the queue drains; never touches a pause the consumer set themselves.

The one difference from `SceneManager`-based unloading: Addressables needs the load's own operation handle
to unload, not just a name, so `UnloadScene` only works on a scene **this loader instance** loaded — an
unrecognised key logs a graceful `[GraphGameFlow]` error instead of throwing, exactly like every other
misuse in this ecosystem. A scene unloaded some other way in the meantime (by a `Single`-mode load, or
through `SceneManager` directly) is forgotten, and unloading it fails the same way (`SceneUnloadFailed`,
`UnloadFailedSignal`) rather than reporting a success.

---

## Architecture

```
com.faolline.graphgameflow.addressables
│
├── Runtime/
│   ├── AddressablesSceneLoader.cs        ISceneLoader + ISceneUnloader over Addressables.LoadSceneAsync/UnloadSceneAsync
│   ├── AddressablesGraphCatalog.cs       IGraphCatalog over Addressables.LoadAssetAsync<BaseGraph>
│   └── PreloadNextChapterAction.cs       BaseAction, soft AssetReferenceT<BaseGraph>, early chapter preload
└── Editor/
    ├── AddressablesSceneKeyProvider.cs   registers with graphgameflow's SceneKeySourceRegistry seam
    ├── AddressablesGraphKeyProvider.cs   registers with graphgameflow's GraphKeySourceRegistry seam
    └── AddressableEntryPromotion.cs      shared "Mark as Addressable" group-placement rule
```

The `Runtime` half is the actual transport swap — all the heavy lifting (the action model, the driver, the
signal bridge) is done by `com.faolline.graphgameflow`. The `Editor` half is purely an authoring convenience:
it plugs registered Addressable scene/graph entries into the existing `LoadSceneAction`/`UnloadSceneAction`/
`GraphKeyRegistryWindow` dropdowns via `SceneKeySourceRegistry`/`GraphKeySourceRegistry` — `graphgameflow`
core never references `com.unity.addressables` itself; this package's assemblies are the only place that does.

### Soft chapter preloading — `PreloadNextChapterAction` (since 0.5.0)

Carries a soft `AssetReferenceT<BaseGraph>` (never a build-time dependency of the graph that owns it).
Placed early in a chapter's flow, it triggers the next chapter's load ahead of time; on completion it sets
`GameFlowContext.PendingNextGraph` and optionally raises a `SignalDef`:

```csharp
// Form A — early trigger, reboot from OnEnded once the chapter naturally finishes:
driver.OnEnded += () => { driver.Graph = context.PendingNextGraph; driver.Boot(context, registry); };

// Form B — park on signal (pair the action's CompletedSignal with an AwaitSignalNames node):
// no extra code — the flow just parks until the preload resolves, like any other await-signal node.
```

Verify the soft-loading contract with a real Addressables Analyze pass, not code inspection alone: the
current chapter's group must not pull in the next chapter's content (see `specs/047-graph-soft-links/quickstart.md`).

---

## Testing

- **EditMode**: argument guards and interface compliance — no Addressables initialisation needed — plus the
  "Mark as Addressable" group placement (`AddressableEntryPromotionTests`), run against a temporary,
  never-persisted `AddressableAssetSettings` so the project's own Addressables configuration is untouched.
- **PlayMode**: real `Addressables.LoadSceneAsync`/`UnloadSceneAsync` calls against this package's own
  dedicated test scenes (`AddressablesSceneA`/`AddressablesSceneB`) — deliberately never the graphgameflow
  core package's `GameFlowCrossSceneA`/`GameFlowCrossSceneB`, which several of core's own fixtures already
  share, so a `Single`-mode load here can never collide with an unrelated fixture in another package's test
  assembly. Registered as Addressable entries for the fixture's lifetime under the "Use Asset Database
  (fastest)" Play Mode script (no content build required). This is the standard way to exercise Addressables
  from the Editor; see `AddressablesSceneLoaderPlayModeTests` for the registration/cleanup fixture.
  `FailedLoadReleasePlayModeTests` checks that a failed load is released, by routing a key to a test-only
  provider that fails on demand (registered through a test-only locator, no seam in the production classes).
  `GraphCatalogReleasePlayModeTests` does the same with a provider that succeeds, to check that one
  `IGraphCatalog.Release` frees every resolve of the key.

## Constraints

Same conventions as the rest of the ecosystem: `[GraphGameFlow]` log prefix on misuse, C# `Action<T>` events
(no `UnityEvent`), one class per file, XML docs.

## Diagnostics

Every class in this package (`AddressablesSceneLoader`, `AddressablesGraphCatalog`,
`PreloadNextChapterAction`, and the Editor key-provider tools) logs through the shared
`com.faolline.graphlogging` facade instead of raw `Debug.Log`, so its `"GraphGameFlow"`-category
messages can be toggled off from **Faolline ▸ Diagnostics ▸ Log Settings** alongside the rest of the
ecosystem.

## Changelog

See [CHANGELOG.md](CHANGELOG.md).
