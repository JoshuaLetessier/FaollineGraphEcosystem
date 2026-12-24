# Research: Accessible dialogue playback

## R1. Where the settings live
**Decision**: one static `DialogueReadingSettings.Current`, in its own assembly, reset on entering Play.
**Why**: FR-007 (set once for every dialogue) and FR-010. The reset covers Play without domain reload.
**Rejected**: fields on each driver (the player would set them per scene); a ScriptableObject (player values are not
authoring data).

## R2. Keeping today's behaviour
**Decision**: settings are overrides. Their defaults mean "what the component says": speed 1, auto-advance
`Authored`, delay -1, per-character 0, time multiplier 1.
**Why**: FR-012 without touching existing scenes.

## R3. Timers and suspension
**Decision**: while suspended, `Tick` shifts the start times by the elapsed time. Auto-advance is evaluated on each
tick rather than armed when the line appears, so turning it on applies to the shown line.
**Why**: small change to the existing timing, and `Tick(time)` stays testable. A game that pauses with `timeScale = 0`
is already covered because the clock is `Time.time`.

## R4. Waiting for the voice
**Decision**: hold auto-advance while the voice source plays. A looping source is held for one clip length only
(divided by the pitch). Reading time and voice run together, so the line advances at the later of the two.
**Why**: FR-011 and the looping edge case. Tests replace "is playing" through an internal seam, because
`AudioSource.isPlaying` is not reliable in EditMode.

## R5. Turning the new controls on
**Decision**: the presence of a `DialogueControls` component is the switch.
**Why**: FR-012 with no flag, and FR-004: a custom presenter calls `Bind(controller, view)`.
**Rejected**: a boolean on `DialogueDriver` (not usable by custom presenters).

## R6. Moving between choices
**Decision**: use the engine's focus navigation. The view only gives focus to the first available choice, once the
advance input is released, and the highlight is made clearly visible.
**Why**: moving focus ourselves would double every step with the engine's navigation. Navigation and submit are
remapped in the project's UI input module, which satisfies FR-003.
**Verified 2026-12-24** (6000.7.0f1): both UI systems move between choices, skip the unavailable one and confirm.
Canvas needs an `EventSystem` with `InputSystemUIInputModule`. UI Toolkit does not: checked in the Editor in a scene
without any, with a virtual gamepad then by the user with a real one. An earlier batchmode run received no navigation
event without an `EventSystem`, which led to the wrong claim that it was required; the likely cause is that batchmode
has no focused window. The PlayMode tests keep an `EventSystem` for that reason. Not checked: 6000.3, a player build.

## R7. One press, one step
**Decision**: `DialogueControls` ignores advance in the frame a step appeared, and while timers are suspended.
**Why**: covers click plus key in the same frame, and the confirm of a choice reaching the next line. An explicit
`Advance()` call from game code is not filtered.

## R8. Text speed
**Decision**: the typewriter reads the multiplier on each frame; instant completes the line. A view with its typewriter
turned off stays instant.
**Why**: FR-006. A game with its own `IDialogueView` reads the settings itself; the README says so.

## R9. Reading time
**Decision**: `delay + perCharacter × visible characters`, formatting tags not counted.

## R10. Input System or legacy input
**Decision**: with the Input System, two serialized actions with default bindings (advance: Space, Enter, gamepad
south), replaceable in the inspector or by an `InputActionReference`. Legacy input: a list of `KeyCode`.
**Why**: the Input System is optional for this package today, and stays so.
