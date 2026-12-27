# Feature Specification: Sound captions

**Feature Branch**: `074-sound-captions`
**Created**: 2026-12-27
**Status**: Implemented
**Input**: Descriptive captions for sounds that are not speech: what a player who cannot hear them needs to know, and
where it comes from. Described once in a catalogue, shown by a replaceable ready-made display, usable by any game,
with or without graphs.

## References

- Xbox Accessibility Guideline 104, Subtitles and captions
  (https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/104, archived copy read).
- Xbox Accessibility Guideline 103, Additional channels for visual and audio cues (same site, archived copy read).
- Game Accessibility Guidelines, Hearing (https://gameaccessibilityguidelines.com/full-list/, titles read).

These give no number for how long a non-speech caption stays, nor which wins when several sounds play at once: those
rules below are our choice, to be tuned by playing.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Know what was heard (Priority: P1)

A player who cannot hear the game is told, in their language, of the sounds that matter.

**Why this priority**: without it, information carried by sound alone is lost to them.

**Independent Test**: describe two sounds, have the game signal them with captions on, and read them on screen.

**Acceptance Scenarios**:

1. **Given** captions on and a described sound, **When** the game signals it, **Then** its text is shown.
2. **Given** a sound that lasts, **Then** the caption stays at least as long as the sound, and never less than the time
   needed to read it.
3. **Given** the same sound signalled again while its caption is shown, **Then** there is still one caption, kept longer.
4. **Given** more sounds than the display has lines, **Then** the most important ones are shown, the newest first among
   equals.
5. **Given** a pause or options screen, **Then** captions stop counting down and resume afterwards.
6. **Given** another language chosen, **Then** the next captions are in it.
7. **Given** a looping sound whose entry says *once* (the default), **Then** it is captioned when it starts and leaves
   like any other caption.
8. **Given** a looping sound whose entry says *repeat*, **Then** its caption comes back at the chosen interval for as
   long as the sound plays.
9. **Given** a looping sound whose entry says *stay*, **Then** its caption stays until the sound stops.

### User Story 2 - Know where it comes from (Priority: P2)

A sound coming from off screen says from which side.

**Why this priority**: "a door slams" without a side helps little when the door is behind.

**Independent Test**: signal a sound on each side of the camera.

**Acceptance Scenarios**:

1. **Given** a sound placed in the world and not in view, **Then** its caption shows left, right or behind.
2. **Given** a sound in view in front of the player, or with no place (music, interface), **Then** no direction.
3. **Given** the player turns while the caption is shown, **Then** the direction follows.
4. **Given** a sound too far to be heard, **Then** no caption.

### User Story 3 - The player chooses what they read (Priority: P2)

**Why this priority**: recommended by the references; too many captions are a barrier of their own.

**Independent Test**: turn each category off and on during play.

**Acceptance Scenarios**:

1. **Given** three categories (game sounds, ambience, music), **Then** each is turned on or off on its own, at any
   time, including before the first sound.
2. **Given** a category turned off, **Then** its captions on screen disappear and no new one appears.
3. **Given** the text size and background opacity settings, **Then** captions follow them.
4. **Given** saved settings, **When** restored, **Then** the choices come back.

### User Story 4 - The developer describes sounds once (Priority: P1)

**Why this priority**: captions that are tedious to write do not get written.

**Independent Test**: from a new project, add one caption and see it, following the documentation only.

**Acceptance Scenarios**:

1. **Given** a catalogue, **When** the developer adds an entry (sounds, text, category, importance), **Then** every
   place that plays one of those sounds can use it.
2. **Given** a sound played by the engine's own audio source, **Then** adding one component is enough for it to be
   captioned when it plays.
3. **Given** another audio engine, **Then** the game signals the sound itself, with its position, in one call.
4. **Given** the ready-made display added to a scene, **Then** captions appear without other work, and the game can
   replace it by its own, receiving text, category, direction and remaining time.
5. **Given** an entry without a text in the current language, **Then** a marker shows which entry lacks it.

### Edge Cases

- A looping sound signalled by the game itself (another audio engine): the game also signals when it stops.
- More *staying* captions than lines: chosen like the others, by importance then recency; one hidden this way comes
  back when a line frees.
- A looping sound that stops: a staying caption still remains long enough to be read; a repeating one stops coming back.
- A sound listed in two entries: the first one is used and the catalogue reports it.
- A very long text: wrapped on at most two lines, and reported to the developer.
- No camera or listener to place a sound against: the caption shows without direction.
- A dialogue subtitle and a caption at the same time: they do not cover each other in the ready-made display.

## Requirements *(mandatory)*

- **FR-001**: The library MUST let a developer describe sounds in a catalogue: sounds, translatable text, category
  (game sound, ambience, music), importance, optionally how long at least it stays, and what a looping sound does:
  shown once (default), repeated at an interval the developer sets, or kept while the sound plays.
- **FR-002**: A game MUST be able to signal a sound, with or without a position in the world, and the end of a looping
  one, whatever plays it.
- **FR-003**: A sound played by an engine audio source MUST be captionable without code.
- **FR-004**: Captions MUST stay the longest of: the sound's length (for loops, as the entry says), the reading time of their text,
  and the entry's own minimum.
- **FR-005**: A repeated sound MUST NOT stack captions.
- **FR-006**: At most two captions MUST be shown at once by default (the game may allow three), chosen by importance
  then recency.
- **FR-007**: A placed sound out of view MUST show left, right or behind, updated while shown.
- **FR-008**: The player MUST be able to turn each category on or off at any time; the choice MUST be savable.
- **FR-009**: Captions MUST follow text size, background opacity and suspension settings.
- **FR-010**: A ready-made display MUST be provided, placed toward the bottom of the screen, and replaceable.
- **FR-011**: The library MUST work with no graph and no other library of the ecosystem, and leave translation to what
  the game uses.
- **FR-012**: Captions MUST be off until the game or the player turns a category on, so that an existing game does not
  change.

### Key Entities

- **Caption entry**: sounds, text, category, importance, minimum time.
- **Caption catalogue**: the entries of a game.
- **Shown caption**: entry, direction, remaining time.

## Success Criteria *(mandatory)*

- **SC-001**: A developer gets a first caption on screen in under 5 minutes following the documentation.
- **SC-002**: A caption appears in the same frame as, or the one after, the signal of its sound.
- **SC-003**: Lines are at most 40 characters and at most two captions show at once at default settings.
- **SC-004**: A player with sound off can tell, in the test scene, what happened and on which side, for every described
  sound.

## Assumptions

- Dialogue speech keeps its own subtitles; captions do not replace them.
- Which sounds matter is the game's decision; the documentation advises describing those carrying information the
  picture does not show.
- Turning captions on by default, or asking at first launch, is the game's choice (FR-012 only sets the library's).

## Out of Scope

- Listing the project's sounds that have no caption: part of the later accessibility audit.
- Captions for speech, automatic transcription.
- Visual effects on the screen edges, vibration.
- Separate volume controls.
