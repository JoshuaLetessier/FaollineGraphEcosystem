# Implementation Plan: Accessible dialogue playback

**Branch**: `066-accessible-dialogue-playback` | **Date**: 2026-12-24 | **Spec**: [spec.md](spec.md)

## Summary

Three additions to `com.faolline.graphdialoguesystem`, all additive:

1. A shared set of **reading settings**, in its own small assembly with no graph reference.
2. The playback controller and view base read those settings live, and wait for the voice.
3. A **`DialogueControls`** component: adding it turns on remappable advance, pointer advance and choice focus.
   Without it, nothing changes.

Decisions and their reasons: [research.md](research.md). API: [contracts/public-api.md](contracts/public-api.md).

## Technical Context

**Language**: C#, Unity 6000.3+ (checked on 6.3 and 6.7)
**Dependencies**: graphcore, graphlocalization, graphlogging, uGUI + TextMeshPro, UI Toolkit; Input System when active
(no new package dependency)
**Storage**: none; the game saves a `ReadingSettingsData` snapshot
**Testing**: Unity Test Framework, EditMode first, PlayMode for typewriter, input and focus
**Project type**: UPM library
**Constraints**: a project that changes nothing behaves as before, except the voice fix; works with domain reload off

## Constitution Check

The constitution is written for graphcore; the applicable principles are applied to this lib.

| Principle | Result |
|---|---|
| Specification first | Pass |
| TDD | Pass: each story starts with failing tests. Tests run through the Unity CLI, not Coplay MCP |
| Simplicity | One extra assembly, justified below |
| Semver | graphdialoguesystem 0.28.0 → 0.29.0, additive only |
| No `UnityEvent`, no cross-lib dependency, one class per file, XML docs | Pass |

Re-checked after design: unchanged.

| Deviation | Why | Simpler option rejected |
|---|---|---|
| New assembly `com.faolline.graphdialoguesystem.Reading` | FR-010: the compiler guarantees no graph dependency, and the later move is a folder move | A file in `UI/Runtime`: nothing would stop a graph reference |

## Project Structure

```text
com.faolline.graphdialoguesystem/
├── Reading/                      NEW assembly, no ecosystem reference
│   ├── DialogueReadingSettings.cs
│   ├── ReadingSettingsData.cs
│   └── AutoAdvanceMode.cs
├── UI/Runtime/
│   ├── DialoguePlaybackController.cs   settings, suspension, voice wait
│   ├── DialogueViewBase.cs             live text speed
│   ├── DialogueControls.cs             NEW
│   ├── IDialogueInteractiveView.cs     NEW: advance click + choice focus
│   ├── CanvasDialogueView.cs           implements it
│   ├── UIToolkitDialogueView.cs        implements it
│   └── DialogueDriver.cs               defers its input to DialogueControls
├── UI/Tests/EditMode, UI/Tests/PlayMode
└── Samples~/  DialogueUI (focus style, recipe), GameFlowDialogueBridge (bind the controls)
com.faolline.graphTest/Tests/EditMode/Architecture/DependencyMatrixTests.cs   declare the new assembly
```

## Order of work

1. **Early check** (research R6): choice focus and submit with the engine's own navigation, in both views, with and
   without an `EventSystem`. It can change the design of US1.
2. US1 controls, then US2 settings, then US3 voice. US3 is independent and small.
3. Docs (README, CHANGELOG, INSTALL if needed), versions, green on 6.3 and 6.7.

## Risks

- Engine navigation may behave differently between the two UI systems (R6).
- Real gamepad and touch cannot be fully proven by tests: a manual pass is in [quickstart.md](quickstart.md).
