# Changelog

All notable changes to **com.faolline.graphdialoguesystem** are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Changed — BREAKING
- The package is `com.faolline.graph.dialogue` (was `com.faolline.graphdialoguesystem`), its assemblies follow, and the
  namespace `Faolline.GraphDialogue` is now `Faolline.Graph.Dialogue`. Dialogues made in v1 open as before.
- Accessibility audit findings of this package that were set aside in v1 are reported again: set them aside once more.

## [0.41.0]

### Added
- The dialogue views and both histories honour `ReadingSettings.HighContrast`: white on black, speaker names
  included. The audit judges the contrast of speaker colours and disabled choices.
  Needs `com.faolline.accessibility` 0.12.0.

### Changed
- The UI Toolkit sample gives its choices their own colours, and keeps disabled ones readable. Copies already
  imported keep their styles.

## [0.40.0]

### Added
- The accessibility audit measures the choices and history entries the UI Toolkit views create during play.
  Needs `com.faolline.accessibility` 0.11.0.

### Changed
- The UI Toolkit sample's texts are at least 26 px at 1080p. Copies already imported keep their sizes.

## [0.39.0]

### Added
- Dialogue voices follow the player's speech volume (a `VolumedSource` is added to the voice source unless it has
  one). Views skip avatar transitions when the player turned background movement off. Needs
  `com.faolline.accessibility` 0.10.0.

## [0.38.0]

### Added
- **Recording script for voice actors** (`Faolline > Dialogue > Recording Script`, or **Export…** in the *Voices* list):
  a spreadsheet of the lines of one dialogue or of the whole project, in one language, and a printable script per
  character, optionally limited to what is left to record. Each line comes with the file name expected for its
  recording.

## [0.37.0]

### Added
- `DialogueControls` honours the player's delay between presses: a double press advances one line. Needs
  `com.faolline.accessibility` 0.9.0.

## [0.36.0]

### Added
- The editor windows and inspectors in French (Preferences > Faolline). Needs `com.faolline.graphlogging` 0.5.0 and `com.faolline.accessibility` 0.7.0.

## [0.35.0]

### Added
- The accessibility audit lists voiced lines without text, does not ask captions for recorded lines, nor report the
  texts the dialogue views size. Needs `com.faolline.accessibility` 0.6.0.

## [0.34.0]

### Added
- The audio of the voices a dialogue played is unloaded once it is over, unless another running dialogue uses them.
  On by default: `releaseVoicesAtEnd` on `DialogueDriver`, `ReleaseVoices` on `DialoguePlaybackController`.
- The *Voices* list warns when localized sounds are loaded at launch (`com.faolline.graphlocalization` 0.15.0).

## [0.33.0]

### Changed — BREAKING
- The minimum Unity version is now 6000.7 (Unity 6.7). Earlier versions are no longer tested.

## [0.32.1]

### Fixed
- `ReadingSettings.Suspended` also stops the line on screen: its text no longer keeps revealing behind a pause
  screen and its voice is paused, then both go on from where they were.

## [0.32.0]

### Added — accessibility
- The keys that pick choices 1 to 9 are actions of `DialogueControls` (`ChoiceActions`), so that they can be
  reassigned, with `AccessibleInput` of `com.faolline.accessibility` 0.3.0 or your own screen.

## [0.31.0]

### Changed — BREAKING
The reading settings moved to the new package **`com.faolline.accessibility`** (≥ 0.1.0), which you now have to
install. No alias is kept. Saved settings restore unchanged.

| Removed | Replacement |
|---|---|
| assembly `com.faolline.graphdialoguesystem.Reading` | `com.faolline.accessibility.Runtime` |
| namespace `Faolline.GraphDialogue.Reading` | `Faolline.Accessibility` |
| `DialogueReadingSettings` | `ReadingSettings` |
| `ChoiceTimeMultiplier` | `TimeLimitMultiplier` |
| `NoChoiceTimeLimit` | `NoTimeLimit` |
| `TimersSuspended` | `Suspended` |

`ReadingSettingsData` and `AutoAdvanceMode` keep their names, in the new namespace.

## [0.30.0]

### Added — accessibility
- Reading settings `TextScale` (0.75–2) and `BackgroundOpacity`, applied by both views and backlogs; a view of your
  own overrides `ApplyReadingSettings` and calls `OnStepShown`.
- **Replay** of the current line's voice: `ReplayVoice()` on the driver and controller, `R` / gamepad north on
  `DialogueControls`.
- **UIToolkitDialogueBacklog**, the line history for UI Toolkit.
- `HasChoiceTimeLimit`, `ChoiceTimeTotal`, `ChoiceTimeRemaining`, for a timer drawn by the game.

### Changed
- While `TimersSuspended` is set, choices can no longer be focused or selected, and the driver ignores Space and 1–9.
  Games no longer need to disable the dialogue themselves.

### Fixed
- A line shown in the frame its view appeared is no longer erased by the view's `Start`.

## [0.29.0]

### Added — accessibility
- **DialogueControls**: advance by keyboard, gamepad, click or touch with replaceable inputs, and focus on the choices
  for keyboard and gamepad. Nothing changes without the component.
- **DialogueReadingSettings** (new assembly `com.faolline.graphdialoguesystem.Reading`): text speed or instant text,
  auto-advance, delay with extra time per character, choice time limit lengthened or removed, timers suspended.
- `IDialogueInteractiveView`, implemented by both views; a focus style in the UI Toolkit sample.

### Fixed
- Auto-advance no longer cuts a voice longer than its delay.

## [0.28.0]

Requires graphcore ≥ 0.49.0 and graphlocalization ≥ 0.13.0.

### Added — texts and voices in the dialogue editor (Unity's localization)
- **Texts & Voices** section on a selected line: text, voice, listening, take state and recording note, one language at a
  time, with what each language lacks. Written straight to the localization tables, with Undo.
- **♪ Voices** (toolbar): the dialogue's lines in a list below the graph, with the same fields, filters and a counter.
- **▶ Run** plays each line's voice; a menu picks the language of the voices, or turns them off.
- Voices can be in another language than the texts, in game too: `LocalizationContext.Current.VoiceLocale`.

### Changed
- On a line, the *Text* and *Audio* boxes of *Localized Assets* and the *Title* field are replaced by the new section
  (*Voiced* is the former *Audio*). Other nodes are unchanged. Without Unity tables, *Title* stays.

### Fixed
- `DialogueDriver` with *Auto Start* on no longer restarts a dialogue started from code in the frame it is created: its
  first line was shown, and its voice played, twice.
- Unity no longer logs "A meta data file (.meta) exists but its folder can't be found" when the package is imported.

## [0.27.2]

### Removed
- The empty assembly `com.faolline.graphdialoguesystem.Localization.Unity`. It contained no script, and Unity logged
  "will not be compiled, because it has no scripts associated with it" in projects with com.unity.localization.

## [0.27.1]

### Fixed
- **`com.unity.ugui` is now a declared dependency** (≥ 2.0.0, which carries TextMeshPro). The UI assembly
  (`CanvasDialogueView`, `CanvasDialogueBacklog`) uses uGUI and TMP: a project without uGUI did not compile.

### Changed
- The README and code comments no longer point at a *Generate Sample Dialogue* menu, removed earlier:
  `DialogueSampleBuilder.GenerateSample()` is called from an editor script.

## [0.27.0]

### Removed — edge conditions (graphcore 0.48.0)
- The inspector's *Edge ▸ Condition* section (selecting a link), `DialogueNodeInspectorView.BindEdge` and
  `DialogueGraphView.OnEdgeSelected`. Branch through a router Choice.

### Added — Run panel
- **▶ Run** plays the dialogue in graphcore's Run panel: lines with their speaker, choices as buttons, history, Back,
  Checkpoint, and the Context tab (variables, signals, start values). The canvas follows the run. The toolbar keeps
  only Run.
- `DialoguePlayer.ShowInEditor`, `CanGoBack`, `CanGoBackToCheckpoint`, `HistoryNodes`, `CurrentNode`,
  `RefreshCurrentStep()`.

### Changed
- A Choice marked *Router* in graphcore is auto-resolved like a choice of plain condition branches.

### Changed — logs (requires graphlogging ≥ 0.3.0)
- Categories are `GraphDialogue.Runtime` / `GraphDialogue.Editor` and messages no longer write the `[GraphDialogue]` tag by hand
  (graphlogging adds it). Info messages are now off by default (**Faolline ▸ Diagnostics ▸ Log Settings**).
- The Run session reports in the toolbar's status line instead of the console. Reaching the drain cap is an error;
  "stopping previous dialogue" is Info; overlapping router branches warn once.
- The generated sample carries its instructions as a sticky note.

Requires graphcore ≥ 0.48.0.

## [0.26.0]

### Changed
- The dialogue line node has its own canvas identity (teal header, speech-bubble icon, *LINE* tag) registered in
  graphcore's `NodeTypeStyleRegistry` (`DialogueNodeColors.Register()`). The old colour-only registrations of Start,
  Line, Choice, SubGraph and End in `NodeTypeColorRegistry` are gone: they overrode graphcore's palette.
- The line's body shows who speaks (a coloured initial, stable per speaker key, + the key), the expression when it is
  not *neutral*, and the full text when it is too long for the header (`DialogueLineNodeView.Initial`,
  `SpeakerColor`), then graphcore's rows. The SubGraph node's target label moved to graphcore's body.
- Requires graphcore ≥ 0.47.0.

## [0.25.0]

### Changed — BREAKING: the editor is a panel of the unified Graph Editor window
- `DialogueGraphEditorWindow` (an `EditorWindow`) is now **`DialogueGraphEditorPanel`**, a `GraphEditorPanel` registered with
  `GraphEditorWindowRegistry.RegisterPanel`: a dialogue opens in a tab of the single **Graph Editor** window
  (**Window ▸ Faolline ▸ Graph Editor**, or double-click the asset) — same toolbar, inspector and Run / Choose / Continue / GoBack session (one per tab).
- Removed: the window class, its static `Open(...)`, its `[OnOpenAsset]` handler and the menu
  **Faolline ▸ Open Dialogue Graph Editor**. The test hooks `LoadGraphForTest` / `LoadedGraphForTest` are replaced by the panel's public
  `LoadGraph` / `LoadedGraph`.
- A SubGraph node's double-click (or right-click › Open) descends into the target in the same tab, behind a
  breadcrumb — it now goes through `BaseNodeView` (the old `MouseDownEvent` double-click never fired on a GraphView
  node). Requires graphcore ≥ 0.46.0.

## [0.24.0]

### Added
- **Title Fallback** on **`DialogueDriver`** (serialized, `TitleFallback` in code) and on the GameFlow bridge
  sample's **`FlowDialogueBridge`** — **on by default**, as `PlayDialogueAction` and `DialogueBus` already were: a
  line or choice whose localization key is missing shows the Title authored in the graph instead of `#key`. Audit
  still reports the key, Strict still throws. Existing scenes pick up the default (visible only when a key is
  missing).
- **`DialogueNodeHandle.Await(SignalDef)`** — the dialogue builder awaits a `SignalDef` in the node's asset slot.
  Requires graphcore ≥ 0.45.0.

### Removed
- `DialogueDriver`'s serialized `locale` field: it was never read (text resolves through `LocalizationContext`).
  Scenes still carrying a value ignore it.

## [0.23.0]

### Changed — Unity 6000.6 support; minimum Unity raised to 6000.3
- Unity 6000.6 turns `EditorUtility.InstanceIDToObject(int)` into a compile error (CS0619). `DialogueGraphEditorWindow` now
  opens a double-clicked asset through the `OnOpenAsset(EntityId, int)` overload and
  `EditorUtility.EntityIdToObject`, available from Unity 6000.3 — `package.json` `unity` raised from 6000.0 to
  6000.3.
- `DialogueGraphView` reads the context-menu position with `contentViewContainer.WorldToLocal(evt.mousePosition)`
  instead of the obsolete `VisualElement.transform.matrix`.
- Verified on Unity 6000.3.20f1 and 6000.6.11f1.

## [0.22.0]

### Added
- **Graph-text write-back** for the new graphlocalization check: `DialogueGraphLocalizationAdapter` copies a table
  text back into the line's `Title`, the choice option's `Title` or the speaker's `Display Name Fallback`
  (*Faolline ▸ Localization ▸ Update Graph Texts From Tables*, or `GraphTextSync.Apply`). Speakers are matched by
  name key **and** table, so a speaker filed elsewhere is left alone.

### Changed
- **README: the table is the reference.** The node/choice `Title` was described as "the source text the table is
  derived from", which read as "edit the text in the node". It is only the seed copied into the table on the key's
  first build; the build never overwrites a filled cell and the game shows the table text. New section *The table is
  the reference*, Quick start and `titleFallback` wording fixed.
- Floor `com.faolline.graphlocalization` → 0.11.0 (`ApplyGraphText` / `ApplyGlobalText` hooks).

## [0.21.0]

### Added
- **`DialogueOptionHandle.Id(string)`** — a choice option built in code can now carry a stable id instead of the
  fresh GUID `.Option(label)` assigns. The id is the option's localization key (`choice_{id}`) and its edge port, so
  set it before `.To(...)`. Lets an external authoring tool know a choice's key ahead of generation (graphimport
  0.7.0 uses it), the same way `.Id(...)` on a node already did for line keys.

## [0.20.1]

### Documentation
- **`DialoguePlayer.SaveState`/`RestoreFrom` and `DialogueSessionState` are single-level, now stated.** The state
  keeps only the current node and re-enters it in the player's own graph, so a state saved inside a sub-dialogue
  cannot be restored. graphsave 0.11.0 restores whole sub-graph stacks for game flows through graphcore 0.44.0's
  `BaseRunner.GetExecutionPath`/`StartFromPath`; the dialogue player may adopt that later. No code change.

## [0.20.0]

### Added
- **`Speaker.LocalizationGroup`**. Optional; a speaker's display name is built into
  `GraphDialogue_Speakers_{group}` instead of the default `GraphDialogue_Speakers` table, so speaker names can be
  packaged per chapter (e.g. one Addressables group each). Existing speakers need no change (empty = default table).
  In the Speaker inspector (*Localization ▸ Localization Group*) it is a **dropdown** of the groups already used by
  the project's speakers, plus *(None)* and *New group…* (typed once, inline) — no free-text field, so a typo cannot
  create a stray table; the derived table is shown read-only. The inspector now supports **multi-object editing**
  (select a whole cast, pick its group once); the expressions list still needs a single speaker.
  `SpeakerGroupCatalog` (Editor) backs the dropdown.
- **`DialogueLocalizationKeys`**: `LibName`, `SpeakerTableGroup`, `ForSpeakerTable`, `ForSpeakerGroupTable`,
  `ForGraphTable` — the table
  each key lives in, derived with the same rule as the build.
- **`DialoguePresenter` owner-graph overloads** — `Resolve` / `ResolveLine` / `ResolveChoice(..., BaseGraph ownerGraph)`
  look line texts, choice labels and voice clips up in the owning graph's table only (with a table-aware backend such
  as Unity Localization). The existing two-argument overloads are unchanged. Hosts embedding a dialogue should pass
  their runner's `CurrentGraph` (the `GameFlowDialogueBridge` sample now does).

### Changed
- **`DialoguePlayer` looks every text up in its own table** — the runner's `CurrentGraph`, i.e. the sub-dialogue's
  table while one runs — and **speaker names in their group's table**. With the Unity Localization backend this stops
  the first lookup from loading every table of the project; with the CSV backend (or a custom provider) nothing
  changes.
- **Speaker name keys are filed per group** by the localization adapter; two speakers sharing a `SpeakerId` with
  different groups is now reported as an error naming both assets (the first, by asset path, keeps the key).
- Floor: `com.faolline.graphlocalization` → `0.10.0`.

## [0.19.1]

### Fixed
- **`DialogueNodeInspectorView.BindEdge` now documents what the edge Condition field actually does.**
  Dialogue nodes have a single outgoing edge, so a failing edge condition blocks the run (`OnStuck`) the
  same way an `EntryCondition` on the target node would — it never redirects to an alternate node. The
  inspector previously exposed the field with no indication of this, implying real branching. Added a
  tooltip and an inline note; no behavior change.

## [0.19.0]

### Changed
- **Migrated to the shared `com.faolline.graphlogging` facade.** Playback (`DialogueBus`,
  `DialoguePlayer`, `DialoguePresenter`, `DialogueSessionState`, `PlayDialogueAction`) and the UI layer
  (`DialogueDriver`, `CanvasDialogueView`, `UIToolkitDialogueView`, `DialoguePlaybackController`) now log
  through `Logging.*` under `GraphDialogue`, toggleable from `Faolline ▸ Diagnostics ▸ Log Settings`.
  New dependency: `com.faolline.graphlogging` (0.1.1).

## [0.17.2]

### Fixed
- **Bumped the `com.faolline.graphcore` floor to `0.41.0`.** Stale at `0.38.0` since the 047-graph-soft-links
  merge (`GraphValidatorExtensionRegistry`, GraphLink soft reference).

## [0.17.1]

### Fixed
- **Bumped the `com.faolline.graphlocalization` floor to `0.7.0`.** Stale at `0.6.0`. Found during an
  ecosystem-wide version-drift sweep. No code change here.

## [0.17.0]

### Changed
- Bumped `com.faolline.graphcore` floor to `0.35.0` (the identity-vocabulary rename: `SignalName`→`SignalDef`,
  `ParameterName`→`VariableDef`, `GetAllParameters`→`GetAllVariables`, etc.). No dialogue-specific behaviour
  change — internal references (`PlayDialogueAction`, `DialogueTextInterpolator`, `DialogueSessionState`, the
  node inspector) updated to the renamed graphcore types/API.

## [0.16.0]

### Changed
- Bumped `com.faolline.graphcore` floor to `0.34.0` (the parameter→variable identity re-base, spec `033`).
  No dialogue-specific behaviour change — this package references graphcore's stock actions/conditions
  directly rather than shipping its own, so nothing here needed migrating.

## [0.15.0]

### Added
- **Views clear themselves on scene start.** `DialogueViewBase` gains a `protected virtual Start()` calling
  `HideAll()`, so the authoring placeholders ("Speaker" / "Line goes here.") left in the UXML/prefab are
  never visible before the first real line. Subclasses that define their own `Start` should call
  `base.Start()`. (Consumer dogfood finding.)

### Fixed (samples)
- **`DialogueView.uxml` now references its own stylesheet** (`<Style src="DialogueView.uss"/>`) — no more
  consumer-side glue to attach the USS.
- **`FlowDialogueBridge` lazy-binds its driver.** Binding only at `Awake` failed permanently when the game
  scene was played directly (no persistent `GraphFlowDriver.Active` yet) and was fragile to Awake order
  even mono-scene. The bridge now retries each frame until a driver exists and warns once after 1s.
  (Consumer dogfood finding.)

### Changed
- **Editor assembly is now `autoReferenced`** (consumer editor scripts without an asmdef can reach it).

## [0.14.0]

### Added
- **`DialoguePlayer.DetachEditorProbe()`** — unregisters the player's editor live-cursor probe (see graphcore
  0.27.0). `DialogueBus` (on stop/end) and the UI `DialogueDriver` (on teardown/restart) now call it, so a
  finished or force-stopped dialogue no longer shadows the next run of the same graph in the graph editor.

### Fixed
- **`DialogueBus` statics reset on Play.** With Enter Play Mode Options (domain reload disabled), the bus kept
  the previous session's active player and every static event subscriber (destroyed scene objects) alive into
  the next session. A `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` reset (editor-only) clears them.
- Corrected an unresolvable `<see cref>` to gameflow's `GraphFlowDriver` in `DialoguePlayer` docs (the
  assembly does not reference graphgameflow).

### Changed
- **Dependency floor `com.faolline.graphcore` `0.20.0` → `0.27.0`** (uses `BaseRunner.DetachEditorProbe`).

## [0.13.0]

### Changed
- **`DialogueGraph` carries localization flags inline** (implements `ILocalizedGraph` with a serialized
  `GraphLocalizationFlags` field, alongside its speaker list), replacing the removed per-graph
  `GraphLocalizationData` companion asset. The dialogue localization adapter reads the graph's inline flags.
  Requires graphlocalization ≥ 0.6.0. Re-set per-node asset flags in the graph inspector if you used them.

## [0.12.1]

### Fixed
- **GameFlowDialogueBridge sample: usable with a persistent cross-scene driver.** `FlowDialogueBridge`
  now falls back to `GraphFlowDriver.Active` when no driver is assigned (a boot-scene driver with
  *Persist Across Scenes* cannot be referenced from another scene's inspector), and exposes a public
  `Advance()` passthrough so a "Continue" button can advance lines without reaching into the private
  playback controller. Both were required in every real consumer wiring (tavern-demo dogfood, finding 4).

## [0.12.0]

### Fixed
- **Router choice nodes are auto-resolved, not shown as player prompts.** `DialoguePresenter.ResolveChoice`
  rendered EVERY `ChoiceNodeData` as buttons, so a condition-branching router (authored with plain
  `BaseChoice` options rather than the player-facing `DialogueChoice`) leaked to the UI as `#choice_<id>`
  buttons. `DialoguePlayer.Drain` now detects a router and auto-takes the first branch whose condition passes
  (a dead router — no branch passes — becomes stuck with a diagnostic), only pausing on real player choices.

### Added
- **`DialoguePresenter.IsRouter(ChoiceNodeData)`** — classifies a choice node as a router (has options and
  none is a `DialogueChoice`) vs a player prompt.
- **`DialoguePresenter.ResolveRouterBranchId(node, context)`** — the first router branch whose condition
  passes (or null); warns when more than one passes at once (ambiguous sibling conditions). A driver resumes
  with `ChooseById(id)`, which requires `NodeReady` — route on OnNodeCompleted, not OnNodeEntered.
- **`GameFlowDialogueBridge` sample** routes flow-embedded routers on `OnNodeCompleted` instead of drawing
  them, mirroring the standalone player.

## [0.11.0]

### Added
- **`IDialoguePlaybackSource`** — the runner-agnostic contract `DialoguePlayer` emits `LineStep`/
  `ChoiceStep`/`EndStep`/stuck events through (`DialoguePlayer` now implements it directly). Lets any
  step source (not just `DialoguePlayer`) drive the same UI-facing playback behaviour.
- **`DialoguePlaybackController`** (UI) — the typewriter-skip-on-advance, auto-advance timer, choice
  timeout, voice playback, and line-history logic extracted from `DialogueDriver` into a source-agnostic
  helper, so it can be reused by a flow-embedded dialogue without duplicating it.
- **`GameFlow Dialogue Bridge` sample** — `GraphFlowDialogueSource` + `FlowDialogueBridge` (importable via
  Package Manager ▸ this package ▸ Samples) reuse the standalone `DialogueDriver`'s view/playback behaviour
  for a dialogue embedded in a `com.faolline.graphgameflow` flow (SubGraph node), instead of hand-wiring
  `DialoguePresenter` from scratch. Ships as a sample (source you import), not a package dependency —
  `graphdialoguesystem` and `graphgameflow` still don't depend on each other.

### Changed
- **`DialogueDriver` refactored internally** to delegate to `DialoguePlaybackController`. Public API and
  behavior are unchanged; existing tests stay green.

## [0.10.0]

### Changed
- **`DialoguePlayer` and `DialogueBus` accept any `BaseContext`** (not just `DialogueContext`). A
  `GameFlowContext` or any host context is now used directly — no more silent fork to an empty
  `DialogueContext`. Interpolation `{var}`, conditions, and writes flow through the shared context.
  `DialogueContext` remains available as a typed convenience subclass but is no longer required.
- **Warning at drain ceiling.** When the pass-through drain loop hits `MaxDrainSteps` (1000), a
  `[GraphDialogue]` warning is logged instead of exiting silently — helps diagnose runaway chains or
  undetected cycles.

## [0.9.0]

### Added
- **`PlayDialogueAction`** — a graphcore `BaseAction` that launches a dialogue from a gameflow/quest node. The
  host's runner stays parked while the dialogue plays; on end, context state written by the dialogue is visible
  to the host. Requires graphcore 0.20.0.
- **`DialoguePlayer` signal and time support.** The player now forwards `RaiseSignal` and `Tick(dt)` to its
  internal runner, so dialogue nodes can await signals and use timed waits.
- **Edge condition fluent helpers** on `DialogueGraphBuilder` — `.When(condition)` on an edge, parity with
  graphstandard's builder.
- **Dialogue handle parity** with graphstandard (same `IGraphHandle` surface for host interop).

### Changed
- **Ecosystem-wide documentation pass** — tooltips, headers, `[HelpURL]` on key types, README updates.

## [0.8.0]

### Added
- **Auto-wire localization from `LocalizationContext`.** When a `LocalizationContext` is present the dialogue
  system automatically resolves its localization provider — no manual wiring needed.
- **`OutcomeLabel` on dialogue End nodes.** Inherits graphcore's semantic outcome label; the host can branch on
  how the dialogue ended.
- **Per-node `LocalizedAssetFlags` support.** Dialogue nodes respect the per-node flags for asset table filtering
  (Text, Audio, etc.), following graphcore 0.19.0.
- **Double-click SubGraph/SubDialogue nodes** to open the target dialogue in the Dialogue editor.

### Changed
- **All inspectors route through `BuildNoSelectionContent`** for consistent panel behavior.
- **`NodeId` populated on `LocalizationKeyEntry`** so the localization adapter correctly links keys to their
  source nodes.

## [0.7.3]

### Changed
- **Dialogue editor registers for GraphLink navigation.** `DialogueGraphEditorWindow` now registers itself with
  `GraphEditorWindowRegistry` (and exposes `Open(DialogueGraph)`), so double-clicking a `GraphLinkNodeData` that
  targets a `DialogueGraph` opens it in the Dialogue editor. Dependency floor: graphcore `0.17.0` → `0.18.0`.

## [0.7.2]

### Added
- **`DialoguePlayer` now accepts `titleFallback`** (optional ctor arg, default false), forwarded to its internal
  `DialoguePresenter`. Previously only `DialoguePresenter` could opt in, so a standalone code-built dialogue with
  no CSV rendered `#line_<id>` markers — now the standalone path can fall back to the authored node Title too.
  Resolves the player/presenter asymmetry surfaced by the Cryptique rebuild.

## [0.7.1]

### Changed
- **`DialoguePlayer.Choose` / `Advance` now log a diagnostic instead of failing silently** when called in the
  wrong state. The player pauses on BOTH line and choice nodes; the common mistake is calling `Choose(id)` while
  still paused on a LINE (you must `Advance()` past the line to reach the choice first) — that used to be a silent
  no-op with no feedback. Each ignored case (`Choose` off a choice, an unknown/unavailable option, `Advance` off a
  line) now warns with `[GraphDialogue] …`. Behaviour is otherwise unchanged. Surfaced by a dogfood that drove
  `Start → Choose` with no `Advance` and saw nothing happen.

## [0.7.0]

### Removed (breaking)
- **The back-compat primitive subclasses are gone.** `BoolCondition`, `IntCondition`, `FloatCondition`,
  `StringCondition`, `AlwaysTrueCondition`, `AlwaysFalseCondition`, `SetBoolAction`, `SetIntAction`,
  `SetFloatAction`, `SetStringAction`, `LogAction` (the thin subclasses kept in 0.5.6 / 0.6.0) were removed now
  that the canonical implementations live in GraphCore. **Use `Faolline.GraphCore.*` directly.** This fully
  eliminates the CS0104 ambiguity with `GraphStandard.*`. Existing assets typed as the old `GraphDialogue.*`
  primitives must be re-pointed to the GraphCore type. (Dialogue-specific nodes — lines, speakers, choices,
  inline effects — are unaffected.)

### Changed
- **The primitive condition/action set now subclasses the canonical GraphCore types** (following the bool pair in
  0.5.6): `IntCondition`, `FloatCondition`, `StringCondition`, `AlwaysTrueCondition`, `AlwaysFalseCondition`,
  `SetIntAction`, `SetFloatAction`, `SetStringAction`, `LogAction` are now thin back-compat subclasses of
  `Faolline.GraphCore.*`. Existing `GraphDialogue/…` assets and code keep working; new graphs should prefer the
  GraphCore types. Resolves the remaining CS0104 ambiguities with `GraphStandard.*` for consumers importing both.
- **Behaviour note:** `IntCondition`, `FloatCondition` and `StringCondition` now read an absent key as `false`
  **silently** by default (the canonical GraphCore behaviour), instead of always warning. Set `WarnOnMissing = true`
  to restore the warning.

### Removed (source-breaking)
- **`Faolline.GraphDialogue.ComparisonOperator` was removed** — it is now `Faolline.GraphCore.ComparisonOperator`
  (same names/values, so serialized enum values in existing assets are unaffected). Source that referenced the
  enum by its old namespace must switch to `Faolline.GraphCore.ComparisonOperator`. Requires graphcore `0.17.0`.

### Changed
- **`BoolCondition` / `SetBoolAction` now subclass the canonical GraphCore types** (implementation hoisted to
  `Faolline.GraphCore.BoolCondition` / `SetBoolAction`). Existing `GraphDialogue/…` assets and code keep working;
  new graphs should prefer the GraphCore types. Resolves the CS0104 ambiguity with `GraphStandard.*` for consumers
  importing both namespaces. Requires graphcore `0.16.0`.
- **Behaviour note:** `BoolCondition` now reads an absent key as `false` **silently** by default (the canonical
  GraphCore behaviour), instead of always logging a warning. Set `WarnOnMissing = true` to restore the warning.
  (`IntCondition` and the other dialogue conditions are unchanged.)

### Changed
- **Only one Start node per dialogue.** Adopts graphcore's shared Add-Start action: the "Add Start Node"
  context-menu item is greyed out once the graph has a Start (a graph has a single entry point), and a second
  Start is refused even programmatically. Requires graphcore ≥ 0.14.0.

## [0.5.4]

### Changed
- **Toolbar grouped by usage.** The dialogue editor toolbar no longer crams every control into one row — it now
  reads as groups separated by thin dividers: document tools (Save / Arrange / ↻ Refresh) │ playback (Run / Choose
  / ▶ Continue / ← GoBack / ⏮ Checkpoint) │ ✓ Validate, with the Run-language picker moved to the right as a
  setting (via the new graphcore `PopulateToolbarRight` hook + `ToolbarSeparator`). Requires graphcore ≥ 0.13.3.

## [0.5.3]

### Changed
- **Language picker reloads on Save / ↻ Refresh.** The toolbar's language dropdown now rebuilds its list from the
  localization settings whenever the window is saved or the new graphcore ↻ Refresh button is pressed (via an
  `OnRefresh` override), so locales added after the window opened show up without reopening it. Requires
  graphcore ≥ 0.13.2.

## [0.5.2]

### Changed
- **Dialogue editor: a language picker instead of a free-text locale field.** The toolbar's Run-locale control is
  now a dropdown of the project's configured languages — the Unity Localization locales, or the CSV locale
  columns — sourced from graphlocalization's `LocalizationLocaleCatalog`, instead of a free-text code you had to
  type correctly. The list is read when the toolbar is built (reopen the window to pick up newly added locales).
  Requires graphlocalization ≥ 0.4.0.

## [0.5.1]

### Fixed
- **Dialogue node inspector no longer overlaps itself.** Selecting a node painted the no-selection panel (Speakers +
  Parameters) UNDER the node's own sections (Line / Choice / SubDialogue / Node Properties). `BindNode` now clears
  the panel without rebuilding the no-selection content (that shows only when nothing is selected). Pairs with the
  graphcore 0.13.1 fix (the inspector panel scrolls instead of compressing when a node has many fields).

## [0.5.0]

### Added
- **Fluent code-first dialogue builder** (`DialogueGraphBuilder`) — the dialogue counterpart of graphstandard's
  `GraphBuilder` (which only makes universal nodes, so a plain statement is silently drained instead of spoken).
  Build dialogues directly: `AddLine(speaker).Say(text)`, `AddChoice()` + `.Option(label).To(target)`, `AddEnd`,
  `To`/`AsEntry`/`Id`/`When`/`WithSpeaker`, then `Build()` → a `DialogueGraph`. The right node types
  (`DialogueLineNodeData`, `ChoiceNodeData` + `DialogueChoice`) and their `NodeType` ids are set for you, so a
  built dialogue plays with no hand-assembly (round-5 findings #1 + #5).
- **Table-less rendering** (`DialogueTitleProvider.FromGraph(graph)`) — an `ILocalizationProvider` that resolves
  a dialogue's derived line/choice keys to their authored `Title`, so a code-built dialogue renders its actual
  text with NO CSV / localization table (otherwise a key with no table entry shows the bare `#line_<guid>`
  marker). The "just show what I authored" path for prototyping/tests (round-5 finding #2).

### Notes
- Additive (MINOR); graphcore untouched. Resolves the round-5 "code-first dialogue is heavy" friction. 3 EditMode
  tests. `DialogueDriver`'s serialized `graph` field stays — it is the standalone path (the host-embedded path
  uses a SubGraph + `DialoguePresenter`, no driver), so no removal.

## [0.4.0]

### Added
- **`DialoguePresenter` opt-in `titleFallback`** (ctor, default `false`) — when a localization key is missing,
  fall back to the node/choice authored `Title` (the source text the localization pipeline derives its source
  column from) instead of the bare `#key` marker. Useful before a table is exported or for an incomplete locale.
  Strict mode still throws; Audit still records the key. `DialoguePlayer` keeps the default (no behavior change).

### Notes
- Additive (MINOR); graphcore untouched. Round-7 refinement (restores the Title fallback the round-6 hand-rolled
  resolution had, which the presenter had dropped).

## [0.3.0]

### Added
- **`DialoguePresenter`** (Runtime/Playback) — runner-agnostic resolution of dialogue nodes into displayable
  steps. Given a `DialogueLineNodeData`/`ChoiceNodeData` + a `BaseContext` + the providers, it produces the
  same `LineStep`/`ChoiceStep` the player emits, for a node owned by **any** runner. This lets a host (e.g. a
  gameflow `GraphFlowDriver` that embeds a dialogue **subgraph**) *render* dialogue without owning a
  `DialoguePlayer` — removing the ~40-line resolution rewrite a round-6 consumer hit. `Resolve(node, ctx)`
  returns `null` for a non-dialogue node; `MissingKeys`/`OnMissingKey` and strict modes work as in the player.

### Changed
- `DialoguePlayer` now resolves through an internal `DialoguePresenter` — **public API and behavior unchanged**
  (the existing playback suite is the regression guard).
- README version header corrected (was stale at `0.1.0`).

### Notes
- Additive (MINOR); graphcore untouched; no dependency on gameflow (the consumer composes the host runner +
  the presenter, per Constitution VII).

## [0.2.0]

### Added
- Headless dialogue runtime: `DialoguePlayer` over graphcore's runner — localized `LineStep` /
  `ChoiceStep` / `EndStep`, `Advance` / `Choose` / `Back` / `BackToCheckpoint`, save/restore,
  `OnStuck`, missing-key audit.
- Authoring: `DialogueGraph` (owns its **Speakers**), `DialogueLineNodeData`, `DialogueChoice`,
  `Speaker` (+ expressions, name color), inline conditions/effects, derived localization keys.
- In-game UI (`com.faolline.graphdialoguesystem.UI`): `IDialogueView`, Canvas + UI Toolkit views,
  `DialogueDriver` (Space / 1–9, new + legacy input), avatar lifecycle.
- **Typewriter** reveal (+ skip), **auto-advance**, **timed choices**, per-speaker **name color**.
- `{key}` **text interpolation** from the context blackboard (after localization).
- **Localized line audio** via Unity Localization Asset Tables (resolved by the line's key, per locale).
- **Backlog/history**: driver `History` + `OnLineShown`; `CanvasDialogueBacklog`.
- Editor: dialogue graph window (Run/Choose/Continue/Back/Validate), speaker/expression dropdowns,
  custom `Speaker` inspector, sample generator.

### Notes
- Depends on `com.faolline.graphcore` and `com.faolline.graphlocalization`.
- Deferred: per-speaker portrait side (needs a left/right avatar-mount redesign).
