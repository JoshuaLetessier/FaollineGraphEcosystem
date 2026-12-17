# Feature Specification: Texts and voices together in the dialogue editor

**Feature Branch**: `065-dialogue-voices`
**Created**: 2026-12-16
**Status**: Implemented (2026-12-17), not merged
**Input**: rethink texts and voices from scratch, with what Unity 6.7's built-in localization adds.

## Problem

Giving a line a voice meant ticking a box on the node, building, opening another table, finding the key, then dropping
the file, for each language. The text and its voice were never visible together, and nothing told which recordings were
missing or no longer said the current text.

## Decisions (with the user)

| Question | Decision |
|---|---|
| Where | The line's inspector, and a "Voices" list below the graph |
| Languages | One at a time, with the source text as reference |
| Tracked | A note for the actor, the state of the take, a text changed after its recording |
| Text and voice languages | Two separate settings |
| Unity versions | 6.7 first. 6.3 and 6.6 show texts and voices, without note, state and "text changed" |
| Scope | Lines only; voices on player choices are in `TODO.md` |
| How audio files arrive | Not decided; no batch import |

## Storage

`X_Text` and `X_Audio` stay two tables. Unity 6.7 allows a custom entry holding a text and a voice, but it would tie
their languages together (loading English voices would load the English texts) and does not exist on 6.3 and 6.6. The
views bring them together instead, so nothing has to be migrated.

| Information | Where |
|---|---|
| Line that needs a voice | `LocalizedAssetFlags.Audio`, on the graph |
| Note | Unity's `Comment`, on the shared key of `X_Audio` (also visible in Unity's window) |
| State and recorded text | `VoiceTakeMetadata`, on the entry of each language in `X_Audio` |

## Behaviour

1. No recording is lost by unticking a box or renaming a graph; only deleting the line or emptying the cell removes it.
2. Writing the source text also writes the node's title, so the two cannot differ (see spec 054).
3. Assigning a voice marks the line as voiced, records the current text and sets the take to *Provisional*.
4. Every edit can be undone, and is saved with the graph.
5. Both views show an edit made in the other at once, and share the language.
6. In game, `VoiceLocale` is read at each line. Empty: the language of the texts.
7. An editor Run plays the voices of the chosen language, without fallback: a missing voice is heard as missing.
