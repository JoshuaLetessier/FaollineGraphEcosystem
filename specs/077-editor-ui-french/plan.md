# Implementation Plan: French editor windows and inspectors

## Design
- **English is the key.** `Tr.T("English")`, `Tr.F("... {0} ...", value)`. Without French: the English.
- **Tables**: one `Editor/French.cs` per package, a class implementing `IFrenchTexts`, found with `TypeCache` (FR-007).
- **Where**: `graphlogging` Editor, which every package requires already, except `accessibility`, which gets its own
  small `Tr` (FR-009). Both read the same `EditorPrefs` key `Faolline.EditorLanguage` (never in the project, FR-002).
  `accessibility` draws the Preferences page only when `graphlogging` is absent.
- **Audit**: a finding keeps its English for the record (FR-005) and shows the current language.
- **Test** (`graphTest`, which sees every package): scans editor sources for `Tr.T` / `Tr.F` literals and requires a
  French entry with the same `{n}`.
- **Tests and language**: `Tr.Override` lets a test fix the language; the suite is also run once with French chosen.
- Unity's `L10n` is not used: the Editor offers no French.

## Constitution check
Tests first (core and missing-translation test), one class per file, XML docs, minor version bumps.
