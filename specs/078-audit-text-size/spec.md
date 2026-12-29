# Feature Specification: Minimum text size in the accessibility audit

**Feature Branch**: `078-audit-text-size`

**Created**: 2026-12-29

**Status**: Draft

**Input**: User description: "The accessibility audit reports texts smaller than the recommended minimum."

**Reference**: Xbox Accessibility Guideline 101 (read on 2026-12-29, archived page). Minimum size at default, measured
on the body height (descender + x-height + ascender), in screen pixels:

| Screen | Minimum |
|---|---|
| Console | 26 px at 1080p, 52 px at 4K |
| PC and VR | 18 px at 1080p, 36 px at 4K |
| Mobile and streaming | 18 px at 100 DPI, growing with the DPI (72 px at 400 DPI) |

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Find the texts that are too small (Priority: P1)

A developer runs the audit and sees each canvas text that will be smaller on screen than the minimum, with the size it
will have, the size it should have, and the text to open.

**Why this priority**: a text can follow the player's size setting and still be unreadable before the player finds it.

**Independent Test**: in a canvas designed for 1080p, one text of 12 and one of 30; only the first is reported.

**Acceptance Scenarios**:

1. **Given** a text whose body height on screen is under the minimum, **When** the audit runs, **Then** it is listed
   with both sizes.
2. **Given** a canvas designed for another resolution than the one judged, **When** the audit runs, **Then** the size
   judged is the one on screen, after scaling.
3. **Given** a text that shrinks to fit, **When** the audit runs, **Then** its smallest possible size is judged.
4. **Given** a text made larger only by the player's setting, **When** the audit runs, **Then** its default size is
   judged.

### User Story 2 - Say which screen is targeted (Priority: P2)

The developer chooses the screen the audit judges for: console, PC and VR, or mobile with its DPI. The first choice
follows the platform the project builds for.

**Independent Test**: a 20 px text passes for PC and fails for console.

**Acceptance Scenarios**:

1. **Given** a project never set up, **When** the audit opens, **Then** the screen follows the active build platform.
2. **Given** a screen chosen, **When** a colleague opens the project, **Then** they get the same one.

### User Story 3 - Readable by default (Priority: P3)

The library's own ready-made views start at a size that meets the minimum.

**Independent Test**: add a caption view and read its default size.

### Edge Cases

- A text in the world, not on a screen canvas, is not judged.
- A size that cannot be known without running the game (size set by code, canvas scaled by code) is not judged; the
  check says it does not see these.
- Two checks can report the same text (too small, and not following the setting): each is set aside on its own.
- Changing the screen judged does not bring back a finding already set aside.
- The same text used in several scenes through one prefab is reported once.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The audit MUST report canvas texts, TextMeshPro and legacy, whose default body height on the judged screen
  is under the minimum, with the computed size and the minimum.
- **FR-002**: The computation MUST take into account how the canvas scales and the font's own proportions.
- **FR-003**: The developer MUST be able to choose the judged screen; the default follows the build platform; the choice
  is shared with the project.
- **FR-004**: The check MUST state what it does not measure: interface documents (UI Toolkit), texts made or resized by
  code, texts in the world.
- **FR-005**: The ready-made views of the library MUST default to at least 26 px at 1080p. Sizes a game has already
  saved are not changed.
- **FR-006**: The window and the finding MUST be available in French.
- **FR-007**: The audit MUST still change no asset and add nothing to the build.

## Success Criteria *(mandatory)*

- **SC-001**: On a reference set of texts at known sizes, every text under the minimum is found and none above it.
- **SC-002**: The developer reads from the finding by how much to enlarge the text.
- **SC-003**: The audit of 500 texts stays under 30 seconds.

## Assumptions

- The judged screen is 1920×1080 for console, PC and VR; for mobile, 1920×1080 at 400 DPI unless changed. 4K needs no
  separate choice when the interface scales with the screen.
- The distance to the screen and the contrast of letter edges, which the guideline mentions, are not computed.

## Out of Scope

- Measuring interface documents (UI Toolkit): their size depends on style sheets resolved at run time. Possible later.
- Enlarging texts automatically.
