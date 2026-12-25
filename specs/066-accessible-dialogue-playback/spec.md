# Feature Specification: Accessible dialogue playback

**Feature Branch**: `066-accessible-dialogue-playback`

**Created**: 2026-12-24

**Status**: Implemented (2026-12-24), not merged

**Input**: Accessibility, library part (first slice), driven by the Cryptique game: reading settings the player can change
while playing, auto-advance that waits for the voice, and dialogue controls that are not tied to fixed keys.

## Problem

A player who reads slowly, sees motion badly or cannot use a keyboard with precision has no way to adapt a dialogue:

- text reveal speed, auto-advance, its delay and the choice time limit are fixed by the game's author;
- auto-advance waits a fixed time and cuts a voice line that is longer than it;
- a line advances only with one fixed key (and, in Cryptique, in no other way), and choices are picked with the pointer
  or fixed number keys.

Later work that was discussed but is not part of this slice is listed in [backlog.md](backlog.md).

## User Scenarios & Testing *(mandatory)*

In these stories the **player** plays a game built on the library, and the **developer** builds that game.

### User Story 1 - Play a dialogue without precise keyboard use (Priority: P1)

A player advances lines and picks choices with whatever they can use: pointer click, touch, keyboard or gamepad.

**Why this priority**: without it, some players cannot get through a dialogue at all.

**Independent Test**: play a dialogue with a choice from start to end using only the pointer, then only a gamepad, then
only the keyboard.

**Acceptance Scenarios**:

1. **Given** a line is fully shown, **When** the player clicks or taps the dialogue, **Then** the next step appears.
2. **Given** a line is still being revealed, **When** the player gives the advance input, **Then** the whole line is shown
   and the dialogue does not advance.
3. **Given** choices are shown, **When** the player moves with keyboard or gamepad and confirms, **Then** the highlighted
   available option is chosen, and the highlight is visible at all times.
4. **Given** choices are shown with an unavailable option, **When** the player moves through them, **Then** that option
   cannot be confirmed.
5. **Given** the developer assigned other keys or buttons to advance, **When** the player uses them, **Then** they advance
   and the replaced ones no longer do.

---

### User Story 2 - Adjust reading while playing (Priority: P2)

A player sets how fast text appears, whether lines advance by themselves and how long they stay, and whether choices have
a time limit.

**Why this priority**: it removes the main reading barriers, and only matters once the dialogue can be operated.

**Independent Test**: during a dialogue, change each setting and observe the effect on the current or next step.

**Acceptance Scenarios**:

1. **Given** text is being revealed, **When** the player sets the speed to instant, **Then** the full line appears at once.
2. **Given** auto-advance is off, **When** the player turns it on, **Then** the shown line advances after its reading time.
3. **Given** auto-advance with a per-character time, **When** two lines of different lengths are shown, **Then** the
   longer one stays longer.
4. **Given** choices with a time limit, **When** the player turns time limits off, **Then** no option is ever picked for
   them.
5. **Given** choices with a time limit, **When** the player chose "twice as long", **Then** the automatic pick happens
   after twice the authored time.

---

### User Story 3 - Voice lines are heard in full (Priority: P3)

With auto-advance on, a voiced line stays until the voice has finished.

**Why this priority**: it is a defect that affects every player of a voiced game, but Cryptique has no voices yet.

**Independent Test**: play a line whose voice lasts longer than the auto-advance delay.

**Acceptance Scenarios**:

1. **Given** auto-advance with a 2 s delay and a 6 s voice, **When** the line is shown, **Then** it advances after the
   voice ends, not before.
2. **Given** a voice shorter than the reading time, **When** the line is shown, **Then** the reading time applies.
3. **Given** a voice is playing, **When** the player advances by hand, **Then** the voice stops and the next step appears.

### Edge Cases

- The input that advances the last line before choices must not also confirm a choice.
- One press must advance one step, even when several input sources report it (for example a click on a choice button).
- A voice set to loop must not block auto-advance for ever: it waits for one play.
- A game without a voice output, or a line without a voice, uses the reading time alone.
- While the game is paused or an options screen is open, no line advances and no choice time runs out.
- Turning time limits back on while choices are shown restarts the time from that moment.
- A choice with no available option is never picked automatically.
- Text shown with formatting marks: reading time counts the visible characters only.

## Requirements *(mandatory)*

### Functional Requirements

**Controls**

- **FR-001**: The player MUST be able to advance a line by pointer click, touch, keyboard and gamepad.
- **FR-002**: The player MUST be able to move between choices and confirm one with keyboard and gamepad, with a visible
  highlight, in addition to the pointer.
- **FR-003**: The developer MUST be able to replace the inputs used to advance and to confirm, without changing library
  code.
- **FR-004**: These controls MUST be usable by a game that has its own dialogue presenter, not only by the ready-made
  dialogue component.

**Reading settings**

- **FR-005**: The developer MUST be able to read and change, while the game runs: text reveal speed (including instant),
  auto-advance on or off, fixed reading delay, additional delay per visible character, and choice time limit (authored,
  multiplied, or off).
- **FR-006**: A change MUST apply to the line or choices already shown, not only to the next ones.
- **FR-007**: The settings MUST be shared by every dialogue of the game, so that a player sets them once.
- **FR-008**: The developer MUST be able to read all setting values and restore them, to save them with the game's own
  save system. The library does not store them.
- **FR-009**: The developer MUST be able to suspend and resume the reading and choice timers.
  While suspended, the line on screen MUST stop too (text reveal and voice), then go on from there.
- **FR-010**: The settings MUST NOT depend on graphs or on dialogue content, so that they can later move to a library of
  their own.

**Voice**

- **FR-011**: Auto-advance MUST NOT happen before the current line's voice has finished one play.

**Compatibility**

- **FR-012**: A game that changes nothing MUST keep its present behaviour, except for FR-011. The new inputs are turned
  on by the developer.
- **FR-013**: All of this MUST behave the same for a standalone dialogue and for a dialogue run inside a game flow, and
  with both kinds of provided dialogue views.

### Key Entities

- **Reading settings**: the player's preferences (reveal speed, auto-advance, fixed delay, delay per character, time
  limit choice). One set per running game.
- **Dialogue controls**: which inputs advance, move between choices and confirm.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A dialogue with choices can be completed with each of pointer only, keyboard only and gamepad only.
- **SC-002**: A player can make every reading setting take effect without restarting the dialogue.
- **SC-003**: 0 voiced lines are cut by auto-advance.
- **SC-004**: With time limits off, a player can leave choices on screen for 10 minutes and nothing is chosen.
- **SC-005**: A developer connects the settings to their own options screen in under 30 minutes using the documentation.
- **SC-006**: An existing game that updates and changes nothing shows no difference apart from the voice fix.

## Assumptions

- The game owns the options screen, its wording and the saving of values; the library ships no screen.
- The new inputs are opt-in, because a game with its own click handling would otherwise advance twice.
- Cryptique is the first game to use this. Its own changes, including moving from ecosystem `v1.4.22`, are not part of
  this feature.
- Text size, contrast, screen reader support and captions are later work.
- Effect on real players is not proven by tests; a try by people concerned is wanted before claiming accessibility.
