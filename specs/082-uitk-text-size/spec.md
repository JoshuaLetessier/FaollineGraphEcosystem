# Feature Specification: Minimum size of UI Toolkit texts in the audit

**Feature Branch**: `082-uitk-text-size`

**Created**: 2026-12-29

**Status**: Approved (2026-12-29)

**Input**: User description: "Measure the size of UI Toolkit texts in the accessibility audit." (`ROADMAP.md`,
Accessibility; completes spec 078; first topic of `v1.11.0`.)

**References** (read on 2026-12-29):
- Xbox Accessibility Guideline 101, on
  [docs.xbox.com](https://docs.xbox.com/build/game-principles/accessibility/xag-deep-dives/xag-101-text-display).
  Minimum default body height: console 26 px at 1080p (52 px at 4K); PC and VR 18 px at 1080p (36 px at 4K); mobile
  and streaming 18 px at 100 DPI, 36 px at 200 DPI, 72 px at 400 DPI.
- The same guideline on its
  [archived Microsoft Learn page](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101):
  body height is the descender, x-height and ascender space, and it grows linearly with the DPI on mobile.

## Problem

The audit reports canvas texts that are too small (spec 078), but not those of interface documents (UI Toolkit), which
the library's ready-made views use. A game can pass the audit and still show texts that cannot be read.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Find the interface texts that are too small (Priority: P1)

A developer runs the audit and sees each text of an interface document that will be smaller on screen than the minimum,
with the size it will have, the size it should have, and the text to open.

**Why this priority**: it is the gap left by spec 078.

**Independent Test**: a document shown at 1080p with one text of 12 and one of 30, both sized by a style sheet; only
the first is reported.

**Acceptance Scenarios**:

1. **Given** a text whose body height on screen is under the minimum, **When** the audit runs, **Then** it is listed
   with both sizes and the font size to set.
2. **Given** a size that comes from a style sheet, the theme, a parent or the element itself, **Then** the size the
   game will use is judged.
3. **Given** panel settings that scale the interface, **Then** the size judged is the one on screen, after scaling.
4. **Given** a document without the reading settings applier, **Then** its texts are judged all the same.
5. **Given** a screen chosen in the window (spec 078), **Then** it applies to interface texts as to canvas texts.

### User Story 2 - Measure the texts of the ready-made views (Priority: P2)

Some texts are not written in a document: the ready-made views create them during play (captions, dialogue choices,
history entries). The developer learns when these will be too small too.

**Why this priority**: captions and choices are texts the player must read.

**Independent Test**: a caption view set to 14; run the audit.

**Acceptance Scenarios**:

1. **Given** a caption view whose size is under the minimum, **When** the audit runs, **Then** it is reported.
2. **Given** a dialogue view whose choices are written in the document (fixed slots), **Then** they are judged as any
   other text.

### User Story 3 - The sample dialogue view is readable as imported (Priority: P3)

A developer imports the dialogue system's UI Toolkit sample and runs the audit: none of its texts is too small.

**Why this priority**: its sizes today (16 to 18) are under the console minimum.

**Independent Test**: import the sample, choose console, run the audit.

**Acceptance Scenarios**:

1. **Given** a fresh import of the sample, **When** the audit judges for console at 1080p, **Then** no text of the
   sample is reported.

### Edge Cases

- A text in a world-space panel is not judged.
- A document with no panel settings, its own or a parent's, shows nothing and is not judged.
- An empty label of the game is judged: it is usually filled during play. The empty inner parts of Unity's controls are
  not.
- A text hidden at the start is judged: it can be shown later.
- A text set to shrink to fit is judged at its smallest possible size.
- The same document shown in several places is reported once per text, with the smallest size found.
- A text can be both too small and not following the text size: each finding is set aside on its own.
- Changing the screen judged does not bring back a finding already set aside.
- Findings set aside for canvas texts before this version stay set aside.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The audit MUST report texts of interface documents whose default body height on the judged screen is
  under the minimum, with the computed size, the minimum and the font size to set.
- **FR-002**: The size judged MUST be the one the game will use: style sheets, theme and inline styles, the panel's
  scaling, the scaling of the element and its parents, and the font's own proportions. The player's text size setting
  is not counted.
- **FR-003**: It MUST use the judged screen, the minimums and the DPI of spec 078, with no new setting.
- **FR-004**: It MUST work in a project without the uGUI package.
- **FR-005**: The audit MUST report a ready-made caption view whose size is under the minimum.
- **FR-006**: The audit MUST measure the dialogue choices and history entries created during play: a view can tell the
  audit which texts it will create, a public extension point that games can use for their own views.
- **FR-007**: The checks MUST state what they do not measure: texts created or resized by code (beyond what FR-005 and
  FR-006 cover), styles applied only during play, texts in the world. The canvas check no longer says that UI Toolkit
  texts are not measured.
- **FR-008**: The dialogue system's UI Toolkit sample MUST default to at least 26 px at 1080p. Copies already imported
  are not changed.
- **FR-009**: The window and the findings MUST be available in French.
- **FR-010**: The audit MUST still change no asset and add nothing to the build.

## Success Criteria *(mandatory)*

- **SC-001**: On a reference set of interface texts at known sizes and scalings, every text under the minimum is found
  and none above it.
- **SC-002**: The same text at the same size on screen gets the same verdict on a canvas and in a document.
- **SC-003**: The developer reads from the finding by how much to enlarge the text.
- **SC-004**: The audit of 500 texts stays under 30 seconds.

## Assumptions

- As in spec 078: the judged screen is 1920×1080, and the DPI of a monitor is taken as the one the interface assumes
  when it cannot read it.
- Only documents that go into the build and are placed on an object are judged. A document file loaded by code and
  placed nowhere is not.
- Interface texts too small are a check of their own, next to the canvas one.
- The sample keeps its look apart from the sizes, and follows the 26 px that spec 078 chose for ready-made views,
  whatever platform the game targets.
- Sizes a game has already saved on its caption views are not changed.
- The distance to the screen is not computed.

## Out of Scope

- Contrast, including the 2:1 rule XAG 101 uses to decide which edge pixels count: it is the next topic. It is expected
  to reuse the list of interface texts and how each will look as established here; colours and backgrounds are not read
  by this feature.
- The other parts of XAG 101: spacing, line width, fonts, alignment, resizing up to 200 %.
- Icons and glyphs.
- Editor windows: only the game's interface is audited.
- Enlarging the game's texts automatically.
