# Plan: line list and recording script (spec 080)

**Branch**: `080-voice-script` | **Spec**: [spec.md](spec.md)

## Design

All in `com.faolline.graphdialoguesystem/Editor`, new folder `Script/`. `LocalizedLineTable` already reads texts,
voices, takes and notes, so `graphlocalization` does not change.

| Type | Does |
|---|---|
| `VoiceScriptLine` | One line as exported: dialogue, speaker id, text, source text, voiced, status, take, note, recorded-from text, file name, what leads to it. |
| `VoiceScriptCollector` | Graphs + language → lines, in `DialogueVoicesPanel.InReadingOrder`. Reads only. |
| `VoiceFileNames` | The expected file name. |
| `VoiceScriptCsv` | Lines → the spreadsheet. |
| `VoiceScriptHtml` | Lines of one speaker → the script. |
| `VoiceScriptWindow` | Language, dialogues (all or one), character (all or one), "only what is left", export to a chosen folder. |

Entry points: menu `Faolline/Dialogue/Recording Script`, and an *Export…* button in the *Voices* list that opens the
window on that dialogue. A folder receives `lines_<language>.csv` and one `script_<speaker>_<language>.html` per
character with voiced lines.

## Choices

- **File name**: `<dialogue>_<speaker>_<id>`, without accents or characters a file system refuses. `<id>` is the first
  8 characters of a GUID id; an id written by hand is kept whole. An id written by hand whose characters had to change gets a four-character mark. Two lines that would still get the same name both
  take their whole id, and the export says so. No speaker: `nospeaker`. The extension is the studio's.
  Renaming the dialogue or changing the speaker changes the name; adding, moving or rewording lines does not.
- **Spreadsheet**: CSV, UTF-8 with BOM, separator taken from the system's list separator (`;` on a French system).
  A cell starting with `=`, `+`, `-` or `@` is preceded by a tab so that it is not read as a formula.
- **Script**: one self-contained HTML file with print styles; every text escaped; rich text tags removed.
- **What leads to a line**: the incoming edges, followed back through nodes that say nothing until a line, a player
  choice or the start. A sub-dialogue is named, not entered.
- **Left to record**: voiced and status `MissingVoice`, `VoiceToRedo` or `MissingText`.
- **CSV localization mode**: the window says why it cannot export, with `LocalizedLineTable.Problem`. A dialogue with no
  table yet is exported from its source texts and listed in the report.

## Constitution check

Tests written first and seen failing (EditMode, with `FakeTableStore`); one class per file; XML docs; French text for
each new UI string; no new assembly, reference or public API; `graphdialoguesystem` 0.38.0. No violation.
