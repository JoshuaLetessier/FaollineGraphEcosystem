# Feature Specification: Accessibility audit

**Feature Branch**: `076-accessibility-audit`
**Created**: 2026-12-27
**Status**: Draft
**Input**: An editor audit of the whole project that shows what is missing for players with disabilities, says why and
where, and lists beside it what only a person can check.

## References

- Xbox Accessibility Guidelines 101 (text), 103 (additional cues), 104 (captions), 107 (input), on
  https://learn.microsoft.com/en-us/gaming/accessibility/ (101, 103, 104 and 107 read; the minimum text size of 101 is not checked in this version).
- Game Accessibility Guidelines (https://gameaccessibilityguidelines.com/full-list/).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See what a player would miss (Priority: P1)

A developer opens the audit, runs it, and gets the problems of their project, each one understandable and reachable.

**Why this priority**: the gaps are invisible to someone who does not have the disability concerned.

**Independent Test**: in a project with a sound without caption and a text that does not follow the text size, run the
audit and reach both from the results.

**Acceptance Scenarios**:

1. **Given** a sound in the build with no caption and not declared as carrying no information, **Then** it is listed.
2. **Given** a text on a canvas that does not follow the player's text size, **Then** it is listed with its scene or
   prefab.
3. **Given** an interface document of a build scene that does not apply the player's reading settings, **Then** it is
   listed.
4. **Given** a text of such a document that follows the text size neither itself nor through a parent, **Then** it is
   listed.
5. **Given** a text already sized by the library's own views, **Then** it is not listed.
6. **Given** a command that must be held, **Then** it is listed as to be checked.
7. **Given** a caption listed twice or too long for two lines, **Then** it is listed.
8. **Given** any finding, **Then** it says what is missing, who it hinders, which recommendation asks for it and what to
   do, and selecting it shows the asset or object concerned.
9. **Given** the findings, **Then** they are grouped by check, with their number, and a group can be folded.
10. **Given** a check that finds nothing, **Then** it says so, so that "checked" is not confused with "not checked".

### User Story 2 - Set aside what is not a problem (Priority: P1)

**Why this priority**: a long list of false alarms gets closed and never opened again.

**Independent Test**: set aside one finding and a group, run again, restore one.

**Acceptance Scenarios**:

1. **Given** a finding, **When** the developer sets it aside with a reason, **Then** it no longer shows on the next run.
2. **Given** several findings selected, **Then** they can be set aside at once with one reason.
3. **Given** set-aside findings, **Then** they can be seen, with their reason, and restored.
4. **Given** the project under version control, **Then** the whole team gets the same set-aside list.
5. **Given** an asset moved or renamed, **Then** what was set aside stays so.

### User Story 3 - Check by hand what no tool can (Priority: P2)

**Why this priority**: an audit with no finding must not read as "the game is accessible".

**Acceptance Scenarios**:

1. **Given** the audit, **Then** a list of manual checks is shown beside the findings: colour as the only cue, flashes,
   contrast on screen, an options screen offering the settings, captions on by default or offered before play, separate
   volumes.
2. **Given** a manual check ticked, **Then** it stays ticked, for the whole team, with its note.
3. **Given** the audit's summary, **Then** it counts findings and unticked manual checks apart.

### User Story 4 - Each library adds what it knows (Priority: P2)

**Acceptance Scenarios**:

1. **Given** the localization library installed, **Then** voices all loaded at launch are listed.
2. **Given** the dialogue library installed, **Then** lines with a voice and no text in a language are listed.
3. **Given** a game with its own rule, **Then** it can add a check without changing the library.
4. **Given** none of those libraries, **Then** the audit works with its own checks.
5. **Given** the dialogue library installed, **Then** its voices are not reported as sounds without caption.

### Edge Cases

- A check that fails on a damaged asset: its error shows in its group, the others still run.
- A project with hundreds of sounds: the run shows its progress and can be cancelled.
- Scenes with unsaved changes: the run never loses them.
- A sound both in the build and in a test folder: listed once.
- A sound played only by code from a place the audit cannot see (downloaded content): the audit says what it scanned.

## Requirements *(mandatory)*

- **FR-001**: The audit MUST be run on demand from a window of the editor, and MUST NOT change any asset of the game.
- **FR-002**: It MUST look at what goes into the build (enabled scenes and what they use, resources, addressable
  assets), and say so.
- **FR-003**: Each finding MUST give what, who it hinders, the recommendation, what to do, and lead to its object.
- **FR-004**: Built-in checks MUST cover: sounds without caption, caption catalogue problems, texts not following text
  size (canvas and UI Toolkit), interface documents that do not apply the reading settings, commands that must be held.
- **FR-012**: A text the ecosystem's own views already size MUST NOT be reported.
- **FR-005**: A developer MUST be able to declare a sound, or a folder of sounds, as carrying no information.
- **FR-006**: Findings MUST be set aside with a reason, restorably, in the project, following moved assets.
- **FR-007**: A list of manual checks MUST be shown and its state saved in the project.
- **FR-008**: Other libraries and games MUST be able to add checks and to exclude sounds from the caption check, without
  the accessibility library depending on them.
- **FR-009**: The localization library MUST contribute the launch-loaded voices check, and the dialogue library the
  voiced-line-without-text check.
- **FR-010**: The audit MUST never state that a game is accessible.
- **FR-011**: The audit MUST add nothing to the built game.

### Key Entities

- **Check**: a name, the recommendation it comes from, what it finds.
- **Finding**: check, object concerned, message, advice.
- **Audit record**: set-aside findings with reasons, sounds without information, manual checks; kept in the project.

## Success Criteria *(mandatory)*

- **SC-001**: From a finding, the developer reaches the object in one click.
- **SC-002**: A project with 500 sounds is audited in under 30 seconds.
- **SC-003**: After setting findings aside, a second run with no change to the project shows none of them.
- **SC-004**: Every built-in finding names a published recommendation.

## Assumptions

- No warning at build time in this version; the existing voice warning stays.
- For UI Toolkit, what is written in the interface documents of the build is checked. Elements created by code during
  play are not seen, and a marking added by code is not either: such a text is listed, then set aside. The audit says
  so.
- A held command already handled by the accessibility library cannot be told apart from one that is not: it is listed
  to be checked, and set aside once verified.

## Out of Scope

- Fixing findings automatically.
- Contrast, flash and colour analysis.
- A report file for publishers, running from the command line or in continuous integration.
