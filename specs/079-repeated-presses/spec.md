# Feature Specification: Repeated presses and delay between inputs

**Feature Branch**: `079-repeated-presses`

**Created**: 2026-12-29

**Status**: Draft

**Input**: User description: "Repeated presses and a delay between two inputs, following the publishers' and
organisations' recommendations."

**References** (read on 2026-12-29):
- Xbox Accessibility Guideline 107 (archived page): avoid repeated presses within a short time; if unavoidable, offer a
  less demanding input, such as press and hold, or let the player pass.
- Game Accessibility Guidelines, "Avoid repeated inputs (button mashing/quick time events)" (Motor, Intermediate):
  otherwise, a setting to simplify or skip them.
- Game Accessibility Guidelines, "Include a cool-down period (post acceptance delay) of 0.5 seconds between inputs"
  (Motor, Advanced): for tremors and other causes of unwanted double presses.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Play a button-mashing moment without mashing (Priority: P1)

A game asks to press a button many times to force a door. The player chooses to hold the button instead, or to press it
once. The door opens all the same.

**Why this priority**: it can block a player for good.

**Independent Test**: an action needing 10 presses, completed by 10 presses, by holding, or by one press.

**Acceptance Scenarios**:

1. **Given** the game declared a command as mashed, **When** the player keeps the authored way, **Then** each press
   counts once, as today.
2. **Given** "hold", **When** the player keeps the button down, **Then** presses are counted at the rate the game
   declared, and stop when it is released.
3. **Given** "one press", **When** the player presses once, **Then** the game is told the whole action is done.
4. **Given** a mode chosen, **When** the game is restarted, **Then** it is still chosen.

### User Story 2 - Ignore unwanted double presses (Priority: P2)

A player with tremors sets a delay: after a press is accepted, the same command ignores the next one for that time.

**Why this priority**: without it, a shaking hand skips lines and confirms choices unread.

**Independent Test**: with 0.5 s, two presses 0.2 s apart act once; 0.6 s apart, twice.

**Acceptance Scenarios**:

1. **Given** a delay of 0.5 s, **When** a command is pressed again 0.2 s after, **Then** nothing happens.
2. **Given** the delay, **When** another command is pressed within it, **Then** it acts.
3. **Given** the library's dialogue controls, **When** advance is pressed twice quickly, **Then** one line advances.
4. **Given** the game is paused or its time slowed, **Then** the delay is measured in real time.

### User Story 3 - Do not forget to offer it (Priority: P3)

The audit asks, among the checks done by hand, whether every repeated-press moment has another way.

**Independent Test**: run the audit and read the manual checks.

### Edge Cases

- A delay never delays the first press, and does not apply to movement, sticks or triggers read as values.
- A held command is not cut short by the delay: only a new press is ignored.
- A toggle pressed twice within the delay stays as the first press left it.
- Mashing with "hold" and the delay set: the declared rate is not slowed by the delay.
- A command the game reads directly, without the library, is not concerned: the documentation says so.
- Saved preferences naming a command that no longer exists are ignored.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The game MUST be able to declare a command as mashed, with the presses it takes per second when held.
- **FR-002**: The player MUST be able to choose, per such command: as authored, hold, or one press.
- **FR-003**: The game MUST receive each counted press, and be told when one press stands for the whole action.
- **FR-004**: The player MUST be able to set a delay between two presses of a same command, from 0 (default) to 1 s;
  0.5 s is the recommended value to offer.
- **FR-005**: The delay MUST apply to the commands read through the library and to the library's dialogue controls.
- **FR-006**: Both choices MUST be part of the input preferences the game saves, and restored from them.
- **FR-007**: A game that declares and changes nothing MUST behave as before.
- **FR-008**: The audit MUST list this among its manual checks, in English and French.

## Success Criteria *(mandatory)*

- **SC-001**: A mashing moment can be completed with a single press, or with one button kept down.
- **SC-002**: With a delay set, no two presses of a command closer than the delay act twice.
- **SC-003**: A game adds the alternative to an existing mashing moment by changing only how it reads that command.

## Assumptions

- The library draws no options screen: the game offers the choices, as for the other input settings.
- One delay for all commands, not one per command.
- The default rate when held is 5 presses per second.

## Out of Scope

- Slowing down or skipping quick time events (the game's own timing).
- Detecting mashing moments automatically.
- Filtering the menus driven by Unity's own interface module.
