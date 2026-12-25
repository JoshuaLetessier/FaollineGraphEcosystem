# Feature Specification: Shared accessibility package

**Feature Branch**: `068-accessibility-package`
**Created**: 2026-12-25
**Status**: Draft
**Input**: The reading comfort built for dialogue (specs 066, 067) only covers dialogue texts. Move what is not
specific to dialogue into a package of its own, `com.faolline.accessibility`, used by the ecosystem libraries and
by any game code (first target: Cryptique); each library keeps only what is inherent to it.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The player's text comfort reaches any text of the game (Priority: P1)

A developer installs the accessibility package alone, marks their own texts and the panels behind them (menus,
notices, journals), and offers the player a text size and a background opacity. The marked elements follow.

**Why this priority**: it is what is missing today; a game's own interface stays at its fixed sizes.

**Independent Test**: in a project with only this package, mark a text and a panel in each UI system, change the
two settings while playing, and check that only the marked elements change.

**Acceptance Scenarios**:

1. **Given** a marked text, **When** the player changes the text size, **Then** it changes at once, without code
   from the game beyond the setting itself.
2. **Given** a marked panel, **When** the player changes the opacity, **Then** only its opacity changes.
3. **Given** default settings, **Then** every marked element looks exactly as authored.
4. **Given** a notice created while the game runs and carrying the mark, **Then** it appears at the chosen size.
5. **Given** an unmarked element, **Then** it never changes.

### User Story 2 - One set of settings for the whole game (Priority: P2)

The developer's options screen sets the player's preferences once; the dialogue and the game's own texts obey the
same values, saved and restored together.

**Why this priority**: two sets of settings would drift apart and make the options screen wrong.

**Independent Test**: change the settings once during a dialogue shown next to a marked game text; both follow.

**Acceptance Scenarios**:

1. **Given** a dialogue and a marked text on screen, **When** the text size changes, **Then** both follow.
2. **Given** a dialogue, **Then** everything it did in version 1.7.0 it still does, with the same defaults.
3. **Given** settings saved with version 1.7.0, **When** they are restored, **Then** none is lost or changed.
4. **Given** a marked element inside a dialogue view, **Then** its size is applied once, not twice.

### User Story 3 - Game code obeys the reading and time preferences (Priority: P3)

For what only the game knows how to do (dismissing a notice, timing a puzzle), the developer asks the package how
long to leave a text on screen, how long a time limit should be, and whether the game is suspended behind a menu.

**Why this priority**: it extends the preferences to timed content outside dialogue.

**Independent Test**: ask for the display time of a short and a long text, and for a 10-second limit, under
default settings, lengthened limits and removed limits.

**Acceptance Scenarios**:

1. **Given** extra time per character, **Then** a longer text gets a longer display time; formatting markup does
   not count.
2. **Given** lengthened time limits, **Then** a 10-second limit becomes the multiplied value; removed limits are
   reported as no limit.
3. **Given** the game is suspended, **Then** game code can read it and be told when it changes.

### Edge Cases

- A marked element inside another marked element: its size is applied once.
- A setting changed before the element exists, or while it is hidden: it applies when the element shows.
- A marked element removed or destroyed: nothing fails and nothing is kept for it.
- A text that sizes itself to its area: its limits follow the chosen size.
- A project using only one of the two UI systems installs without the other.
- Play mode entered without a domain reload starts from the defaults.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The package MUST install and work without any other package of the ecosystem.
- **FR-002**: It MUST hold the player's preferences that are not specific to dialogue: text size, text reveal
  speed and instant text, background opacity, auto-advance and its delays, time limits lengthened or removed,
  game suspended; with change notification, capture and restore. Storage stays the game's.
- **FR-003**: Developers MUST be able to make any text follow the text size, and any panel follow the opacity, by
  marking it, without writing code, in both UI systems; the default settings MUST leave the authored appearance.
- **FR-004**: Elements added while the game runs MUST follow like the authored ones.
- **FR-005**: It MUST give the display time of a text from its length and the preferences, and the duration of a
  time limit (or that there is none).
- **FR-006**: The dialogue package MUST use these preferences, keep its 1.7.0 behaviour, and keep only what is
  dialogue: views, controls, history, voice, choices.
- **FR-007**: A text MUST never be scaled twice, whoever scales it.
- **FR-008**: Saved settings from 1.7.0 MUST be restorable unchanged.
- **FR-009**: Installation documents and the module selector MUST list the package, and dialogue users MUST be
  told they now need it.
- **FR-010**: The changelog MUST give each removed name and its replacement.

### Key Entities

- **Reading settings**: the player's preferences, one set per running game.
- **Saved settings**: their copy for the game's save system.
- **Marked element**: a text or panel of the game that follows the settings.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A developer makes an existing text follow the player's size in under a minute, with no code.
- **SC-002**: A project containing only this package passes its tests with no other ecosystem package.
- **SC-003**: All dialogue behaviour checked in specs 066 and 067 still passes.
- **SC-004**: At default settings, no element of a game changes after the package is installed.

## Assumptions

- The settings type loses its dialogue name and namespace; no compatibility alias is kept, version 1.7.0 having
  been released the same day. A game already written against it follows the changelog.
- The package starts at 0.1.0 and the dialogue package goes to 0.31.0; the release is a later decision.
- The typewriter stays in the dialogue views.
- The package draws no options screen.
- Added in 0.2.0: the game may widen or narrow the text size range (0.75–2 by default).
- **Next version of the package** (planned, not in this one): descriptive captions, screen reader announcements
  (Unity 6.3+), input remapping. See [backlog.md](backlog.md).
