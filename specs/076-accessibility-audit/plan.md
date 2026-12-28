# Implementation Plan: Accessibility audit

**Branch**: `076-accessibility-audit` | **Date**: 2026-12-27 | **Spec**: [spec.md](spec.md)

## Technical Context
Unity 6000.7 editor code. `accessibility` 0.5.0 → 0.6.0 (still no dependency), `graphlocalization` 0.15.0 → 0.16.0,
`graphdialoguesystem` 0.34.0 → 0.35.0. Tests: EditMode on throwaway assets, with the audited roots given.

## Constitution Check
Spec first, tests red before code, one class per file, XML docs, semver: met.

## Structure
- `accessibility/Editor`: `IAccessibilityCheck`, `ICaptionExclusion`, `ITextSizer`, `AuditContext`, `AuditFinding`,
  `AuditRecord`, `Auditor`, `AuditWindow`, checks for sounds, catalogues and UI Toolkit.
- `accessibility/Editor.UGUI`, `Editor.InputSystem`: canvas texts, held commands.
- `graphlocalization/Editor.Accessibility`: optional assembly, compiled when `accessibility` is there.
- `graphdialoguesystem/Editor/Accessibility`: voiced lines without text, voices excluded, texts its views size.

## Decisions
- Scenes are read as preview scenes: the open ones are never touched.
- A finding is remembered by check, asset GUID and place inside the asset: moving the asset keeps it.
- The record is `ProjectSettings/AccessibilityAudit.json`.
- A manual check keeps a note; who wrote it is what version control says.
