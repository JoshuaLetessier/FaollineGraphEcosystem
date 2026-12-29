# Feature Specification: Line list and recording script for voice actors

**Feature Branch**: `080-voice-script`

**Created**: 2026-12-29

**Status**: Draft

**Input**: User description: "A list of the lines and a recording script for voice actors." (`ROADMAP.md`, Dialogues;
left out by spec 065.)

## Problem

The *Voices* list shows one dialogue at a time, inside the editor. An actor or a studio has no Unity: the developer
copies lines by hand, dialogue by dialogue, to say what a character has to record.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Get all the lines in one file (Priority: P1)

A developer exports the lines of all the project's dialogues, in one language, into a file opened with a spreadsheet:
who says what, where, with which note, what state the recording is in, and the file name expected for it.

**Why this priority**: it is enough to cost, plan and send a recording session.

**Independent Test**: two dialogues sharing a character; export and filter the spreadsheet on that character.

**Acceptance Scenarios**:

1. **Given** several dialogues, **When** the developer exports, **Then** every line of each is listed once, in the order
   it is told, with dialogue, character, text, voiced or not, take state, note and expected file name.
2. **Given** a language other than the source one, **When** the developer exports, **Then** the source text is beside
   the translated one.
3. **Given** the *Voices* list of one dialogue, **When** the developer exports from it, **Then** only that dialogue is
   in the file.

### User Story 2 - Hand an actor a script to read (Priority: P2)

The developer exports the script of one character: a document readable and printable as it is, with that character's
lines, scene by scene, each with what was said just before and the note for the actor.

**Why this priority**: a spreadsheet lacks the context an actor plays from.

**Independent Test**: export a character who answers two others, and read the document without the project.

**Acceptance Scenarios**:

1. **Given** a character speaking in two dialogues, **When** their script is exported, **Then** it holds their voiced
   lines of both, grouped by dialogue, with the number of lines and words.
2. **Given** a line, **When** it is read in the script, **Then** the line or choice that leads to it is shown before it,
   all of them when there are several.
3. **Given** several characters, **When** the developer exports them all, **Then** each gets a separate script.

### User Story 3 - Send only what is left to record (Priority: P3)

After a first session, the developer exports only the missing voices and those to redo.

**Independent Test**: record one line of three, change the text of another, export what is left.

**Acceptance Scenarios**:

1. **Given** voiced lines recorded, missing, marked *To redo* or changed since their recording, **When** only what is
   left is exported, **Then** the recorded ones that still fit are absent.
2. **Given** a text changed since its recording, **When** it is exported, **Then** the text it was recorded from is shown.

### Edge Cases

- A line with no speaker is listed under *(no speaker)*. A speaker with no asset is listed under its id.
- A line with no text in the chosen language is listed as missing its text, never replaced by another language.
- A dialogue with no table yet: its source texts are exported, and the developer is told.
- No line marked as voiced: no empty script; the developer is told how many lines are not marked.
- Variables such as `{name}` stay visible as written, and the line is flagged: the actor cannot guess the value.
- Formatting tags are not shown in the script; the list keeps the text as written.
- Accents, separators, line breaks and texts starting with `-` or `=` open intact in a spreadsheet, on a French system
  too.
- A dialogue with loops or lines nothing leads to: each line appears once; the unreachable ones come last.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The developer MUST be able to export, from the editor, the lines of one dialogue or of the whole project,
  in one chosen language, with the information of User Story 1.
- **FR-002**: The export MUST be a spreadsheet file and, per character, a script as a document that any browser opens
  and prints.
- **FR-003**: The exported file is how the developer sees the lines of the whole project; the *Voices* list stays per
  dialogue.
- **FR-004**: Each line MUST carry the file name expected for its recording, readable (dialogue, character and a short
  part of the line's id), unique in the project and unchanged when lines are added, moved or reworded. A later batch
  import will match it.
- **FR-005**: The developer MUST be able to limit an export to one character, and to what is left to record.
- **FR-006**: The script MUST contain only lines marked as voiced; the list MUST contain all lines and say which are.
- **FR-007**: An export MUST change nothing in the project, and MUST reflect the edits not yet saved.
- **FR-008**: The commands, messages and headings of the files MUST follow the editor's language, English or French.

## Success Criteria *(mandatory)*

- **SC-001**: A developer gets the script of a character for the whole project in under a minute, without copying a line.
- **SC-002**: On a reference project, the export holds every line exactly once, with the states the *Voices* list shows.
- **SC-003**: An actor can record from the script alone, and name each file from it.
- **SC-004**: Exporting 2 000 lines takes under 30 seconds.

## Assumptions

- Like the *Voices* list, the export needs Unity's localization: CSV mode has no voices.
- Where take states and notes are not stored (`com.unity.localization` package tables), those columns are empty and
  "left to record" means the missing voices.
- A character is a speaker id: the same id in two dialogues is the same actor's work. No list of actors or casting.
- Player choices are not lines to record: they have no voice yet (separate topic). They appear only as context.
- The export is a developer's tool: nothing is added to the game, and no command line or public API to script it.

## Out of Scope

- Importing the recordings in batch (separate topic), and reading back an edited spreadsheet.
- Voices on player choices.
- Estimating durations or costs, and planning sessions.
