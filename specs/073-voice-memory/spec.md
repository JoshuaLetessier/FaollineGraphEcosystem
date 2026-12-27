# Feature Specification: Voice memory

**Feature Branch**: `073-voice-memory`
**Created**: 2026-12-27
**Status**: Implemented
**Input**: With Unity's default settings, a game using direct references holds every voice of every language in
memory from launch. Warn the developer, release the voices a dialogue has played once it is over, and document what
to choose.

## Measurements

Phone (8 GB, IL2CPP development build), 10 dialogues of 100 lines, two languages, synthetic voices of 3.8 s, mono,
44.1 kHz. Audio memory in MB.

| Setup | At launch | After one whole dialogue, one line of nine others, then ten lines in the second language | After releasing each voice |
|---|---|---|---|
| Direct references, default import | 675 (2200 voices) | 675 | 2 |
| Direct references, preload off | 1 | 12 (22 voices) | 2 |
| Addressables, default import | 1 | 51 (121 voices) | 2 |

Releasing unused assets (the engine's general call) freed nothing.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The developer learns that all voices load at launch (Priority: P1)

A developer adds voices and keeps the default settings. Before shipping, they are told that all of them will be
loaded at launch, how much that represents, and what to change.

**Why this priority**: the default is the costly case, it grows with every line and language, and nothing shows it.

**Independent Test**: in a project with direct references and voices left on the default import, build and read the
warning; turn preloading off and build again.

**Acceptance Scenarios**:

1. **Given** direct references and at least one voice set to preload, **When** the game is built, **Then** one warning
   gives the number of such voices, their estimated size, and the two remedies (turn preloading off, or use
   Addressables).
2. **Given** no voice set to preload, or a content source other than direct references, **Then** there is no warning.
3. **Given** the same project, **When** the developer looks at the voices in the editor, **Then** the same message is
   visible there, before any build.
4. **Given** the warning, **Then** the build still succeeds and no setting of the project has been changed.

### User Story 2 - Voices leave memory after the dialogue (Priority: P2)

A player goes through many dialogues. The voices of a finished dialogue do not pile up.

**Why this priority**: without it, memory only grows during a session, whatever the content source.

**Independent Test**: play a dialogue to its end and count the voices still loaded.

**Acceptance Scenarios**:

1. **Given** a dialogue that played voices, **When** it ends, gets stuck, or is destroyed with its scene, **Then**
   those voices are no longer loaded.
2. **Given** a voice still used by another running dialogue, **Then** it stays loaded until that one is over too.
3. **Given** a dialogue that goes into a sub-dialogue and comes back, **Then** nothing is released before the whole
   dialogue is over.
4. **Given** a released voice, **When** it is played again (same dialogue again, history replay), **Then** it is heard.
5. **Given** the developer turned the release off, **Then** voices stay loaded as today.

### User Story 3 - The developer knows what to choose (Priority: P3)

The documentation says what each setup costs and which to take.

**Independent Test**: a developer reading only the voice section can pick a setup and apply it.

**Acceptance Scenarios**:

1. **Given** the voice documentation, **Then** it recommends direct references with preloading off by default, and
   Addressables when languages are downloaded separately, voices are updated without republishing, or the project
   already uses them.
2. **Given** that documentation, **Then** it states how to turn preloading off and what it costs when a line starts.

### Edge Cases

- The same voice is used by several lines or graphs: counted once, released only when no dialogue uses it.
- A voice the game also plays itself (outside dialogue) is released with the dialogue if nothing of the dialogue
  system still uses it; the engine reloads it on the next play. The developer can turn the release off.
- A voice still being heard is never released.
- A voice set to preload is released after being played like any other; the ones never played stay loaded, which is
  why the warning of story 1 is needed.
- A project without any voice sees no warning and no change.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The build MUST warn when, with direct references, at least one voice is set to preload, with the count,
  the estimated loaded size and the remedies.
- **FR-002**: The same information MUST be visible in the editor where voices are reviewed.
- **FR-003**: The warning MUST NOT block the build nor change any project setting.
- **FR-004**: The dialogue system MUST release the audio of the voices it played once the dialogue is over, whatever
  the way it ends.
- **FR-005**: A voice in use by another running dialogue, or still being heard, MUST NOT be released.
- **FR-006**: The release MUST be on by default, and the developer MUST be able to turn it off.
- **FR-007**: A released voice MUST play again when asked, without any action from the game.
- **FR-008**: The documentation MUST give the measured costs and the recommended setup.
- **FR-009**: The delay between a line appearing and its voice being heard, with preloading off, MUST be measured on a
  phone and documented before the recommendation is published.

## Success Criteria *(mandatory)*

- **SC-001**: With the measured content set, after a whole 100-line dialogue ends, audio memory is back within 5 MB of
  its value before it.
- **SC-002**: After ten dialogues in a row, loaded voices do not exceed those of the running dialogue.
- **SC-003**: A developer who keeps the default import with direct references sees the warning at their first build.
- **SC-004**: Following the documentation brings the audio memory at launch of the measured set under 5 MB.

## Assumptions

- Voices are the sounds of the voice tables; other sounds of the game are not concerned.
- The warning concerns the localization built into the engine. The external localization package loads through
  Addressables and is not affected.
- Release happens at the end of the whole dialogue, not after each line: the history can replay a line meanwhile.
- A game that plays voices through its own player, not the one of the dialogue system, manages their memory itself.

## Out of Scope

- Loading the next line's voice ahead of time: decided after the delay of FR-009 is known.
- A button that changes the import settings of all voices.
- Voices on choices.
