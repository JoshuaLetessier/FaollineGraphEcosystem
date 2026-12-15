# Implementation Plan: Every localization tool works on Unity's built-in localization

**Branch**: `063-builtin-localization` | **Date**: 2026-12-14 | **Spec**: [spec.md](spec.md)

## Steps (each one ends with green suites)

1. **Extract the build rules.** Move plan, carry, seed, orphans and coverage out of `UnityLocalizationSyncer` into
   graphlocalization's Editor assembly, behind a small table-access interface (collections, keys, cells, locales).
   The package backend becomes an implementation of it. No behaviour change: existing tests stay as they are.
2. **Built-in editor backend.** New sub-assembly, constrained to the `com.unity.modules.localizationruntime` module.
   The existing syncer tests become a shared suite run on both backends.
3. **Built-in runtime backend.** String and asset readers behind the existing reader interfaces; provider logic
   (cache, targeted lookup, fallback, `#key`) shared. Manifest records the backend.
4. **Tools.** Check / Update, CSV batch import, language picker, dashboard, settings inspector, module selector.
5. **Addressables.** Content source inherited by new collections; workaround for the missing source at launch, after
   confirming the bug in an interactive session.
6. **Conversion.** `Verify Conversion`, removal of the 062 guard where the new backend takes over, replay of the
   062 experiment.
7. **Release.** graphlocalization 0.12.0, module selector, READMEs with a migration page, CHANGELOGs.

## Testing

- EditMode and PlayMode on 6.6 and 6.7; a fresh 6.7 project without the package; a really converted project, with
  direct references and with Addressables; a Win64 player launched headless for each.
- Batch runs happen on project copies while the dev project is open in the Editor.

## Risks

- Unity's conversion cannot be undone and the dev project outside this package is not under version control: a copy is
  needed before converting it.
- The API is new in 6.7 and may move in later versions; the table-access interface limits what would have to change.
- WebGL cannot load Addressables tables synchronously. Same limit as with the package.
