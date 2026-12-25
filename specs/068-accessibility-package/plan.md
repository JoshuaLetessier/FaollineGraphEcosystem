# Implementation Plan: Shared accessibility package

**Branch**: `068-accessibility-package` | **Spec**: [spec.md](spec.md) | accessibility 0.1.0, graphdialoguesystem 0.30.0 → 0.31.0

## Layout

| Assembly | Contents | Dependencies |
|---|---|---|
| `com.faolline.accessibility.Runtime` | settings, display time, time limits, UI Toolkit text/panel appliers and component | none |
| `com.faolline.accessibility.UGUI` | TextMeshPro/uGUI appliers and components; compiled only with `com.unity.ugui` | Runtime, TMP, uGUI |

## Decisions

| Topic | Decision | Why |
|---|---|---|
| Never scaled twice | authored values are kept once per element in the appliers, shared by every caller; applying is absolute | FR-007 |
| Marking, UI Toolkit | classes `a11y-text`, `a11y-panel`, and one `ToolkitReadingApplier` component on the `UIDocument` | no code |
| Marked container | its text elements follow; authored sizes are read before any is changed | no compounding |
| Added at runtime | the applier looks every frame, only while a setting differs from its default | FR-004 |
| Marking, Canvas | `ReadableText`, `ReadablePanel` components | follows instantiated prefabs |
| Names | `ReadingSettings`; `TimeLimitMultiplier`, `NoTimeLimit`, `Suspended` | not dialogue-specific |
| Saved data | field names unchanged from 1.7.0 | FR-008 |

Failing tests first. No alias for the removed names.
