# Feature Specification: Contrast of texts against their background

**Feature Branch**: `083-contrast`

**Created**: 2026-12-29

**Status**: Approved (2026-12-30)

**Input**: User description: "Contrast." (`ROADMAP.md`, Accessibility; second topic of `v1.11.0`; left aside by specs
076, 078 and 082.)

**References** (read on 2026-12-29):
- Xbox Accessibility Guideline 102, on
  [docs.xbox.com](https://docs.xbox.com/build/game-principles/accessibility/xag-deep-dives/xag-102-contrast) and its
  [archived Microsoft Learn page](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102).
  Minimum ratio: 4.5:1 for standard text, 3:1 for large text (console 52 px at 1080p; PC and VR 36 px; mobile 36 px at
  100 DPI) and for text of inactive elements, 7:1 in a high contrast mode, which should be provided. Over a background
  that is not solid, the lowest contrasting area counts. Text that is part of a logo or pure decoration has no minimum.
  It also advises a solid background or adjustable opacity behind text, a choice of colours, and borders around text.
- [WCAG 2.2, Contrast (Minimum)](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html): how a ratio is
  computed (1:1 to 21:1, not rounded); a narrow outline counts as part of the letter.
- Game Accessibility Guidelines,
  [high contrast between text and background](https://gameaccessibilityguidelines.com/provide-high-contrast-between-text-and-background/)
  (Basic): a plain background, or else strong outlines or shadows, and at least 4.5:1.
- Game Accessibility Guidelines,
  [choice of text colour or contrast](https://gameaccessibilityguidelines.com/provide-a-choice-of-text-colour-low-high-contrast-choice-as-a-minimum/)
  (Intermediate): very high contrast is hard for some players, so offer a choice.

## Problem

The audit judges the size of texts, not whether they can be told from their background: it only asks the developer to
check by eye. The player can make a background more opaque, which helps only where there is already a panel of a
suitable colour, and cannot ask the game for stronger colours.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Find the texts that do not stand out (Priority: P1)

A developer runs the audit and sees each text whose colour is too close to the background the interface puts behind it,
with the ratio it has, the ratio it needs, and the text to open.

**Why this priority**: a basic recommendation, and the most common complaint after text size.

**Independent Test**: on an opaque dark panel, one white text and one dark grey text, once on a canvas and once in an
interface document; only the grey ones are reported.

**Acceptance Scenarios**:

1. **Given** a text on an opaque plain background with a ratio under the minimum, **When** the audit runs, **Then** it
   is listed with both ratios.
2. **Given** a large text, **Then** it is judged at 3:1; **Given** a disabled control, **Then** also at 3:1.
3. **Given** colours that come from a style sheet, the theme, a parent or the element itself, or see-through layers one
   over another, **Then** the colours seen on screen are judged.
4. **Given** a text with an outline that reaches the ratio against it, **Then** it is not reported.

### User Story 2 - Know what the audit cannot tell (Priority: P2)

Behind many texts there is an image, the 3D scene or a video, which an editor audit does not see. The developer is told
which texts depend on it, and is not told that they are fine.

**Why this priority**: in a game this is the common case, and silence would mislead.

**Independent Test**: a white text with nothing behind it, and another on an opaque dark panel; only the first is listed,
as one to check.

**Acceptance Scenarios**:

1. **Given** a text whose ratio depends on what is behind the interface, **Then** it is listed apart from the failing
   ones, as to check.
2. **Given** a see-through panel dark or light enough for the text to pass over any background, **Then** the text is not
   listed.
3. **Given** a text that would fail over any background, **Then** it is reported as too low.
4. **Given** an image or a textured element behind a text, **Then** the text is listed as to check.

### User Story 3 - Play with stronger contrast (Priority: P3)

A player with low vision turns high contrast on. The library's ready-made views become easier to read, and the game is
told so that it can change its own colours.

**Why this priority**: the guideline asks for it, but it needs work from the game.

**Independent Test**: show a dialogue and a caption; turn high contrast on, then restart.

**Acceptance Scenarios**:

1. **Given** high contrast turned on, **Then** every text of the ready-made views reaches 7:1 against its background,
   over any scene, and turning it off gives the authored look back.
2. **Given** the game's own interface, **When** the setting changes, **Then** the game is told, and can restyle it
   without code in an interface document.
3. **Given** high contrast chosen, **When** the game is restarted, **Then** it is still chosen.
4. **Given** a system that asks for more contrast and a player who never chose in the game, **When** the game starts,
   **Then** high contrast is on; **Given** a player who turned it off in the game, **Then** it stays off.

### User Story 4 - Judge the texts the ready-made views create or colour (Priority: P4)

Captions, choices and history entries are created during play, and each speaker's name takes the speaker's colour. The
developer learns when one of them will not stand out.

**Why this priority**: speaker colours are picked by the developer and easily too dark.

**Independent Test**: a speaker with a dark blue name shown on the sample's dark panel; run the audit.

**Acceptance Scenarios**:

1. **Given** a speaker colour too close to the dialogue panel, **Then** it is reported with the speaker's name.
2. **Given** a fresh import of the dialogue system's UI Toolkit sample, **Then** the audit reports none of its texts,
   too low or to check.

### Edge Cases

- A text hidden or fully transparent at the start is judged as it will look once shown.
- A text whose colour is a gradient is judged on its least contrasting colour.
- A text in the world is not judged, as for sizes.
- Logo or decorative text is set aside with a reason, as any finding.
- A text shown in several places, or both too small and too faint, follows the rules of specs 078 and 082: one finding
  per text and per check, with the worst case, set aside on its own.
- Changing the screen judged changes which texts are large.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The audit MUST report canvas and interface document texts whose contrast ratio is under the minimum of
  XAG 102, with the ratio found and the ratio needed.
- **FR-002**: The minimum MUST be 3:1 for large texts (body height at least the large size of XAG 102 on the judged
  screen) and for texts of disabled controls, and 4.5:1 for the others.
- **FR-003**: The colours judged MUST be those seen on screen: text colour, tints, transparency of the element and its
  parents, and the plain backgrounds behind it in the same canvas or document. The player's settings are not counted.
- **FR-004**: When the ratio depends on something the audit cannot know (the scene, an image, a video, another canvas or
  document), the audit MUST report the text as to check, unless it passes or fails whatever is there.
- **FR-005**: An outline at least 1 px wide on screen MUST count as the background of the letters. Shadows do not.
- **FR-006**: The audit MUST judge the captions, dialogue choices, history entries and speaker name colours of the
  ready-made views, and games MUST be able to declare the same for their own views.
- **FR-007**: The checks MUST state what they do not measure: colours changed by code (beyond FR-006), focus, hover and
  pressed states, coloured words inside a text, texts in the world, images and icons. The manual contrast check stays,
  and also asks about texts over images and the scene, and about important icons and meters.
- **FR-008**: The dialogue system's UI Toolkit sample MUST pass both checks as imported. Copies already imported are not
  changed.
- **FR-009**: The player MUST be able to turn high contrast on; the game MUST be able to read it and be told when it
  changes. It is off by default and saved with the reading settings.
- **FR-010**: The ready-made views MUST honour it, reaching 7:1 over any background.
- **FR-011**: The game MUST be able to give its interface documents their high contrast colours with styles alone.
  The audit does not judge these colours: a manual check asks for 7:1.
- **FR-012**: The window and the findings MUST be available in French.
- **FR-013**: The audit MUST still change no asset and add nothing to the build. A game MUST look as before unless its
  player, or the player's system, asks for high contrast.
- **FR-014**: As long as the player has not chosen, high contrast MUST follow the system's contrast preference, read on
  Windows, macOS, iOS, Android and the web. Unity does not give it (6.7: `AccessibilitySettings` has font scale, bold
  text and closed captions only), so the library reads it itself. Elsewhere, consoles included, the game MUST be able
  to supply the value. A value that cannot be read counts as off.

## Success Criteria *(mandatory)*

- **SC-001**: On a reference set of texts with known colours and backgrounds, every text is sorted as expected: too low,
  to check, or passing.
- **SC-002**: No text is left out of the list unless it reaches its minimum over any background.
- **SC-003**: The same colours get the same verdict on a canvas and in a document.
- **SC-004**: With high contrast on, every text of the ready-made views reaches 7:1.
- **SC-005**: The audit of 500 texts stays under 30 seconds.
- **SC-006**: In a Windows player with a contrast theme on, a game never set by its player starts in high contrast.

## Assumptions

- The library picks no colour for the game: its only colours are those of its own ready-made views.
- Texts to check are one group of findings of their own, which the developer can set aside together with a reason.
- Large text is measured by body height, as in specs 078 and 082, although XAG 102 only gives pixels.
- The judged screen is the one chosen for text sizes; no new audit setting.
- Only contrast is read from the system here; motion and flashes keep the choice of spec 081.
- Only Windows can be checked on the development machine; the other platforms are stated as not verified until tried
  on a device.
- Background opacity keeps its behaviour; high contrast is separate from it.

## Out of Scope

- Contrast of what is not text: icons, meters, control borders, characters and platforms. A tool cannot tell which
  matter.
- Judging a text against the pixels of an image or of a running game.
- Colour blindness and information given by colour alone (XAG 103, already a manual check).
- Correcting the game's colours automatically.
- Editor windows: only the game's interface is audited.
