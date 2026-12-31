# Changelog

All notable changes to **com.faolline.accessibility** are documented here.
The format is based on [Keep a Changelog](https://keepachangelog.com/) and the project uses
[Semantic Versioning](https://semver.org/).

## [0.12.0]

### Added — contrast
Following XAG 102:
- The audit reports canvas and interface document texts whose contrast is too low, and, apart, those that depend on
  what is behind the interface. `ITextColors` declares the colours a component gives a text.
- `ReadingSettings.HighContrast`, saved with the reading settings. Until the player sets it, it follows the system's
  preference, read by `SystemContrast` on Windows, macOS, iOS, Android and the web (only Windows is verified);
  `SystemContrast.Supplied` gives it elsewhere.
- The caption view honours it; documents with `ToolkitReadingApplier` get the class `a11y-high-contrast`.
  `ToolkitContrast` does the same as the ready-made views.
- Depends on the built-in module `com.unity.modules.androidjni`.

## [0.11.0]

### Added
- The audit reports the texts of interface documents (UI Toolkit) that are too small on the screen judged, including
  the lines of the ready-made caption view. `ITextCreator` tells it which texts a component creates during play.

### Fixed
- The audit no longer takes an empty label or button of the game for an inner part of a Unity control: it is now
  reported when it does not follow the text size.

## [0.10.0]

### Added — volumes, flashes and movement
Following XAG 105, 117 and 118:
- Volume categories the game can add to (`VolumeCategory`, `VolumeCategoryList`), seven of them ready-made, a master
  volume, and `VolumedSource` to give a sound source its volume without code.
- `ReadingSettings.Flashes`, `CameraEffects` and `BackgroundMovement`, saved with the reading settings.
- `VolumeMixer` and `VolumeMixerMap`: the volumes carried by mixer groups, leaving `AudioSource.volume` to the game.
  A mixer and its map for the ready-made categories are shipped.
- The audit reports the sound sources that follow no volume (`IVolumeExclusion` sets some apart), and asks about
  motion, flashes and volumes by hand.

## [0.9.0]

### Added — repeated presses and delay between presses
Following XAG 107 and the Game Accessibility Guidelines:
- `AccessibleInput.Repeated` for a mashed command: the player keeps the button down instead, or presses once
  (`SetRepeatMode`), saved with the input preferences.
- `ReadingSettings.PressDelay` (0 to 1 s, off by default) ignores a second press too soon after the first.
  `AccessibleInput.Pressed`, held commands and the library's dialogue controls honour it.
- A manual check for repeated presses in the audit.

## [0.8.0]

### Added
- The audit reports canvas texts smaller than the minimum of XAG 101, for console, PC and VR, or mobile.

### Changed
- `CaptionView` starts at 26 px instead of 24; sizes already saved are kept.

## [0.7.0]

### Added
- The audit window and its checks in French. Without `graphlogging`, this package draws the Preferences page itself.
- `Tr`, `IFrenchTexts` and a `Phrase` finding (shown translated, saved in English) for your own checks.

## [0.6.0]

### Added — accessibility audit (editor)
- **Faolline > Accessibility > Audit**: what is missing in what goes into the build, set aside with a reason, and a
  list of manual checks. Other libraries and games add checks with `IAccessibilityCheck`.

## [0.5.0]

### Added — sound captions
Following Xbox Accessibility Guidelines 103 and 104 and the Game Accessibility Guidelines:
- `CaptionCatalogue`: each sound described once; `Captions`: signal sounds, read the captions to show.
- `CaptionSource` (captions an `AudioSource` without code) and `CaptionView` (ready-made display).
- Three categories the player turns on or off, off by default, in `ReadingSettings`.

## [0.4.0]

### Changed — BREAKING
- The minimum Unity version is now 6000.7 (Unity 6.7). Earlier versions are no longer tested.

## [0.3.0]

### Added — input (assembly compiled with `com.unity.inputsystem`)
Following Xbox Accessibility Guideline 107 and the Game Accessibility Guidelines:
- `AccessibleInput`: reassignment with conflict detection and swap, essential commands, save and reset. `Rebind` is cancelled on the
  device being reassigned (Start or Escape).
- `HeldInput`: hold, toggle or single press, chosen by the player.
- Sensitivity and inversion of analog commands.

## [0.2.0]

### Added
- `MinTextScale` and `MaxTextScale`: the game chooses the text size range (still 0.75 to 2 by default).

## [0.1.0]

First version, extracted from `com.faolline.graphdialoguesystem` 0.30.0.

- `ReadingSettings`, `ReadingSettingsData`, `AutoAdvanceMode`; `DisplayTime` and `TryGetTimeLimit`.
- UI Toolkit: `ToolkitReadingApplier` (classes `a11y-text`, `a11y-panel`), `ToolkitTextScale`,
  `ToolkitPanelOpacity`.
- uGUI / TextMeshPro: `ReadableText`, `ReadablePanel`, `CanvasTextScale`, `CanvasPanelOpacity`.
