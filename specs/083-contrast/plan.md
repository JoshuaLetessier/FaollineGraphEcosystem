# Implementation Plan: Contrast of texts

## Runtime (`accessibility` 0.12.0)
- `ReadingSettings.HighContrast`: the player's choice, else `SystemContrast.Requested`. Saved as `highContrast`
  (-1 never chosen, 0, 1). `FollowSystemContrast()` forgets the choice.
- `SystemContrast`: `Supplied` (the game's value) wins; else one reader per platform (Windows `SystemParametersInfo`,
  Android `UiModeManager`/`AccessibilityManager`, iOS UIKit, macOS `NSWorkspace`, web `matchMedia`). Re-read when the
  application gets the focus back.
- UI Toolkit: the class `a11y-high-contrast` on the document's root, plus a shipped style sheet for the elements the
  ready-made views mark. Caption view: opaque black. Canvas dialogue view: white on black, a backing when no panel.

## Audit (`Editor`, `Editor.UGUI`)
- `ContrastRatio`, `ContrastBackdrop`: WCAG ratio over layers, starting from "anything behind"; worst and best case.
- `DocumentTexts`: the document rebuilding of spec 082, shared by the size and contrast checks.
- Two checks per interface kind: too low, to check.
- Canvas rectangles are computed from the anchors on a 1920×1080 screen; rotations and layout groups not replayed.
- `ITextColors`: colours a component gives a text during play (speaker names).
- Colours are blended as stored (gamma); a linear project may differ slightly.

## `graphdialoguesystem` 0.41.0
Views honour high contrast; creators declare colours, disabled choices and speaker colours; sample `DialogueView.uss`.
