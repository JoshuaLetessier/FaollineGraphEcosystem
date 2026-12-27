# Implementation Plan: Sound captions

**Branch**: `074-sound-captions` | **Date**: 2026-12-27 | **Spec**: [spec.md](spec.md)

## Technical Context
Unity 6000.7, C#. `com.faolline.accessibility` 0.4.0 → 0.5.0, still without dependency: the display uses UI Toolkit,
part of the engine. Tests: EditMode, with the clock advanced by hand.

## Constitution Check
Spec first, tests red before code, one class per file, XML docs, semver: met.

## Structure (`com.faolline.accessibility/Runtime`)
- `CaptionEntry`, `CaptionCatalogue` (asset), `CaptionCategory`, `CaptionLoop`, `CaptionDirection`, `ShownCaption`.
- `Captions`: what is heard now and which captions show. `CaptionClock`: advances it in play.
- `CaptionSource`: signals the sounds of an `AudioSource`. `CaptionView`: the ready-made display.
- `ReadingSettings`: the three categories, off by default, saved with the rest.

## Decisions
- Reading time: 1.5 s + 0.05 s per character, plus the player's extra time per character.
- One caption per entry; it takes the place of the latest signal.
- Out of view: outside the camera's horizontal field; behind beyond 135°.
- A category turned off hides without forgetting: an alarm still sounding shows when turned on.
- `PlayOneShot` cannot be seen on an `AudioSource`: the game signals those itself.
