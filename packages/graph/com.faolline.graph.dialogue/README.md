# com.faolline.graph.dialogue

**Version**: 0.41.0 — **Unity**: 6000.7+ — depends on `com.faolline.accessibility` ≥ 0.12.0, `com.faolline.graph.core` ≥ 0.49.0, `com.faolline.localization` ≥ 0.15.0, `com.unity.ugui` ≥ 2.0.0

A graph-based dialogue library built **entirely on top of** `com.faolline.graph.core` (zero core
changes), following the `com.faolline.graph.starter` package shape. Author branching, multi-speaker,
localized dialogues as a visual graph and play them back headlessly.

---

## Installation

Recommended — install `com.faolline.graph.core`, then **Window ▸ Faolline ▸ Faolline Tools**
and tick *Graph Dialogue System* (its dependencies `graph.core` + `localization` are added
automatically).

By hand (**Package Manager ▸ + ▸ Add package from git URL**), add every package below, since UPM does not resolve
git dependencies:

```
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/foundation/com.faolline.foundation.editor#v2.0.0
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/accessibility/com.faolline.accessibility#v2.0.0
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.core#v2.0.0
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/localization/com.faolline.localization#v2.0.0
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.localization#v2.0.0
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/graph/com.faolline.graph.dialogue#v2.0.0
```

See [`../INSTALL.md`](../../../docs/INSTALL.md).

---

## Architecture

```
com.faolline.graph.dialogue
├── Runtime/                         (refs graphcore.Runtime + localization.Runtime)
│   ├── DialogueGraph                BaseGraph subclass ([CreateAssetMenu]); owns its Speakers
│   ├── DialogueContext / Keys       BaseContext + typed bool/int/float/string (Principle VI)
│   ├── Nodes/DialogueLineNodeData   StatementNodeData + SpeakerKey + ExpressionKey (line key DERIVED)
│   ├── Choices/DialogueChoice       BaseChoice (label key DERIVED from the Id; Title = first-build seed)
│   ├── Speakers/Speaker(+Expression) localizable name (key derived) + key→asset expressions
│   ├── Conditions/                  Always T/F, Bool, Int, Float, String (+ ComparisonOperator)
│   ├── Actions/                     Log, Set Bool/Int/Float/String
│   ├── Localization/                DialogueLocalizationKeys (derives keys from node/choice/speaker id)
│   ├── Execution/                   DialogueLineExecutor + registry factory
│   └── Playback/                    DialoguePlayer + LineStep/ChoiceStep/EndStep + ChoiceOption
├── UI/                              Canvas + UI Toolkit views, DialogueDriver, avatars (separate assembly)
├── Editor/                          graph view, node/edge views, inspector, window, sample, validator hook
└── Tests/                           headless EditMode + PlayMode suites
```

Nodes reuse graphcore's built-ins (`StartNodeData`, `ChoiceNodeData`, `EndNodeData`,
`SubGraphNodeData`) unchanged; only `DialogueLineNodeData` and `DialogueChoice` are added. **Localization**
(providers, build pipeline, dashboard, manifest) lives in the separate **`com.faolline.localization`**
package (a dependency): the player resolves text through its `ILocalizationProvider`, and keys are never
hand-typed — they are derived from node/choice/speaker identity by `DialogueLocalizationKeys`.

---

## Quick start

1. `Assets > Create > GraphDialogue > Dialogue Graph`.
2. Double-click it: it opens in a tab of the **Graph Editor** window (`Window ▸ Faolline ▸ Graph Editor`), shared by every
   graph type. A SubDialogue node's double-click descends into it in the same tab (breadcrumb to walk back).
3. Right-click the canvas → add Start / Line / Choice / SubDialogue / End nodes; connect them.
4. Assign the graph's **Speakers** (graph inspector → *Speakers*). Select a Line node to pick its
   **Speaker** + **Expression** from dropdowns and set its **Title** (the line's text); select a Choice
   to add options whose **Title** is the label, with optional per-option conditions. Localization
   keys are derived automatically — never typed. The first table build copies each Title into the table;
   **from then on, edit the text in the table**, not in the node (see
   [The table is the reference](#the-table-is-the-reference)).
5. Build/provide translations (see Localization) and press **Run** (set the locale field first).
   Use **✓ Validate** to check the graph for structural issues.

Or generate a ready-made example from an editor script: `DialogueSampleBuilder.GenerateSample()` (there is no menu); it is saved under
`Assets/GraphDialogueSamples`.

---

## Code-first authoring

Besides the visual editor, `DialogueGraphBuilder` builds a `DialogueGraph` fluently from code — the
same API `com.faolline.graph.import`'s `DialogueAssetGenerator` uses to turn imported data into real
graphs. Node types (`DialogueLineNodeData`, `ChoiceNodeData` + `DialogueChoice`) and their `NodeType`
ids are set for you:

```csharp
var b = new DialogueGraphBuilder();
var hi  = b.AddLine("guardian", "Bonjour, aventurier").AsEntry();
var hub = b.AddChoice();
var ask = b.AddLine("guardian").Say("La ville est ancienne.");
var end = b.AddEnd();

hi.To(hub);
hub.Option("Demander").To(ask);
hub.Option("Partir").To(end);
ask.To(end);

DialogueGraph graph = b.Build();
```

Each handle exposes the shared wiring surface — `.To(target)`, `.AsEntry()`, `.Id(...)`, `.When(...)`
(entry conditions), `.OnEnter(...)`/`.OnExit(...)`, `.Checkpoint()`, plus `.Await(signalName)` or `.Await(signalDef)` /
`.Wait(seconds)` / `.ResumeWhen(...)` for signal/time-gated lines (see *Waiting on a signal or timer*
below) — and `AddSubGraph(...)` wires a jump into another, separately-authored graph. A line adds
`.Say(text)` / `.Expression(key)`; a choice adds `.Option(label, condition?)`, whose own handle routes
with `.To(target)` / `.When(condition)` / `.Id(...)` (a stable option id, hence a stable `choice_{id}`
localization key — set it before `.To(...)`, which reads it as the edge port).

---

## Playback (headless)

```csharp
var player = new DialoguePlayer(
    graph,                       // DialogueGraph
    new DialogueContext(),       // typed blackboard
    new CsvLocalizationProvider(csvText, "en"),
    speakerId => LookupSpeaker(speakerId));   // optional

player.OnLine    += line   => Show(line.ResolvedSpeakerName, line.ResolvedText);
player.OnChoices += step   => Present(step.Options);   // each has ResolvedLabel + Available
player.OnEnded   += end    => Finish(end.EndReason);
player.OnStuck   += ()     => Warn();

player.Start();
// player.Advance();           // past a line
// player.Choose(choiceId);    // an available option
// player.Back();              // step back (restores shared state)
// player.BackToCheckpoint();
```

`DialoguePlayer` wraps graphcore's `BaseRunner` — sub-dialogue nesting, cycle detection, and history
come from the foundation.

**Save / restore is single-level.** `SaveState()` → `DialogueSessionState` keeps the current node and the
context; `RestoreFrom(state)` re-enters that node in the player's own graph. A state saved while a
sub-dialogue was playing is therefore not restorable this way — save on checkpoints of the dialogue itself.
(A game flow saved with graphsave's `GraphRunSnapshot` restores whole sub-graph stacks since graphsave 0.11.0;
the player could adopt the same graphcore API, `BaseRunner.GetExecutionPath`/`StartFromPath`, later.)

### Waiting on a signal or timer

A line node can carry graphcore's `AwaitSignalName` / `WaitDuration` (set via the builder's
`.Await(signalName)` / `.Wait(seconds)`, or on the node in the visual editor). The player still emits
its `LineStep` via `OnLine` as usual — so the UI can show the line — but then parks instead of waiting
for `Advance()`:

```csharp
player.OnWaitingForSignal += (line, signalName) => Debug.Log($"waiting on '{signalName}'...");
player.OnWaitingForTime   += (line, seconds)    => Debug.Log($"waiting {seconds}s...");

player.RaiseSignal("door_opened");   // resumes a signal-gated line
player.Tick(Time.deltaTime);         // feed elapsed time each frame for a timer-gated line
// player.IsWaitingForSignal / player.IsWaitingForTime  — query the parked state
```

### Rendering a dialogue owned by another runner (`DialoguePresenter`)

When a **host** runs the dialogue — e.g. a gameflow `GraphFlowDriver` that embeds a `DialogueGraph` as a
**SubGraph** of its host flow — the host's runner owns the cursor, so a `DialoguePlayer` cannot drive it. Use a
runner-agnostic **`DialoguePresenter`** to resolve the host runner's current node into the same steps:

```csharp
var presenter = new DialoguePresenter(localization, assets, speakerLookup);

driver.OnNodeEntered += node =>
{
    // Pass the runner's CurrentGraph (the graph that owns the node) so its texts are looked up in that
    // graph's own table only — see "Separate tables per chapter" below.
    switch (presenter.Resolve(node, driver.Context, driver.Runner.CurrentGraph))   // null for non-dialogue nodes
    {
        case LineStep line:   driver.AutoAdvance = false; Show(line); break;   // "continue" → driver.Advance()
        case ChoiceStep step: Present(step.Options);              break;       // pick → driver.ChooseById(optionId)
        default:              driver.AutoAdvance = true;           break;
    }
};
```

**Pacing lines** is driven by the **resolved step type, not the node type**: in the `LineStep` case set
`driver.AutoAdvance = false` (the host already knows it is rendering a line — no need to inspect
`DialogueLineNodeData`); your "continue" button calls `driver.Advance()`. A **choice** pauses on its own (the
driver does not auto-resolve a `ChoiceNodeData`); pick with `driver.ChooseById(optionId)`.

**Missing-key fallback to the authored `Title`**: pass `titleFallback: true` to the presenter so a missing
localization key shows the node/choice authored `Title` (the seed copied into the table on its first build) instead of
the bare `#key` marker — handy before a table is exported or for an incomplete locale (Strict still throws,
Audit still records the key):

```csharp
var presenter = new DialoguePresenter(localization, speakerLookup: lookup, titleFallback: true);
```

`DialogueDriver` and the GameFlow bridge sample's `FlowDialogueBridge` expose it as **Title Fallback**, on by
default like `PlayDialogueAction` and `DialogueBus`.

`DialoguePlayer` itself now resolves through this presenter internally (unchanged for standalone dialogues).
The dialogue's outcome already flows through the **shared context** (SubGraph + `InheritParentContext`), so an
authored action on a line writes straight into the host's state — no bridge code.

Want the same view (typewriter, auto-advance, choice timeout, voice, history) `DialogueDriver` gives standalone
dialogues, but for a flow-embedded one? Import the **GameFlow Dialogue Bridge** sample (Package Manager ▸ this
package ▸ Samples ▸ Import) — it wraps the pattern above into a drop-in `FlowDialogueBridge` component built on
the same `IDialoguePlaybackSource`/`DialoguePlaybackController` `DialogueDriver` uses internally. It ships as a
sample (source you import), not a package dependency, since `graph.dialogue` and `com.faolline.graph.gameflow`
must not depend on each other.

---

## Showing dialogue in-game (Canvas / UI Toolkit)

The `com.faolline.graph.dialogue.UI` assembly renders the headless player on screen. The player
resolves text upstream, so the views display resolved strings (no localization dependency in the UI).
A `DialogueDriver` owns the player, routes its steps to an `IDialogueView`, and handles input
(**Space** = advance, **1–9**/click = choose; add `DialogueControls` for click, touch and gamepad, see
[Accessibility](#accessibility)). Swap front-ends by changing only `DialogueDriver.View`.

**Common setup**
1. Generate a sample (`DialogueSampleBuilder.GenerateSample()` from an editor script) or author a `DialogueGraph`.
2. Assign the graph's **Speakers** (graph inspector → *Speakers*) — the driver reads them; no scene list.

**Canvas (UGUI + TextMeshPro)**
1. UI ▸ Canvas with TMP `Speaker` + `Line` texts, a `Choices` container (vertical layout) holding a few
   `Button`s (each with a TMP label), and optional `AvatarCurrent`/`AvatarPrevious` roots.
2. Add **CanvasDialogueView**; assign `lineText`, `speakerText`, `choicesContainer`, the `choiceButtons`
   list (+ avatar roots).
3. Add **DialogueDriver**; assign `graph`, `View` = the CanvasDialogueView, `autoStart`.

**UI Toolkit (UIDocument)**
1. UI Toolkit ▸ UI Document; assign a **PanelSettings** and a UXML defining `speaker-name`, `line-text`,
   `choices-container` (the importable sample ships `DialogueView.uxml`/`.uss`).
2. Add **UIToolkitDialogueView**; assign the `UIDocument`; `ChoiceDisplayMode` = *Dynamic* (runtime
   buttons) or *Slots* (`choice-0…N` in the UXML).
3. Add **DialogueDriver**; assign `graph`, `View` = the UIToolkitDialogueView, `autoStart`.

**Options** (on the view/driver): typewriter (+ skip), auto-advance, choice timeout, per-speaker name
color, `{key}` text variables, localized voice (Asset Tables + an `AudioSource`), backlog
(`CanvasDialogueBacklog`, `UIToolkitDialogueBacklog`).

> Full step-by-step + the UXML/USS: import the **Dialogue UI** sample
> (Package Manager ▸ this package ▸ Samples ▸ Import) — see its `README.md`.

---

## Accessibility

### Controls without a precise keyboard
Add **DialogueControls** next to `DialogueDriver` (nothing changes without it):

- advance with Space, Enter, gamepad south, or a click or tap on the dialogue;
- the first available choice gets the focus; the UI system's navigation moves and confirms;
- keys 1–9 still pick a choice (`ChoiceActions`, reassignable like the others);
- R or gamepad north plays the current line's voice again (`ReplayAction`, or `ReplayVoice()` on the driver or
  controller).

Moving between choices and confirming is the UI system's own navigation, so it is remapped there, not on this
component. A **Canvas** view needs an `EventSystem` with its input module in the scene, like any uGUI interface.
A **UI Toolkit** view does not. Advance inputs are set on the component, or taken from your own `InputActionReference`
(`AdvanceAction` is what a remapping screen overrides). A custom presenter calls `controls.Bind(controller, view)`.

The highlight must be visible: Canvas buttons are tinted with *Focused Choice Color*; with UI Toolkit, style
`.dialogue-choice:focus` (the sample USS does).

### High contrast
The dialogue views and both histories honour `ReadingSettings.Current.HighContrast`: white on black, speaker names
included. See [`com.faolline.accessibility`](../../accessibility/com.faolline.accessibility/README.md#high-contrast) for the setting,
what it follows and what it does not cover.

### Reading settings the player can change
The settings come from [`com.faolline.accessibility`](../../accessibility/com.faolline.accessibility/README.md), which dialogue
now requires. `ReadingSettings.Current` (namespace `Faolline.Accessibility`) is shared by every dialogue, and by the
texts of your own that you mark; it is read while a dialogue plays, so a change applies to the line or choices on screen. Its defaults keep what you authored.

```csharp
var settings = ReadingSettings.Current;
settings.TextSpeed = 0.5f;                       // or InstantText = true
settings.AutoAdvance = AutoAdvanceMode.On;       // Authored, On, Off
settings.AutoAdvanceDelay = 2f;                  // -1 keeps yours
settings.DelayPerCharacter = 0.05f;              // longer lines stay longer
settings.NoTimeLimit = true;                     // or TimeLimitMultiplier = 2f
settings.TextScale = 1.5f;                       // times your authored sizes; 0.75 to 2 by default
settings.BackgroundOpacity = 1f;                 // behind the text; -1 keeps yours
settings.Suspended = true;                       // while your pause or options screen is open
```

The library ships no options screen and stores nothing: save `settings.Capture()` with your save system and
`Apply` it at start (`ReadingSettingsData` works with `JsonUtility`). A view of your own that does not derive from
`DialogueViewBase` reads the text speed, text size and opacity itself; one that does calls `OnStepShown()` after
showing a step and overrides `ApplyReadingSettings`.

While `Suspended` is set, the line stops where it is (its text stops revealing and its voice is paused), then goes
on from there. The dialogue's choices cannot be focused or chosen, so your screen keeps the
focus. Nothing is changed about which options are available.

The **background** is the Canvas view's *Background* graphic (or the visible graphic around the line) and the UI
Toolkit element named `line-panel` (or the parent of the line label). Only its opacity changes.

### Choice time and history
`HasChoiceTimeLimit`, `ChoiceTimeTotal` and `ChoiceTimeRemaining` (driver or controller) let you draw a timer;
the remaining time stands still while suspended.

`CanvasDialogueBacklog` and `UIToolkitDialogueBacklog` list the lines shown, at the chosen text size. Bind one to
a `DialogueDriver`, or call `Add(step)` from a flow-embedded dialogue (UI Toolkit).

Auto-advance always waits for the line's voice to finish (one play for a looping source).

## Reactivity — inline only

There are **no** condition/effect node types. Reactivity is attached inline (graphcore's native model):

- **Conditions** (`BaseCondition` subclasses) on a choice option or a node's entry
  conditions. All entry conditions must pass to enter a node; a false option condition blocks
  that branch. Missing/mistyped keys evaluate to `false` with a `[GraphDialogue]` warning (never throw).
- **Effects** (`BaseAction` subclasses) on a node's enter/exit actions, reading/writing the typed
  `DialogueContext` blackboard by key.

Context keys live only in `DialogueContextKeys` (Principle VI — no raw literals at call sites).

**Choice nodes as routers, not prompts.** A `ChoiceNodeData` whose options are real `DialogueChoice`s
(authored via the editor or `.Option(label)`) pauses playback and surfaces `OnChoices` — the player
picks one. A choice node marked **Router** (`ChoiceNodeData.IsRouter`), or whose options are all plain
(non-`DialogueChoice`) condition branches, is instead a **router**: `DialoguePlayer` auto-resolves it during `Drain()` by taking the first branch
whose condition passes, and it is never shown as buttons. Use this to branch a graph internally on
context state (e.g. skip a line if a flag is set) without a fake choice prompt. A router with no
passing branch is a stuck dialogue (add a default/unconditional branch to avoid it).

---

## Localization

Localization is provided by the **`com.faolline.localization`** package (a dependency). The player
resolves every line/choice/speaker through its `ILocalizationProvider`, returning a defined `#key` fallback
(with a warning) when a key is missing — never empty.

- **CSV** (default, no external dependency) or **Unity's localization** (built into Unity 6.7, or the
  `com.unity.localization` package) — selected project-wide in the localization settings asset.
- Keys are **derived** from node/choice/speaker identity (`DialogueLocalizationKeys`); a node/choice
  **Title** and a speaker **Display Name Fallback** seed the source-language cell of their table on its first build.
- Build via **Faolline ▸ Localization ▸ Build All Tables**; review coverage in the dashboard.

### Texts & voices in the editor

With Unity's localization, a dialogue is written, translated and voiced without opening Unity's table window (it edits
the same files, so both can be used).

**In the inspector**, a selected line has a **Texts & Voices** section, one language at a time:

- One button per language with what it lacks: ✓ complete, ✎ no text, ♪ no voice, ↻ voice to redo.
- The text. In the source language it is also the line's title on the canvas, so the two never differ.
- The voice: drop an audio file, ▶ to listen. This ticks **Voiced**, which marks the lines that need a voice.
- The take: *Provisional*, *Final* or *To redo*, and a note for whoever records it. When the text changes after the
  recording, the text it was recorded from is shown, with **The voice still fits** to accept it.

**♪ Voices** (toolbar) lists the dialogue's lines below the graph, in the order it is told, to fill or check them in a
row. Filter by language, speaker, or *Only what is missing or changed*. Selecting a line selects its node, and the other
way round.

**▶ Run** plays the voices. The menu next to the language of the texts picks the one of the voices: *same*, another, or
*off*.

Edits can be undone, and are saved with **Save**. Take states and notes need the localization built into Unity 6.7; with
the `com.unity.localization` package the rest works the same. In CSV mode there are no voices.

In game, `DialogueDriver` plays each line's voice, and unloads the audio of the voices it played once the dialogue is
over (ended, stuck or destroyed). A voice another running dialogue uses stays loaded, and a released one is loaded again
when played again. Untick **Release Voices At End** on the driver (`ReleaseVoices` on the controller) to keep them. How
to keep voices out of memory at launch: see *Voices and memory* in `com.faolline.localization`.

To let the player hear voices in another language than the texts:

```csharp
LocalizationContext.Current.VoiceLocale = "en";   // null: the language of the texts
```

### Recording script for voice actors

`Faolline > Dialogue > Recording Script`, or **Export…** in the *Voices* list, writes into a folder, for one language:

- `lines_<language>.csv`: every line with its dialogue, character, text (and the source text when translated), whether
  it is voiced, its state, take, note and expected file name. It opens in a spreadsheet; its separator is the system's
  list separator.
- `script_<character>_<language>.html`, one per character: their **voiced** lines, dialogue by dialogue, each after the
  line or choice that leads to it, with the note. Any browser opens and prints it.

Choose one dialogue or all, one character or all, and *Only what is left to record* (missing voices, voices to redo).

The expected file name is `<dialogue>_<speaker id>_<first 8 characters of the line's id>` (an id written by hand is
kept whole). Adding, moving or rewording lines does not change it; **renaming the dialogue or giving the line another
speaker does**. It needs Unity's localization: CSV mode has no voices. Player choices have no voice, so they appear only
as what leads to a line.

### The table is the reference

The game shows the text of the **table**, never the node's. The build only fills **empty** cells: it copies a
line's/choice's `Title` (or a speaker's `Display Name Fallback`) into the source-language cell the first time the key
is built, and never overwrites a cell afterwards — so translators' and proofreaders' edits are never lost.

So, once a text is in the table, **change it in the table**: the line's **Texts & Voices** section, Unity's table window
or the CSV file. Renaming the node on the canvas does not reach the game; the section then shows both texts and lets you
pick one.

To keep the graph view readable, the build compares every node/choice/speaker text with its table's source cell and
logs one warning per lib listing the ones that differ (the node is out of date, or was edited by mistake):

- **Faolline ▸ Localization ▸ Check Graph Texts Against Tables** — the same report, without building.
- **Faolline ▸ Localization ▸ Update Graph Texts From Tables** — copies the table text back into each out-of-date
  `Title` / `Display Name Fallback` (with Undo). Nothing is ever copied automatically.

A project-side validator can do the same per finding through `GraphTextSync.FindDrifts()` / `GraphTextSync.Apply(drift)`
(`com.faolline.localization`).

### Separate tables per chapter (Addressables)

Each dialogue graph has its own table (`{graph}_Text`). Speaker names go into `GraphDialogue_Speakers`, or — when
a speaker has a **Localization Group** (Speaker inspector ▸ *Localization*: pick a group already used in the
project, or *New group…* to create one, e.g. `Chapitre1`; select several speakers to set it on all of them) — into
`GraphDialogue_Speakers_{group}`. Assign those tables to your Addressables groups (Unity Localization's group
rules) to ship each chapter's texts with that chapter.

At runtime `DialoguePlayer` looks each line/choice/voice up in the table of the graph that owns it (the
sub-dialogue's while one runs) and each speaker name in its group's table — with the Unity Localization backend
only those tables are opened. A `DialoguePresenter` driven by a host does the same when given the owning graph
(`Resolve(node, context, ownerGraph)`); the two-argument overloads keep the untargeted lookup.

Changing a speaker's group (or renaming a dialogue) keeps its translations: the next table build carries them into
the new table. Two speakers sharing a `SpeakerId` must share a group — otherwise the build reports an error naming
both assets.

See the `com.faolline.localization` README for the full workflow.

---

## Testing

- **Generic context support**: `DialoguePlayer` and the dialogue bus accept any `BaseContext` (not just
  `DialogueContext`), so a host can drive dialogues on its own blackboard without subclassing.
- **Drain warning**: the player logs a `[GraphDialogue]` warning when it hits `MaxDrainSteps` during
  auto-advance, preventing silent infinite loops in mis-wired dialogue graphs.

EditMode-only, headless, test-first (Constitution Principle IV). Run via
**Window ▸ General ▸ Test Runner ▸ EditMode**, filter `Faolline.Graph.Dialogue.Tests`.
