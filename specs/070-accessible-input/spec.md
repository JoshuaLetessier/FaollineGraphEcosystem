# Feature Specification: Accessible input

**Feature Branch**: `070-accessible-input`
**Created**: 2026-12-25
**Status**: Draft
**Input**: The accessibility package gives players control over their inputs, following the recommendations of the
large publishers and organisations: safe remapping, hold replaced by press or toggle, stick and analog
sensitivity and inversion. The engine's input system already captures and stores key reassignments; this adds what
it lacks.

## References

- Xbox Accessibility Guideline 107, Input
  (https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/107, archived copy read).
- Game Accessibility Guidelines, Motor (https://gameaccessibilityguidelines.com/full-list/, titles read).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Remap everything without getting stuck (Priority: P1)

A player reassigns any command of the game, including dialogue choices, and can never end up unable to use a menu.

**Why this priority**: remapping is recommended at the first level by both references.

**Independent Test**: with a game declaring a few commands, reassign one onto a key already used, reassign a menu
command, reset, then restart and check the assignments came back.

**Acceptance Scenarios**:

1. **Given** a key already used by another command active at the same time, **When** the player assigns it,
   **Then** the game is told which command holds it, and can swap the two or cancel.
2. **Given** a command declared essential (move in menus, confirm, back, open menu), **Then** no sequence of
   reassignments leaves it without a key on a device that had one.
3. **Given** reassigned commands, **When** they are saved and restored, **Then** they come back unchanged.
4. **Given** a reset, **Then** every command has its authored key.
5. **Given** a reassignment, **Then** the game can show the new key name in its hints at once.
6. **Given** a dialogue, **Then** the keys that pick choices 1 to 9 are reassignable like the others.

### User Story 2 - No holding required (Priority: P2)

For each command the game holds down, the player chooses to hold, to press once to switch it on and again to switch
it off, or, for "hold to confirm", to press once.

**Why this priority**: recommended by both references; holding is a frequent barrier.

**Independent Test**: play a held command and a hold-to-confirm command in each mode.

**Acceptance Scenarios**:

1. **Given** the default, **Then** the command behaves as authored.
2. **Given** toggle, **When** the player presses once, **Then** the command stays active until the next press.
3. **Given** single press on a hold-to-confirm command, **Then** one press confirms.
4. **Given** a toggled command, **When** a pause or options screen opens, **Then** it is switched off and does not
   resume by itself.

### User Story 3 - Sticks and analog controls suit the player (Priority: P3)

The player raises or lowers the sensitivity of each analog control and inverts each stick axis.

**Why this priority**: basic level in the references, and simpler to work around than the two above.

**Independent Test**: change sensitivity and inversion of one stick; only that stick changes.

**Acceptance Scenarios**:

1. **Given** default settings, **Then** values are exactly the authored ones.
2. **Given** a sensitivity, **Then** it can go at least 50 % below and above the default, any value between.
3. **Given** an inverted axis, **Then** only that axis of that control is inverted.
4. **Given** saved settings, **Then** they are restored.

### Edge Cases

- A command made of several keys (four directions) is reassigned one key at a time, each checked for conflicts.
- The same key used by commands never active together is not a conflict.
- Saved data naming a command the game no longer has: ignored, the rest is restored.
- A reassignment is cancelled, times out, or the controller is unplugged: nothing changes.
- Keyboard and controller used together: each command answers both.
- Keyboard layouts differ: the name shown is the player's key.
- A game without the engine's input system installs the package and keeps the reading features.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Any command of a game MUST be reassignable through the package, on keyboard and controller.
  Cancelling a reassignment MUST be possible on the device being reassigned.
- **FR-002**: A conflict between commands that can be active together MUST be reported, with swap or cancel.
- **FR-003**: Commands declared essential MUST never lose their last key on a device.
- **FR-004**: Reassignments, hold modes, sensitivity and inversion MUST be captured and restored together for the
  game's save system, and reset together.
- **FR-005**: For a held command, the player's mode (hold, toggle, single press) MUST apply without the game code
  depending on which was chosen.
- **FR-006**: Toggled commands MUST switch off when the game is suspended.
- **FR-007**: Sensitivity MUST cover at least 50 % to 150 % of the authored value; each axis of each stick MUST be
  invertible.
- **FR-008**: With default settings nothing MUST change in the game.
- **FR-009**: The dialogue's choice keys MUST be reassignable.
- **FR-010**: Without the engine's input system the package MUST still install and work.

### Key Entities

- **Command**: a game action the player can reassign; may be essential, may be held.
- **Input preferences**: the player's reassignments, hold modes, sensitivity and inversion.
- **Conflict**: a key claimed by two commands that can be active together.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: No sequence of reassignments makes a menu unusable.
- **SC-002**: A game completes every held action of the test without any key being held down.
- **SC-003**: A developer offers these choices for an existing command without rewriting how it is read beyond
  asking whether it is active.
- **SC-004**: Dialogue behaviour from version 1.8.0 is unchanged at default settings.

## Assumptions

- The accessibility package goes to 0.3.0, dialogue to 0.32.0.
- The package draws no options screen and no button icons; the engine's samples cover icons.
- Games still using the old input manager get none of these features.
- The game says which commands are essential, held, and active together.
- Not in this version: avoiding repeated presses, a delay between inputs, game speed (the game's), descriptive
  captions and screen reader announcements (still planned).
