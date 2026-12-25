# Faolline Accessibility

**Version**: 0.2.0 — **Unity**: 6000.3+ — no dependencies. The uGUI / TextMeshPro part compiles only when
`com.unity.ugui` is installed.

The player's reading comfort, for any game: text size, background opacity, reading speed and time limits. It draws
no options screen and stores nothing.

## Installation

```
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=com.faolline.accessibility#master
```

## Make your own texts follow (no code)

**UI Toolkit**: add **ToolkitReadingApplier** next to the `UIDocument`, then give your elements a USS class:

| Class | Effect |
|---|---|
| `a11y-text` | the text follows the text size; on a container, all its texts do |
| `a11y-panel` | the background follows the opacity |

Elements added while the game runs follow too.

**Canvas**: add **ReadableText** on a TextMeshPro text and **ReadablePanel** on the graphic behind it (on a prefab,
every instance follows).

At the default settings everything looks exactly as you authored it. A text is never scaled twice, even when a
dialogue view and your marker both handle it. Leave room in your layouts: at 200 % a text needs it.

## Settings

```csharp
using Faolline.Accessibility;

var settings = ReadingSettings.Current;
settings.TextScale = 1.5f;                  // any value between the bounds
settings.MaxTextScale = 3f;                 // your bounds: 0.75 and 2 by default
settings.BackgroundOpacity = 1f;            // -1 keeps the authored one
settings.TextSpeed = 0.5f;                  // or InstantText = true
settings.AutoAdvance = AutoAdvanceMode.On;  // Authored, On, Off
settings.AutoAdvanceDelay = 3f;             // -1 keeps the authored one
settings.DelayPerCharacter = 0.05f;
settings.TimeLimitMultiplier = 2f;          // or NoTimeLimit = true
settings.Suspended = true;                  // while your pause or options screen is open
```

Any value works, not only round steps. `MinTextScale` (0.1 to 1) and `MaxTextScale` (1 or more) are your choice, not
the player's: set them at startup. They are not saved, and a saved size beyond them applies once you widen them.

`Changed` is raised on each real change. Save `settings.Capture()` with your save system and `Apply` it at start
(`ReadingSettingsData` works with `JsonUtility`).

## For what only your game knows

```csharp
float seconds = settings.DisplayTime(noticeText, 3f);          // how long to leave a notice on screen
if (settings.TryGetTimeLimit(30f, out var limit)) StartTimer(limit);   // false: the player wants no limit
if (settings.Suspended) return;                                // freeze your own timers
```

To scale or tint an element yourself: `ToolkitTextScale`, `ToolkitPanelOpacity`, `CanvasTextScale`,
`CanvasPanelOpacity`.

## Not there yet

Descriptive captions, screen reader announcements and input remapping are planned for the next version.
