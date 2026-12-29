# Implementation Plan: Minimum size of UI Toolkit texts

Proved first (spike, 6000.7.0f1): outside Play, a `UIDocument` on a hidden temporary object resolves font sizes from
classes, parents and element scales.

- `SmallDocumentTextCheck` (accessibility `Editor`): clones each document into a temporary document holding a copy of
  its panel settings. Size on screen = font size (the smallest when it shrinks to fit) × the font's body height ratio ×
  the element's world scale × the panel's factor for 1920×1080.
- The panel's factor follows the panel settings (constant pixel, constant physical, screen size), times their scale.
- A text of a document is reported in the document, once, with the smallest size found.
- `ITextCreator` (public, Editor): a component adds to the measured tree the texts it creates during play.
  `CaptionTextCreator` (accessibility), `DialogueTextCreator` (graphdialoguesystem).
- World space panels and documents without panel settings are skipped.
- Sample `DialogueView.uss`: 26 px or more.
- `accessibility` 0.11.0, `graphdialoguesystem` 0.40.0.
