# Implementation Plan: Voice memory

**Branch**: `073-voice-memory` | **Date**: 2026-12-27 | **Spec**: [spec.md](spec.md)

## Summary
The dialogue playback releases the audio of the voices it played once the dialogue is over; the editor and the build
warn when directly referenced sounds are preloaded; the READMEs say what to choose.

## Technical Context
Unity 6000.7, C#. Packages: `com.faolline.graphlocalization` 0.14.0 → 0.15.0 and
`com.faolline.graphdialoguesystem` 0.33.0 → 0.34.0 (floor on graphlocalization 0.15.0). Tests: Unity Test Framework,
EditMode, with real imported sound files (audio data can only be unloaded from a clip that has a file).

## Constitution Check
Spec first, tests red before code, one class per file, XML docs, semver: met. Nothing to justify.

## Structure
- `graphdialoguesystem/UI/Runtime/VoiceUsage.cs` (new): how many dialogues hold each voice.
- `.../DialoguePlaybackController.cs`: holds what it plays; releases on end, stuck and teardown; `ReleaseVoices`.
- `.../DialogueDriver.cs`: `releaseVoicesAtEnd` (default on).
- `graphlocalization/Editor/Tables/ITableStore.cs`: `DirectlyReferencedSounds()`, in both stores.
- `graphlocalization/Editor/LocalizedSoundLoading.cs` (new, public): the warning text, or null.
- `graphlocalization/Editor/LocalizedSoundBuildCheck.cs` (new): logs it before a build.
- `graphdialoguesystem/Editor/Window/DialogueVoicesPanel.cs`: shows it.

See [research.md](research.md) and [quickstart.md](quickstart.md).
