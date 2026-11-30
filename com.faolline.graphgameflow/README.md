# com.faolline.graphgameflow

**Version**: 0.24.1 — **Unity**: 6000.3+ — **Depends on**: `com.faolline.graphcore` ≥ 0.48.0, `com.faolline.graphsave` ≥ 0.11.0, `com.faolline.graphlogging` ≥ 0.3.0

The **orchestrator / host layer** of the Faolline graph ecosystem. graphcore and graphstandard are strictly
**headless** (no `MonoBehaviour`, no scene knowledge); graphgameflow is the adapter that **runs** those graphs
inside a live Unity scene. It is the one ecosystem layer where Unity-specific vocabulary
(`MonoBehaviour`, `SceneManager`, the per-frame tick, graph assets) is intentionally allowed — that binding
is the package's reason to exist.

> This is the inverse of the *Universal-Abstractions-Only* rule that governs the libs beneath it, and it is
> deliberate: the headless foundation stays portable, gameflow is where it meets the Unity runtime.

---

## Architecture

```
com.faolline.graphgameflow
│
├── Runtime/
│   ├── Context/
│   │   ├── GameFlowContext       BaseContext subclass; the shared blackboard, carries the scene loader
│   │   └── GameFlowContextKeys   companion keys class (Constitution VI)
│   ├── Scene/
│   │   ├── ISceneLoader          seam: LoadScene(name, mode)
│   │   ├── ISceneUnloader        companion seam: UnloadScene(name) — additive scenes
│   │   ├── UnitySceneLoader      default impl → blocking SceneManager.LoadScene (+ async unload)
│   │   ├── AsyncSceneLoader      optional impl → queued LoadSceneAsync/UnloadSceneAsync + events + completion signals
│   │   ├── LoadSceneAction       a graphcore BaseAction (NOT a node type)
│   │   ├── UnloadSceneAction     its additive counterpart — unload a stacked scene
│   │   └── SceneAwaitSetup       one-call await-signal setup (completed OR failed) for a load/unload gate node
│   ├── Graph/
│   │   ├── IGraphCatalog         seam: GraphId → BaseGraph, independent of loading technology
│   │   ├── DirectGraphCatalog    zero-dependency in-memory IGraphCatalog impl
│   │   └── GameFlowGraph         the creatable gameflow graph asset (BaseGraph subclass)
│   ├── Bridge/
│   │   └── ContextTrigger        scene-to-graph bridge: fires actions/a signal against a driver's context
│   └── Driver/
│       └── GraphFlowDriver       the MonoBehaviour host bridge
│
└── Tests/
    ├── EditMode/                 driver wiring, scene action, full A→await→B flow (stub loader)
    └── PlayMode/                 the real Unity pump (Start/Update) driving the bridge end to end
```

---

## GraphFlowDriver — the host bridge

A scene component that runs a graph. Drop it on a GameObject, assign a `BaseGraph`, press Play.

```csharp
[SerializeField] private GraphFlowDriver _flow;

void OnEnable()
{
    _flow.OnNodeEntered      += n => Debug.Log($"entered {n.Id}");
    _flow.OnWaitingForSignal += (n, sig) => Debug.Log($"waiting for '{sig}'");
    _flow.OnEnded            += reason => Debug.Log($"ended: {reason}");
}

// from a button / trigger / input handler:
public void Continue()  => _flow.Advance();            // manual advance
public void OpenDoor()  => _flow.RaiseSignal("door");  // resume a flow parked on an await-signal node
```

- **Boots itself** on `Start` (or call `Boot()` from code). No graph / no valid start ⇒ a `[GraphGameFlow]`
  warning and it stays inert (never throws).
- **Pumps time**: `Update` forwards `Time.deltaTime` to the runner, so time-wait nodes resolve. `dt ≤ 0` is
  ignored. Set **`Paused = true`** to stop the flow's time (a parked timed wait holds its `WaitRemaining` —
  loading screens, pause menus) while `Advance`/`ChooseById`/`RaiseSignal` stay live; `AsyncSceneLoader`
  can manage it automatically (`PauseDriverWhileLoading`).
- **AutoAdvance** (default on) walks the flow node-to-node; turn it off to advance only on `Advance()`. A
  **choice** node is never auto-resolved — it pauses for a deliberate `ChooseById(id)` (re-exposed like
  `Advance`), so a host can present options and pick a branch. This makes "render an embedded dialogue
  subgraph" a ~10-line composition: resolve the host runner's current node with graphdialoguesystem's
  `DialoguePresenter`, then drive `Advance()` (lines, with AutoAdvance off) / `ChooseById(id)` (choices).
- **Re-exposes** the runner's lifecycle as C# events (no `UnityEvent`): `OnNodeEntered`, `OnNodeCompleted`,
  `OnEnded`, `OnStuck`, `OnWaitingForSignal`.
- **Stop()** detaches from the runner (called by `OnDestroy`); also callable to halt a flow.

All logic lives in the public methods (`Boot`/`Tick`/`Advance`/`RaiseSignal`/`Stop`); the Unity hooks are
thin wrappers, so the whole bridge is verifiable in EditMode.

Re-exposed events also include **`OnWaitingForTime`** (the flow entered a timed node — node + duration),
symmetric with `OnWaitingForSignal`. A scene that subscribes *after* a wait already fired (e.g. it loaded
mid-flow) can recover the parked state: **`IsWaitingForSignal`** / **`CurrentAwaitSignal`** for a signal wait,
and **`IsWaitingForTime`** / **`WaitRemaining`** / **`WaitTotal`** for a timed wait (drive a synced
countdown: `if (flow.IsWaitingForTime) label.text = $"{flow.WaitRemaining:0.0}s";`). Set
**`BootOnStart = false`** to stop auto-boot on Play and `Boot()` explicitly after configuring the driver.

**Prepare the context / register executors before boot.** `Boot(GameFlowContext context, NodeExecutorRegistry
registry)` runs the flow on a context **you** built and seeded (collections, variables, services) and a
registry of **your** node executors. A supplied context is used as-is (not re-initialised from the graph, so
your seeds survive; its scene loader is filled only when absent); nulls fall back to the defaults (`Boot()` is
`Boot(null, null)`). This is the seam for hosting a progression/ability system on the driver's shared context —
build the context, hand it to `Boot`, then wire a `ReactiveEvaluator` or `FlowRunner` onto that same context.

> **Naming note**: despite the name, neither this package nor its `GraphFlowDriver` use graphstandard's
> **Flow** engine (`FlowRunner`) — graphgameflow doesn't even depend on graphstandard, and runs entirely on
> graphcore's **Linear** `BaseRunner`. "GameFlow"/`GraphFlowDriver` and "Flow"/`FlowRunner` are an unrelated
> name collision; see graphstandard's README for what its engine table actually means by "Flow".

> **Looping game-shell**: a menu → play → win → back-to-menu shell never "ends" — model it as a cyclic Linear
> graph with **no End node** (the runner follows the single out-edge and loops; the flow stays running, no
> `OnEnded`). Set a small `BaseGraph.HistoryDepth` for a forever-looping shell. Build it fluently with
> graphstandard's `GraphBuilder`. Once `GoBack` hits the `HistoryDepth` boundary it warns once per run then
> silently no-ops on further out-of-range calls — expected on a long-running loop, not a bug.

> **Chaining flows — calling `Boot()` from your own `OnEnded` handler is safe (since 0.16.1)**: a natural
> pattern for flow-to-flow / chapter-to-chapter transitions is to reboot the same driver into the next graph
> the moment the current one ends:
> ```csharp
> _flow.OnEnded += reason => { _flow.Graph = nextChapterGraph; _flow.Boot(); };
> ```
> `BaseRunner` fires `OnEnded` synchronously from deep inside its own advance call, so this reentrant `Boot()`
> runs on the same call stack as whatever triggered the ending. The driver tracks dispatch depth
> (`BeginDispatch`/`EndDispatch`) around every top-level entry point and queues a reentrant `Boot()` call
> instead of mutating `_runner`/`_context`/`_running` mid-unwind — it replays automatically once the outer
> dispatch has fully returned. Earlier versions corrupted driver state here; this is now supported.

---

## Running a flow across scenes (important)

One driver running **one graph that spans scenes** must outlive scene loads — a `LoadScene(Single)` tears the
current scene down, and with it a driver that lives in that scene, mid-flow. Tick **Persist Across Scenes**
(or place the driver on your own `DontDestroyOnLoad` bootstrap, e.g. shared with a save system):

```csharp
[SerializeField] private GraphFlowDriver _flow;   // PersistAcrossScenes = true in the inspector

// Scene scripts in the loaded scenes reach the persistent driver without their own singleton:
void Start()
{
    var flow = GraphFlowDriver.Active;
    flow.OnWaitingForSignal += (n, sig) => { /* enable the door, etc. */ };
    if (flow.IsWaitingForSignal && flow.CurrentAwaitSignal == "door") EnableDoor();  // recover a missed wait
}
```

- `PersistAcrossScenes` (default off) calls `DontDestroyOnLoad` so the driver and its in-progress flow survive
  single-mode loads. A duplicate per-scene copy self-destructs, leaving the original running.
- `GraphFlowDriver.Active` is the current persistent driver — or, when there is none, the first non-persistent
  driver to awake (a single-scene game works with no wiring) — a deliberate, narrow exception to "no
  singletons, no service locator" for scene scripts with no other wiring path (see `INTEGRATION.md`). Prefer
  an explicit reference (a DI-registered driver, or a loader's own `SignalDriver`) wherever one is threadable.
- **Bigger games**: keep the master flow lean and model a **room / dialogue / ability as a SubGraph node**
  (graphcore's `SubGraphNodeData` → a `BaseGraph`); the substrate already nests graphs with cycle detection.

### Which scenes are loaded? — `GameFlowContext.LoadedScenes`

The driver keeps `Context.LoadedScenes` / `Context.IsSceneLoaded(name)` in sync automatically, from Unity's
own `SceneManager.sceneLoaded`/`sceneUnloaded` — not from whichever `ISceneLoader` is in use, so it stays
accurate whether a scene loaded through `UnitySceneLoader`, `AsyncSceneLoader`, an Addressables loader, or
code entirely outside the flow. Seeded with whatever is already loaded at `Boot()`. Query it from a custom
`BaseCondition`/`BaseAction` instead of importing `UnityEngine.SceneManagement` directly:

```csharp
public sealed class RequiresSceneLoaded : BaseCondition
{
    [SerializeField] private string _sceneName;
    public override bool Evaluate(BaseContext context)
        => (context as GameFlowContext)?.IsSceneLoaded(_sceneName) ?? false;
}
```

---

## Scene transitions are an action, not a node

A scene change is an ordinary graphcore **action** — attach it to **any** node's enter *or* exit list (a
statement, a choice, a subgraph node…), exactly like any other action. There is no dedicated "scene node":
that would be redundant with the action model and non-composable.

```csharp
var load = ScriptableObject.CreateInstance<LoadSceneAction>();
load.SceneName = "Level_02";
load.Mode      = LoadSceneMode.Single;     // or Additive

someNode.OnEnterActions.Add(load);          // load on entering the node
// — or someNode.OnExitActions.Add(load);   // load on leaving it
```

`LoadSceneAction` resolves the active `ISceneLoader` from the running `GameFlowContext` (defaulting to a
`UnitySceneLoader`). A missing/empty scene logs a `[GraphGameFlow]` error and the flow continues.

### Additive scenes — `UnloadSceneAction`

An additive system (hub + streamed zones, UI overlays) needs both directions. `UnloadSceneAction` is the
unload counterpart — same action model, attach it to any node's enter/exit list:

```csharp
var unload = ScriptableObject.CreateInstance<UnloadSceneAction>();
unload.SceneName = "Zone_Cellar";
leaveCellarNode.OnExitActions.Add(unload);
```

It unloads through the context's loader when that loader implements **`ISceneUnloader`** (both shipped
loaders do; a consumer-written `ISceneLoader`-only implementation warns and falls back to the default).
Unloading always goes through `SceneManager.UnloadSceneAsync` — Unity has no blocking unload — and is
guarded gracefully: a scene that isn't loaded, or is the **last** loaded scene (Unity cannot unload it),
logs a `[GraphGameFlow]` error and the flow continues.

By default an additive load leaves the previous **active scene** in charge (its lighting/fog settings keep
applying; new objects parent into it). Set **`SetActiveOnLoad`** on the `LoadSceneAction` (Additive only —
the inspector shows the toggle only for that mode) to make the new scene take over once it finishes
loading; unloading it later falls back to a remaining scene, Unity-standard.

### Addressables — `com.faolline.graphgameflow.addressables`

Want to load scenes by **Addressable key** instead of a Build Settings entry? That's a separate optional
package (`com.faolline.graphgameflow.addressables`, needs `com.unity.addressables`) — graphgameflow core
stays dependency-free either way. See that package's README for `AddressablesSceneLoader`, which mirrors
`AsyncSceneLoader`'s whole contract (queue, progress events, activation gate, completion signals, driver
pause) as a drop-in swap.

### Loading screen — `AsyncSceneLoader`

`UnitySceneLoader` is a blocking `SceneManager.LoadScene`: no progress, no seam for a loading screen. For
that, drop an `AsyncSceneLoader` component in your persistent bootstrap scene/prefab and assign it in place
of the default:

```csharp
driver.SceneLoader = asyncSceneLoader;   // an AsyncSceneLoader in the scene; ISceneLoader-compatible
```

It loads via `SceneManager.LoadSceneAsync` and raises `SceneLoadStarted`, `SceneLoadProgress(name, 0..1)`,
`SceneLoadReady`, and `SceneLoadCompleted` — wire those into your own loading-screen UI (the lib ships no
visuals). Unloads (it also implements `ISceneUnloader`) raise `SceneUnloadStarted` / `SceneUnloadCompleted`.
By default the scene activates as soon as it's ready; set `AutoActivate = false` to hold it open
until you call `ActivateReadyScene()` (e.g. after a fade-out), and `MinimumDisplayDuration` to keep a fast
load from flashing the screen for one frame.

Requests are **queued, never dropped**: a load/unload issued while another operation is in flight joins a
FIFO queue drained serially — so a graph that chains several scene operations in one pass (two additive
zone loads back-to-back, a load followed by an unload…) is reliable. `IsLoading` stays true until the queue
drains; `PendingCount` exposes the backlog.

Enable **`PauseDriverWhileLoading`** to freeze the flow's time behind the loading screen: the target driver
(`SignalDriver`, else `GraphFlowDriver.Active`) is `Paused` while the queue is busy — a parked timed wait
holds instead of ticking down — and resumed when it drains. Signals still resume awaits during the pause
(only the time pump stops), and a driver you paused yourself is left untouched.

### Synchronising the flow with a load — completion signals

`LoadSceneAction` is fire-and-forget: with an async loader the flow keeps running while the scene loads.
To make the flow **wait**, set the loader's completion signals — no manual event wiring:

```csharp
loader.LoadCompletedSignal   = sceneReadySignal;    // a SignalDef asset
loader.UnloadCompletedSignal = sceneGoneSignal;     // optional
loader.SignalDriver          = driver;              // omit to target GraphFlowDriver.Active
```

Each completed load/unload is raised as that signal into the driver (scene name as string payload), through
the same resume-and-drain path as `GraphFlowDriver.RaiseSignal`. Authoring pattern: put an **await-signal
node right after the node carrying the load/unload action** — the flow parks there and resumes exactly when
the operation lands:

```
… → [enter: LoadScene "Zone_Cellar" (Additive)] → (await sceneReadySignal) → …
```

**A failed load/unload never raises its completion signal** (bad name, not in Build Settings, unloading the
last scene…) — a node awaiting *only* that signal parks **forever**, with no timeout and no error signal of
its own. Set `LoadFailedSignal`/`UnloadFailedSignal` too, and await **either**:

```csharp
loader.LoadCompletedSignal = sceneReadySignal;
loader.LoadFailedSignal    = sceneLoadFailedSignal;
```

```
… → [enter: LoadScene "Zone_Cellar" (Additive)] → (await sceneReadySignal OR sceneLoadFailedSignal) → …
```

graphcore's await-signal already resolves on **any one of several names** (`AwaitSignalNamesExtra` —
logical OR): add the failure signal as a second entry on the same node, and a failure resumes the flow
instead of stalling it. The failure signal's string payload is `"{sceneName}: {reason}"` — e.g.
`"Zone_Cellar: Scene 'Zone_Cellar' cannot be loaded (not in Build Settings / Addressables)."` — naming both
what failed and why in one glance, in addition to the `[GraphGameFlow]` error already logged. The plain C#
events `SceneLoadFailed`/`SceneUnloadFailed` (scene name, then the reason) are also available for a
loading-screen UI that wants to show the error without touching the graph at all.

One call configures all of this on the awaiting node — `AwaitSignalName`, the failure signal as an
`AwaitSignalNamesExtra` entry, and `ResumeIfSignalAlreadyRaised` — instead of three separate settings to
remember:

```csharp
SceneAwaitSetup.ConfigureLoadAwait(gateNode, sceneReadySignal, sceneLoadFailedSignal);
```

**Why `ResumeIfSignalAlreadyRaised`, if the signal is delayed by a frame anyway?** An instant failure (bad
name, not in Build Settings) can resolve within the SAME synchronous call as `LoadSceneAction.Execute()` —
before an awaiting node placed right after it has even parked. The loader defers its failure signal by one
frame precisely so the runner's own (equally synchronous) auto-advance chain has time to reach and park that
node first — covering the common case with no extra configuration. `ResumeIfSignalAlreadyRaised` remains a
useful backup only for a manually-advanced flow that might take longer than one frame to reach the awaiting
node; `SceneAwaitSetup` turns it on by default so you get that safety margin without thinking about it.

**A load/unload that never resolves at all** (a genuinely hung request — no success, no failure, ever) is a
different failure shape signals can't help with, since nothing ever fires. Set
`StuckOperationWarningAfter` (default 15s; 0 disables it) to log a loud `[GraphGameFlow]` warning — and raise
`OperationTakingTooLong` (scene name, elapsed real seconds) — if a single operation has been in flight
unusually long. Purely diagnostic: it never cancels or alters the flow, it only makes a hang loud instead of
silent. Deliberately scoped to the LOADER's own in-flight duration rather than to how long a node has been
parked on a signal in general — the latter is routinely minutes for a perfectly ordinary "await player
input" node, so a driver-wide timeout would false-positive on the ecosystem's most common await-signal use.

### Multiple root graphs — `IGraphCatalog` (since 0.17.0)

A project with more than one independently-loadable root graph (e.g. one per chapter) needs a way to turn
a saved snapshot back into the ROOT `BaseGraph` asset it was captured under — `Restore`/`Boot(snapshot)` need
that asset handed to them directly. The key is `GraphRunSnapshot.RootGraphId` (graphsave 0.11.0): sub-graphs
are reached through the root's own sub-graph nodes, so **only root graphs need to be resolvable**.
`GameFlowContext.GraphCatalog` is that seam:

```csharp
context.GraphCatalog = new DirectGraphCatalog();          // zero-dependency default
((DirectGraphCatalog)context.GraphCatalog).Register(chapterGraph.GraphId, chapterGraph);

context.GraphCatalog.Resolve(snapshot.RootGraphId,
    onResolved: root => snapshot.Restore(runner, root, context),
    onFailed:   reason => Debug.LogError(reason));
```

`DirectGraphCatalog` works with zero asynchronous asset-loading technology installed. With Addressables,
swap in `AddressablesGraphCatalog` (from `com.faolline.graphgameflow.addressables`) instead — same seam,
resolved via an Addressable key instead of an in-memory map.

**Releasing** (since 0.19.0) — once a resolved graph is no longer used, release it through the same seam,
whatever the catalog behind it:

```csharp
context.GraphCatalog.Release(snapshot.RootGraphId);
```

`Release` frees everything the catalog holds for that key — every successful `Resolve` made with it, so
resolving the same key twice still takes a single release. It is scoped to the key, not to the caller: if two
places resolve the same key through the shared `GameFlowContext.GraphCatalog`, one release frees it for both,
so keep each key's lifetime in one place. It is a no-op for `DirectGraphCatalog` (nothing is loaded; the
registration stays), and never stops the key from resolving again later.

**Preloading the next chapter** — `GameFlowContext.PendingNextGraph`: an early-preload action (e.g. the
Addressables adapter's `PreloadNextChapterAction`) sets this once its target graph resolves, ahead of the
current chapter actually ending. The host reads it after `OnEnded` and reboots the driver straight onto the
already-loaded graph, with no additional wait:

```csharp
_flow.OnEnded += reason =>
{
    var next = _flow.Context.PendingNextGraph;
    if (next != null) { _flow.Graph = next; _flow.Boot(); }
};
```

`null` until a preload completes; a project that never triggers one never touches it.

### Graph Key Registry — `Faolline ▸ Graph ▸ Graph Key Registry` (Editor, since 0.17.0)

Mirrors the scene-name "Mark as …" tooling: lists every `BaseGraph` asset in the project with its
`GraphId`, and, per registered `IGraphKeySourceProvider` (e.g. `AddressablesGraphKeyProvider`), whether it's
promoted to that source's keys — with a button to promote it. Empty/inert until an adapter registers a
provider.

Registering a key here says nothing about *why* — save/restore addressing, soft preloading, or something
else entirely are all legitimate reasons, and a graph can be both promoted to a key AND still legitimately
composed via `SubGraphNodeData` elsewhere. There is deliberately no validator warning presuming otherwise
(an earlier draft of this feature had one; it was removed for presuming intent it had no way to know).

---

## Authoring in the editor

You don't have to build graphs in code. The package ships a visual editor mirroring the StarterGraph editor.

- **Create a graph**: Assets ▸ Create ▸ **GraphGameFlow ▸ Game Flow Graph**.
- **Open it**: double-click the asset → a tab of the **Graph Editor** window (`Window ▸ Faolline ▸ Graph Editor`); a
  SubGraph node's double-click descends into the target in the same tab. Right-click the canvas to **Add Start /
  Statement / Choice / SubGraph / End Node**; drag ports to connect. The first Start becomes the entry node.
  **Save** (Ctrl+S); **Validate** checks the structure.
- **Configure a node** in the inspector: **Node Properties** (title, checkpoint, entry conditions, and the
  **On Enter / On Exit Actions** lists — drop a **Load Scene** action here), and a **Flow** foldout for the
  **await-signal name** and **wait duration**.
- **Create a Load Scene action**: Assets ▸ Create ▸ **GraphGameFlow ▸ Actions ▸ Load Scene**, then drop it
  into a node's action list. Scene change is always an action, never a node type. On the action's inspector
  you **pick the scene from a dropdown of the project's scenes** (no typing); a hint explains **Single**
  (replaces the current scene) vs **Additive** (loads on top). A scene must be in **Build Settings** to load
  at runtime — the inspector warns when it isn't and offers a one-click **Add to Build Settings**. With
  `com.faolline.graphgameflow.addressables` installed, a "Build Settings / Addressable" toolbar switches the
  dropdown to registered Addressable scene addresses instead (see that package's README).
- **Sample**: `GameFlowSampleBuilder.CreateSample()`, called from an editor script (there is no menu), generates
  the flow `start → load A → await "advance" → load B → end` under `Assets/GraphGameFlowSamples`. Assign it to a
  `GraphFlowDriver` and Play.

> **The sample is a logic demo.** Its two Load Scene actions point at placeholder scenes named `A` / `B`,
> which are not in your project. When you Play, the flow runs correctly (it loads-attempts A, parks on the
> await, and on `RaiseSignal("advance")` loads-attempts B) but the scene loader logs a *graceful*
> `[GraphGameFlow]` error and skips the missing scenes — by design, it never crashes the flow. To see real
> scene transitions, select each Load Scene sub-asset and pick one of **your** scenes from the dropdown (and
> add it to Build Settings if prompted).

Running a flow is the `GraphFlowDriver` in Play; there is no in-editor runner in this version.

### Dry Run (outside Play)

**▶ Run** plays the flow in the editor without loading any scene: loads and unloads are simulated
(`DryRunSceneLoader`) and the loaded scenes are listed under the step. The flow advances by itself up to a choice, a
wait or the end; raise the awaited signal from the Context tab, Continue skips a timed wait. It checks the flow's
logic, not what lives in the scenes.

## The reference scene-flow

```
start → [enter: LoadScene "A"] → (await "advance") → [enter: LoadScene "B"] → end
```

Play loads A; the flow parks on the await-signal node; scene code calls `_flow.RaiseSignal("advance")` and
the flow resumes and loads B — all over one shared `GameFlowContext`.

---

## Testing the bridge

- **EditMode** (fast, deterministic): inject a recording `ISceneLoader`, then call `Boot()`, `Tick(dt)`,
  `RaiseSignal(...)`, `Advance()` directly and assert recorded loads + event order. The whole A→await→B logic
  is covered here without entering Play.
- **PlayMode**: proves the real Unity lifecycle — `Start`→`Boot`, `Update`→`Tick` over real frames — drives
  the bridge end to end. The literal `SceneManager.LoadScene` call is Unity's own API (in `UnitySceneLoader`).

---

## Additional driver features

- **`Boot(GraphRunSnapshot)`**: restore a saved flow by booting from a `com.faolline.graphsave` snapshot,
  resuming execution at the persisted node and context state. A snapshot captured from the runner
  (`GraphRunSnapshot.Capture(driver.Runner, driver.Context)`, e.g. in `OnNodeEntered` on checkpoints and Start
  nodes) carries the whole stack (since 0.20.0): set `Graph` to its ROOT (`snapshot.RootGraphId`) and a save
  taken inside a sub-graph resumes there, then returns into the enclosing graphs when it ends. A snapshot that
  does not match `Graph` logs a `[GraphGameFlow]` error and the driver stays inert with the supplied context
  untouched — check first with `snapshot.TryValidate(driver.Graph, out var error)` to handle it yourself
  (`Boot` is deferred when called from a driver event, so it cannot return the outcome).
- **`UseUnscaledTime`**: when enabled, the driver feeds `Time.unscaledDeltaTime` instead of
  `Time.deltaTime`, so timed waits run independently of `Time.timeScale` (useful during pause menus).

---

## ContextTrigger — scene-to-graph bridge

A `ContextTrigger` component executes a list of graphcore `BaseAction`s (and optionally raises a signal)
against a `GraphFlowDriver`'s context — the scene-side counterpart to `LoadSceneAction`, for driving the
flow from colliders, buttons, or any other scene callback.

```csharp
// TriggerMode.OnTriggerEnter, tag-filtered, guarded by a BaseCondition, runs its actions once:
var trigger = doorTrigger.GetComponent<ContextTrigger>();
trigger.ResetTrigger();   // allow it to fire again
```

- **`TriggerMode`**: `Manual` (call `Fire()` yourself, e.g. from a UI button), `OnTriggerEnter`,
  `OnTriggerExit`, or `OnCollisionEnter` — the matching Unity physics callback calls `Fire()` automatically.
  An optional tag filter (`[TagSelector]`) restricts which collider/collision triggers it.
- **Guard**: an optional `BaseCondition` evaluated against the target context before anything fires — a
  `Fire()` call is a no-op while it returns false (e.g. "player has key").
- **Actions**: `Fire()` runs every configured `BaseAction` against the context, same as a node's
  On Enter/Exit list — it executes arbitrary actions, not a fixed "set context value" behaviour.
- **GameObjects to activate/deactivate**: two lists toggled via `SetActive` when the trigger fires (e.g.
  reveal a puzzle prefab, hide the interactable prompt).
- **Signal**: an optional `SignalDef` raised on the context after the actions run — the same seam
  `RaiseSignal` resumes an await-signal node through.
- **Fire-once** (default on): after the first successful `Fire()`, further calls are ignored until
  `ResetTrigger()` clears `HasFired`.
- **Target driver**: an explicit `GraphFlowDriver` reference, or — when left unset — `GraphFlowDriver.Active`
  (the persistent driver, else the first scene driver awake). A missing driver (or one with no `Context`) logs a `[GraphGameFlow]` warning
  and `Fire()` is a no-op.

---

## Constraints

- graphcore and graphstandard are **never modified** — gameflow is additive, depending only on graphcore.
- Unity-specific concerns are **confined to this package** (`MonoBehaviour`, `SceneManager`, the frame tick).
- `[GraphGameFlow]` log prefix on misuse; one class per file; XML docs; C# `Action<T>` (no `UnityEvent`).

## Changelog

See [CHANGELOG.md](CHANGELOG.md).
