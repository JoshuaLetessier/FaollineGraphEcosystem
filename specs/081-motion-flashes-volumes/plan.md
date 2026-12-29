# Plan: motion, flashes and separate volumes (spec 081)

**Branch**: `081-motion-flashes-volumes` | **Spec**: [spec.md](spec.md)

## Design

`com.faolline.accessibility/Runtime`:

| Type | Does |
|---|---|
| `VolumeCategory` (asset, `Create > Faolline > Volume Category`) | One category: a generated id, kept when renamed, and a display name. The id of the speech preset is a constant. |
| `VolumeCategoryList` (asset) | The categories a game offers, in order: what an options screen lists. |
| `ReadingSettings` | `MasterVolume`, `Get/SetVolume(category)`, `VolumeOf(category)` (master × category, what a mixer reads), `Flashes`, `CameraEffects`, `BackgroundMovement`; all in `ReadingSettingsData` and `Changed`. |
| `VolumedSource` | On an `AudioSource`: category, and `Volume`, the authored level (what a fade changes). Writes `Volume × VolumeOf` to the source. |

Presets shipped in `com.faolline.accessibility/Volumes/`: the seven categories of FR-001a, and a list offering music,
effects, ambience and speech. A game copies the list to offer others or to add its own.

`com.faolline.graphdialoguesystem`: the voice source gets the speech category when it has none; views skip the avatar
transition when background movement is off.

Editor: audit check *sounds that follow no volume* (same set-aside as other findings); a copied category gets a new id on
import; manual checks for motion, flashes and volumes; French texts.

**Mixer (FR-002a)**: `VolumeMixer` (component) reads a `VolumeMixerMap` (category, group, exposed parameter) and sets
each group in decibels, from `Start` on (Unity ignores it earlier). `VolumedSource` sends a linked sound to the group and
stops writing its volume; a source the game routed outside that group keeps being written. `PlayerVolumes.mixer` and
`DefaultMixerMap` ship in `Volumes/` (the mixer made by script: Unity has no public API to create one).

## Choices

- **A game that writes `AudioSource.volume` itself**: `VolumedSource` compares, after the game's updates, with what it
  wrote last, and takes a different value as the new authored level. Fades that set a value keep working. A fade that
  adds to or subtracts from `AudioSource.volume` would compound the player's volume: it must use `Volume`. Documented.
- **Ids, not asset references, are saved**, so a save survives renaming and moving a category.
- The mixer is optional (the project may have its own, or none). No flash limiter, one setting per effect rejected (decisions of 2026-12-29).
- The README's "Not there yet" list is brought up to date.

## Constitution check

Tests first (EditMode, PlayMode for `VolumedSource` and the views); one class per file; XML docs; no new assembly or
reference; `accessibility` 0.10.0, `graphdialoguesystem` 0.39.0. No violation.
