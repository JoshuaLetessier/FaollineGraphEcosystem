# Changelog

All notable changes to **com.faolline.accessibility** are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/) and the project uses
[Semantic Versioning](https://semver.org/).

## [0.2.0]

### Added
- `MinTextScale` and `MaxTextScale`: the game chooses the text size range (still 0.75 to 2 by default).

## [0.1.0]

First version, extracted from `com.faolline.graphdialoguesystem` 0.30.0.

- `ReadingSettings`, `ReadingSettingsData`, `AutoAdvanceMode`; `DisplayTime` and `TryGetTimeLimit`.
- UI Toolkit: `ToolkitReadingApplier` (classes `a11y-text`, `a11y-panel`), `ToolkitTextScale`,
  `ToolkitPanelOpacity`.
- uGUI / TextMeshPro: `ReadableText`, `ReadablePanel`, `CanvasTextScale`, `CanvasPanelOpacity`.
