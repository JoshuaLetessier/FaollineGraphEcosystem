# Implementation Plan: Dialogue comfort

**Branch**: `067-dialogue-comfort` (from 066) | **Spec**: [spec.md](spec.md) | graphdialoguesystem 0.29.0 → 0.30.0, additive

## Decisions

| Topic | Decision | Why |
|---|---|---|
| New settings | `TextScale` (0.75–2), `BackgroundOpacity` (-1 = authored) in `DialogueReadingSettings` | saved with the others |
| Applying them | `DialogueViewBase.ApplyReadingSettings`, called on each show and on `Changed` | a custom view overrides one method; works without enable callbacks |
| Authored values | remembered before the first change, restored exactly at defaults | FR-002 |
| Suspended choices | the base view drops selections; Canvas disables the choices' `CanvasGroup`; UI Toolkit makes the buttons unfocusable | covers every input without touching each option's availability |
| First line erased | the view's `Start` clears only if nothing was shown | FR-004 |
| Replay | `ReplayVoice()` on controller and driver; input on `DialogueControls` (R, gamepad north) | |
| Choice time | `HasChoiceTimeLimit`, `ChoiceTimeTotal`, `ChoiceTimeRemaining` | the game draws it |
| History | new `UIToolkitDialogueBacklog`; both backlogs follow the text size | |

Constitution: specification first and failing tests first are followed; tests run through the Unity CLI. No new
assembly, no new dependency.
