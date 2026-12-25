# Feature Specification: Dialogue comfort

**Feature Branch**: `067-dialogue-comfort` (builds on 066, not yet merged)

**Created**: 2026-12-25

**Status**: Draft

**Input**: Finish the accessibility of dialogues before moving Cryptique to the new version.

## Problem

After 066 a dialogue can be operated and paced by the player, but:

- text size and the background behind it are fixed by the author;
- a voice line that was missed cannot be heard again, and past lines can only be listed with one of the two views;
- with a time limit, nothing lets the game show how much time is left;
- while the game's options screen is open, choices behind it can still be focused and confirmed;
- a dialogue started very early can have its first line erased.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Read comfortably (Priority: P1)

A player makes the dialogue text larger and its background more opaque, while playing.

**Why this priority**: low vision; the one reading need 066 left out.

**Independent Test**: change both settings with a line and then choices on screen, in both views.

**Acceptance Scenarios**:

1. **Given** a line on screen, **When** the player sets text size to 150 %, **Then** speaker, line and choices are half
   as large again, at once.
2. **Given** an enlarged text, **When** the player returns to 100 %, **Then** the authored sizes come back exactly.
3. **Given** a see-through background, **When** the player sets opacity to fully opaque, **Then** the background hides
   what is behind it, with its authored colour.

---

### User Story 2 - A dialogue that does not act behind a menu (Priority: P2)

While the game suspends the dialogue, nothing in it can be advanced, focused or chosen, and a dialogue started at any
moment shows its first line.

**Why this priority**: both are defects a game would otherwise have to work around.

**Independent Test**: suspend with choices on screen and try every input; start a dialogue in the frame its view is
created.

**Acceptance Scenarios**:

1. **Given** choices on screen and the dialogue suspended, **When** the player confirms or clicks an option, **Then**
   nothing is chosen.
2. **Given** the game's own menu is open, **When** the player moves with keyboard or gamepad, **Then** focus stays in
   the menu.
3. **Given** the suspension ends, **Then** options that were available are available again, and no other.
4. **Given** a dialogue started in the frame its view appears, **Then** the first line stays on screen.

---

### User Story 3 - Catch what was missed (Priority: P3)

A player hears the current voice again and reads past lines.

**Why this priority**: helps memory, attention and hearing; convenient rather than blocking.

**Independent Test**: replay a voiced line; open the history after three lines, in both views.

**Acceptance Scenarios**:

1. **Given** a voiced line whose voice has ended, **When** the player asks to hear it again, **Then** it plays from the
   start and auto-advance waits for it.
2. **Given** a line without voice, **When** the player asks to hear it again, **Then** nothing happens.
3. **Given** three lines were shown, **When** the player opens the history, **Then** all three appear in order with
   their speaker, in either view, at the chosen text size.

---

### User Story 4 - See the time left (Priority: P4)

A game shows how long remains before a choice is picked for the player.

**Why this priority**: the limit can already be removed; this is for players who keep it.

**Independent Test**: read the remaining time while choices are on screen, then suspend.

**Acceptance Scenarios**:

1. **Given** timed choices, **Then** the game can read the total and the remaining time.
2. **Given** no limit, **Then** the game is told there is none.
3. **Given** the dialogue is suspended, **Then** the remaining time does not move.

### Edge Cases

- Text enlarged so far that choices no longer fit: the sizes are bounded, and laying out stays the game's job.
- A view whose text sizes itself automatically: the setting scales its limits.
- A game that enables or disables a choice button itself while the dialogue is suspended.
- Suspension started before the choices appear: they appear inert.
- Replay while the line is still being revealed: the voice restarts, the text is not affected.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The player's settings MUST include a text size factor and a background opacity, saved and restored with
  the others, and applied at once by both provided views.
- **FR-002**: Their defaults MUST leave the authored appearance untouched.
- **FR-003**: While suspended, the provided views MUST NOT let a choice be focused or confirmed, by any input.
- **FR-004**: A line or choices already shown MUST NOT be erased by the view's own start-up.
- **FR-005**: The player MUST be able to hear the current line's voice again, with a replaceable input.
- **FR-006**: The history of shown lines MUST be available with both provided views.
- **FR-007**: The game MUST be able to read the total and remaining choice time, and whether there is a limit.
- **FR-008**: The library provides no options screen and no time-limit drawing.
- **FR-009**: Everything MUST work for a standalone dialogue, a dialogue inside a game flow and a custom presenter.

### Key Entities

- **Reading settings**: two more player preferences, text size and background opacity.
- **Choice time**: total and remaining time of the choices on screen.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: At 200 % every dialogue text is twice its authored size in both views.
- **SC-002**: With the dialogue suspended, 0 choices can be made with pointer, keyboard or gamepad.
- **SC-003**: 100 % of dialogues started in the same frame as their view show their first line.
- **SC-004**: An existing game that changes nothing looks and behaves as with 066, apart from the two fixes.

## Assumptions

- Text size ranges from 75 % to 200 %.
- The background is the panel behind the line; a custom view applies both settings itself.
- Toast notifications stay in Cryptique: no library here owns them.
- Descriptive captions, screen reader support and the editor audit are later work.
