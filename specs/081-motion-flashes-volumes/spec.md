# Feature Specification: Motion, flashes and separate volumes

**Feature Branch**: `081-motion-flashes-volumes`

**Created**: 2026-12-29

**Status**: Draft

**Input**: User description: "Animations, flashes, separate volumes." (`ROADMAP.md`, Accessibility; last topic before
`v1.10.0`.)

**References** (read on 2026-12-29; the Xbox guidelines on their archived Microsoft Learn pages and on docs.xbox.com):
- Xbox Accessibility Guideline 105: volume and mute for music, voice-over, effects, ambient sounds, narration and voice
  chat, independently. It also asks for mono audio.
- Xbox Accessibility Guideline 117: let the player stop moving, blinking or scrolling content on screens with text, and
  turn off camera shake, camera bobbing and motion blur.
- Xbox Accessibility Guideline 118: games should not hold flashes that can cause seizures: about more than three per
  second over about 20 % of the screen, with their own thresholds for red flashes and striped patterns.
- Game Accessibility Guidelines: "Provide separate volume controls or mutes for effects, speech and background / music"
  (Basic for hearing), "Avoid flickering images and repetitive patterns" (Basic; if they cannot be avoided, warn and
  consider an option, and never call anything "epilepsy safe"), "Provide an option to turn off / hide background
  movement" (Intermediate).

## Problem

The player can set how the game reads and how it is controlled, but not how loud each kind of sound is, nor how much it
moves or flashes. The audit already asks about flashes and volumes by hand, and the library gives nothing to answer
with.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Turn the music down and keep the voices (Priority: P1)

A player who cannot follow speech over the music lowers the music, or mutes the ambience, and keeps the voices.

**Why this priority**: a basic recommendation, useful to the most players.

**Independent Test**: a scene with a music, an effect and a dialogue voice; set the music to zero.

**Acceptance Scenarios**:

1. **Given** sounds declared in several categories, **When** the player lowers one volume, **Then** only
   the sounds of that category get quieter, at once, those already playing included.
2. **Given** a master volume, **When** the player lowers it, **Then** all of them get quieter in the same proportion.
3. **Given** the library's dialogue voices, **When** the speech volume changes, **Then** they follow it.
4. **Given** a volume chosen, **When** the game is restarted, **Then** it is still chosen.
5. **Given** a category the game added, **When** the player lowers it, **Then** it behaves as a ready-made one.

### User Story 2 - Turn flashes off (Priority: P2)

A player sensitive to light turns screen flashes off. The game's lightning and hit flashes no longer flash.

**Why this priority**: it can hurt a player.

**Independent Test**: a game that flashes on a hit; turn flashes off and take a hit.

**Acceptance Scenarios**:

1. **Given** flashes turned off, **When** the game is about to flash, **Then** it can know that it must not.
2. **Given** flashes turned off during a looping effect, **Then** the game is told, and can stop it at once.

### User Story 3 - Stop the screen moving (Priority: P3)

A player with motion sickness or attention difficulties reduces screen shake and stops moving backgrounds.

**Why this priority**: it decides whether some players can stay in the game.

**Independent Test**: a game with a shake and an animated menu background; reduce both.

**Acceptance Scenarios**:

1. **Given** the player reduced motion, **When** the game is about to shake or move something, **Then** it can know by
   how much it may.
2. **Given** background movement turned off and a dialogue view with an avatar transition, **When** the speaker changes,
   **Then** the avatar changes without moving.

### User Story 4 - Do not forget a sound, nor to offer the settings (Priority: P4)

The audit reports the sounds that follow no volume, and asks what only a person can check about motion and flashes.

**Independent Test**: a scene with one sound left undeclared; run the audit.

**Acceptance Scenarios**:

1. **Given** a sound source in the build that follows no volume, **Then** it is reported, and can be set aside with a
   reason, alone or with its group.
2. **Given** the manual checks, **Then** they ask about motion, about flashes with the thresholds of XAG 118, and about
   the settings offered to the player.

### Edge Cases

- A game that already fades or changes the level of a sound keeps doing so; the player's volume applies on top, once.
- A sound muted by the player keeps its caption, and a muted voice does not change when a line advances.
- A new sound, spawned after the player chose, starts at the chosen volume.
- Turning a volume back to full gives exactly the authored level.
- Turning flashes off does not make a game safe: the documentation says so, and that flashes above the thresholds
  should be removed rather than left to a setting.
- Settings saved by an earlier version load with everything at full.
- A saved volume for a category the game no longer has is ignored; a category added later starts at full.
- Two categories with the same name stay two categories; a copied category gets its own identity.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The player MUST be able to set, from 0 to 100 %, a master volume and the volume of each category of sound
  the game offers.
- **FR-001a**: The library MUST provide ready-made categories (music, effects, ambience, speech, interface, narration,
  voice chat), usable as they are. The game MUST be able to add its own and to choose which ones it offers, without
  changing the library.
- **FR-002**: The game MUST be able to declare which category each of its sounds follows, with a component next to the
  sound source and no code, and the library MUST apply the player's volumes to them. The values MUST be readable for an
  audio mixer or another audio engine.
- **FR-002a**: The game MUST be able to carry the volume of a category on an audio mixer group instead, leaving the
  sound source's own volume to the game, so that any fade works. A ready mixer MUST be provided for the ready-made
  categories. A category not linked to a group keeps working without a mixer. (Added on 2026-12-29 after the review:
  a fade reading `AudioSource.volume` applied the player's volume again.)
- **FR-003**: The library's dialogue voices MUST follow the speech volume without the game doing anything.
- **FR-004**: The player MUST be able to turn screen flashes off, and the game MUST be able to read it and be told when
  it changes.
- **FR-005**: The player MUST be able to set camera effects (shake, bob, blur) from 0 to 100 %, and to turn background
  movement off; the game MUST be able to read both and be told when they change.
- **FR-006**: With background movement turned off, the library's dialogue views MUST NOT play avatar transitions.
- **FR-007**: These choices MUST be saved and restored with the reading settings the game already saves.
- **FR-008**: A game that declares nothing, with a player who changes nothing, MUST look and sound as before.
- **FR-009**: The audit MUST report the sound sources that follow no volume, and its manual checks MUST cover motion,
  flashes and volumes, in English and French.

## Success Criteria *(mandatory)*

- **SC-001**: Any category can be silenced while the others stay as authored.
- **SC-002**: A game gives its existing sounds their volume without writing code.
- **SC-003**: A game honours the flash and motion settings by testing one value where it starts each effect.
- **SC-004**: On a reference project, the audit lists every sound source left without a volume, and no other.

## Assumptions

- The library draws no options screen and changes no camera, particle or image of the game: it holds the choices, the
  game offers and honours them, except where its own sounds and views are concerned.
- Categories are a flat list under one master volume: no sub-categories. They are separate from the caption
  categories, which do not change.
- Voice chat played by another engine is not applied by the library: the game reads its value.
- Everything starts at full: volumes 100 %, flashes and motion as authored.
- The operating system's motion and flash preferences are not read.
- The typewriter is already covered by the reading settings ("instant text").

## Out of Scope

- Mono audio and contrast (separate topics of `ROADMAP.md`).
- Detecting or filtering flashes and patterns on screen; a seizure warning screen.
- Field of view, camera auto-centring, first or third person view (the game's camera).
