# Feature Specification: French editor windows and inspectors

**Feature Branch**: `077-editor-ui-french`

**Created**: 2026-12-28

**Status**: Draft

**Input**: User description: "Translate the libraries themselves: editor windows and inspectors in French. Messages stay
in English."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Choose French (Priority: P1)

A developer picks French in the Unity preferences. The libraries' windows and inspectors are then in French. A colleague
on the same project keeps English.

**Why this priority**: without the choice, nothing else can be seen; the graph editor is what is read most.

**Independent Test**: switch the preference, open the graph editor, switch back.

**Acceptance Scenarios**:

1. **Given** a project that never touched the preference, **When** a window of the libraries opens, **Then** it is in
   English, as today.
2. **Given** French chosen, **When** the graph editor opens, **Then** its tabs, buttons, panels, context menus and
   tooltips written by the libraries are in French.
3. **Given** French chosen by one developer, **When** another opens the same project, **Then** their language is
   unchanged and version control shows no modified file.
4. **Given** a window already open, **When** the language changes, **Then** it is in the new language at the latest when
   reopened, without restarting Unity.

### User Story 2 - Every window and inspector (Priority: P2)

The same holds for every window and custom inspector of every package: dialogues and voices, quests, game flow,
localization, import, logging, module selector, accessibility audit.

**Why this priority**: a half-translated tool is more tiring than an English one.

**Independent Test**: with French chosen, open each window and inspector and look for English left.

**Acceptance Scenarios**:

1. **Given** French chosen, **When** each of them is opened, **Then** no English sentence written by the libraries
   remains, apart from the exclusions of FR-006.
2. **Given** the accessibility audit, **When** it runs, **Then** check titles, findings, advice and manual checks are in
   French.
3. **Given** only one package and what it requires are installed, **When** French is chosen, **Then** it works, with no
   extra package to add.

### User Story 3 - Missing translations are noticed (Priority: P3)

Whoever adds a text to a window learns that its French is missing before releasing.

**Why this priority**: otherwise the translation decays with every feature.

**Independent Test**: add a translatable text without French and run the tests.

**Acceptance Scenarios**:

1. **Given** a translatable text with no French, **When** the tests run, **Then** they fail and name it.
2. **Given** that text in a running Editor, **When** it is displayed in French, **Then** it shows in English.

### Edge Cases

- What is saved (node titles given at creation, asset names, the audit record, generated files and keys) is the same
  whatever the language.
- A text with a name or a number in it is translated as a whole sentence, with the value at its French place.
- A French text longer than the English one wraps or widens; it is not cut at the narrowest window size.
- The audit's set-aside list shows the text as it was saved, in English.
- A game or third library that adds a node, a panel or an audit check stays in its own language, unless it provides its
  French.
- Tests give the same result whatever the developer's preference.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Each developer MUST be able to choose English or French in the Unity preferences; English by default.
- **FR-002**: The choice MUST NOT be saved in the project.
- **FR-003**: With French chosen, texts the libraries write in their windows, panels and custom inspectors MUST be in
  French: titles, buttons, labels, tooltips, help boxes, empty states, dialogs, notifications and context menus.
- **FR-004**: A text without French MUST show in English, never as a blank or an identifier.
- **FR-005**: The language MUST NOT change anything saved or built into the game.
- **FR-006**: These stay in English: console messages and exceptions; the Unity top menu and Create menu; field names,
  tooltips and headers that Unity generates from code; package documentation; samples.
- **FR-007**: Another assembly MUST be able to provide French for its own texts.
- **FR-008**: The tests MUST fail for a translatable text without French, and for a French text whose values differ from
  the English one.
- **FR-009**: Using or upgrading a package MUST NOT require adding a package by hand.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A developer switches language in under 30 seconds, without restarting Unity.
- **SC-002**: With French chosen, going through every window and custom inspector shows no English outside FR-006.
- **SC-003**: With English chosen, the windows read as before this feature.
- **SC-004**: Changing the language leaves the project with no modified file.

## Assumptions

- Only French and English; adding a language later should not require rewriting the windows.
- "Messages stay in English" means the console and exceptions. What a window displays, audit findings included, is
  translated.
- Where a custom inspector shows a field name Unity generates, the library may give it an explicit label, which is then
  translated. Default inspectors are left as they are.
- Unity's own package localization is not relied on: to our knowledge the Editor does not offer French (to be verified
  during planning).

## Out of Scope

- The game's texts and the player's language: already handled by localization.
- Translating READMEs and changelogs.
