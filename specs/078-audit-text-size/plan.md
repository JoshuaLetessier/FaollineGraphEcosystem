# Implementation Plan: Minimum text size

- `AuditScreen` (console, PC, mobile) and the DPI are saved in the audit record; the default follows the build target.
- `SmallCanvasTextCheck` (accessibility `Editor.UGUI`): size on screen = font size (the smallest when it shrinks to
  fit) × the font's body height ratio × the canvas scaler's factor for 1920×1080 × the local scales below the canvas.
- Texts of prefab instances are judged under the canvas of the scene, and reported once for their prefab.
- A prefab without canvas, never placed in a scene, is not judged.
- `CaptionView` default 24 → 26.
