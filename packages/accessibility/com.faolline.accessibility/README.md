# Faolline Accessibility

**Version**: 0.11.0 — **Unity**: 6000.7+ — no dependencies. The uGUI / TextMeshPro part compiles only when
`com.unity.ugui` is installed, the input part only with `com.unity.inputsystem`.

The player's comfort, for any game: text size, background opacity, reading speed and time limits, captions for the
sounds that are not speech, separate volumes, and less flashing and movement. It draws no options screen and stores
nothing.

## Installation

```
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/accessibility/com.faolline.accessibility#master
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

## Volumes

Each kind of sound has a **category**, and the player sets the volume of each, under one master volume.

1. Put **Volumed Source** next to each `AudioSource` and choose its category. No code.
2. In your options screen, list the categories of a **Volume Category List** and call
   `ReadingSettings.Current.SetVolume(category, value)` (`MasterVolume` for everything).

Ready-made categories are in `Volumes/`: music, effects, ambience, speech, interface, narration and voice chat, with a
list offering the first four. Copy the list to offer others. For your own kind of sound, `Create > Faolline >
Accessibility > Volume Category`. Show `category.DisplayName`, translated by your game.

### With an audio mixer (recommended if your game fades sounds)

Put **Volume Mixer** in your first scene with `Volumes/DefaultMixerMap`. The sounds of each ready-made category then go
to a group of `Volumes/PlayerVolumes.mixer`, which carries the player's volume: `AudioSource.volume` stays yours, and
any fade works. Nothing else changes.

With your own mixer: one group per category, expose each group's volume (right-click *Volume*), and list category,
group and name in a `Create > Faolline > Accessibility > Volume Mixer Map`. Give these groups names no other group of
the mixer has. Then:

- Never set the volume of a player's group yourself; fade or duck a group under it.
- A source you route to your own group keeps it when that group is under the player's one, or in a mixer of yours
  whose output goes there. Otherwise the player's volume is written into the source, as below. A player's group belongs
  to its category: a source of another category put there is moved to its own.
- A snapshot no longer drives a volume once the player's value was set on it. On the Web, only group volumes work: no
  mixer effects.
- A category left out of the map, or whose parameter is not exposed, works as below.

The shipped mixer cannot be edited inside the package: you cannot add a group to it or connect its output to your own
mixer, so your snapshots and ducking do not reach the sounds routed to it. To combine them, or to carry a category of
your own, use your own mixer as above.

### Without a mixer

The source plays at your level times the player's volume, and `AudioSource.volume` then holds that product. You may
**set** it to a value of your own: it becomes your level. A fade that **reads** it (from the current volume, towards
another, or by steps) must use `VolumedSource.Volume` instead, or the player's volume would apply again. For an `AudioMixer`, FMOD or a voice chat, read `ReadingSettings.Current.VolumeOf(category)`
(master included) and listen to `Changed`. Dialogue voices of `graphdialoguesystem` follow speech by themselves. A voice source the audit still reports (one
your own code plays through) needs the component with the *Speech* category.

## Flashes and movement

The library holds the choices; your game honours them where it starts an effect.

| `ReadingSettings.Current` | Default | Your game |
|---|---|---|
| `Flashes` | true | does not flash when false |
| `CameraEffects` | 1 | multiplies shake, bobbing and blur by it |
| `BackgroundMovement` | true | stops moving backgrounds and decorations when false |

`Changed` says when to stop an effect already running. Dialogue views skip their avatar transitions when background
movement is off. Turning flashes off does not make flashing content safe: remove flashes of more than three a second
over a large part of the screen ([XAG 118](https://learn.microsoft.com/gaming/accessibility/xbox-accessibility-guidelines/118))
rather than leaving them to a setting.

All of these are part of `Capture()` and `Apply()`.

## Sound captions

For a player who cannot hear them: "[A door slams]", and from which side. Describe the sounds that carry information
the picture does not show; speech keeps its own subtitles.

1. **Create > Faolline > Accessibility > Caption Catalogue**, one entry per sound: its audio files, the text, the
   category (sound, ambience, music) and its importance.
2. Add **CaptionView** to a `UIDocument` that has panel settings.
3. Add **CaptionSource** next to each `AudioSource` to caption, with the catalogue. Or signal sounds yourself, whatever
   plays them:

```csharp
Captions.Current.Play(catalogue, clip, position);                      // position: null for music
Captions.Current.Play(entry, position, looping: true, source: this);   // another audio engine
Captions.Current.Stop(entry, this);                                    // ... when the loop ends
Captions.Current.Translate = key => myTranslations.Get(key);           // entries with a text key
```

4. **Turn the categories on**: all are off until you or the player do. Put them in your options screen, and turn them
   on by default or ask before the first sound.

```csharp
ReadingSettings.Current.SetCaptioned(CaptionCategory.Sound, true);     // saved with the other settings
```

| A looping sound | Its caption |
|---|---|
| **Once** (default) | shown when it starts, then gone |
| **Repeat** | comes back every *Repeat Seconds* while it plays |
| **Stay** | stays until it stops |

A caption stays as long as the longest of: its sound (loops excepted), the time to read it, its *Minimum Seconds*.
Two show at once (`MaxShown`, up to 3), the most important then the newest, in lines of 40 characters. A sound out of
the camera's view shows left, right or behind (`Listener` to hear from elsewhere). Text size, background opacity and
`Suspended` apply. `PlayOneShot` cannot be seen on an `AudioSource`: signal those yourself.

Your own display reads `Captions.Current.Shown` each frame: text, entry, direction, seconds left.

## Audit your project

**Faolline > Accessibility > Audit**, then *Run audit*. It looks at what goes into the build (enabled scenes,
resources, preloaded and addressable assets) and never changes it. Each finding says what is missing, who it hinders,
which recommendation asks for it and what to do; *Show* selects the object.

| Check | Looks for |
|---|---|
| Sounds without a caption | sounds in no caption catalogue and not declared as carrying no information |
| Caption catalogues | a sound in two entries, a caption longer than two lines |
| Canvas texts | TextMeshPro and legacy texts without `ReadableText` |
| Canvas texts too small | texts under the minimum of XAG 101 on the screen chosen in the window (console 26 px at 1080p, PC and VR 18 px, mobile 18 px per 100 DPI). Sizes set by code and world texts are not measured |
| Interface texts too small | the same for UI Toolkit documents placed in the build, with the captions and the texts an `ITextCreator` declares. Other texts made by code, play-time styles and world panels are not measured |
| Contrast too low | canvas and UI Toolkit texts under 4.5:1 against what the interface puts behind them, 3:1 for large texts and disabled controls (XAG 102), speaker name colours included |
| Contrast to check | the same texts when it depends on what is behind the interface (scene, image, video, another canvas or document). Set the group aside once checked |
| Interface documents | a `UIDocument` without `ToolkitReadingApplier`, texts without `a11y-text` (elements made by code are not seen) |
| Held commands | input actions with a *Hold* interaction, to check |
| Sounds that follow no volume | `AudioSource`s without a `VolumedSource` and a category |

`graphlocalization` adds the voices loaded at launch, `graphdialoguesystem` the voiced lines without text.

- **Set aside** one finding or a whole group that is not a problem, with the reason; restore it any time.
- **No information**: a sound that tells nothing. For a whole folder: right-click it,
  *Faolline > Accessibility: sounds carry no information*.
- **To check by hand**: what no tool can tell, with a note each.

All of it is saved in `ProjectSettings/AccessibilityAudit.json`: commit it. An audit without findings does not mean
the game is accessible.

**Add your own check**: a class implementing `IAccessibilityCheck` in an editor assembly is found and run.
`ICaptionExclusion` (sounds told otherwise), `IVolumeExclusion` (sources given their volume otherwise) and `ITextSizer` (texts a component sizes itself) work the same way.
`ITextCreator` (texts a component creates during play) adds them to a copy of the document, so that the size and
contrast they will have are judged; `ITextColors` declares the colours a component gives a text.

Contrast is not judged for colours changed by code (beyond `ITextColors`), focus, hover and pressed states, words
coloured inside a text, world texts, images and icons. Canvas rectangles are computed from anchors on a 1920×1080
screen: rotations and layout groups are not replayed. A shadow is not an outline.

## High contrast

`ReadingSettings.Current.HighContrast` is a setting to offer the player. The ready-made views honour it: white on
black, over any scene. Not covered: inline or more specific styles a game puts on the choice buttons, a TextMeshPro
material's face colour, and your own interface. Until the player sets it, it follows the system:

| Platform | What is read |
|---|---|
| Windows | contrast theme |
| macOS, iOS | *Increase contrast* (not yet tried on a device) |
| Android | contrast level (14+), high contrast text (16+) (not yet tried on a device) |
| Web | `prefers-contrast`, `forced-colors` (not yet tried in a browser) |
| Consoles and others | nothing: give it with `SystemContrast.Supplied = () => ...;` at startup |

The player's choice wins and is saved with the reading settings; `FollowSystemContrast()` forgets it.

Your own interface: with `ToolkitReadingApplier`, the document's root has the class `a11y-high-contrast` while it is
on, so styles are enough:

```css
.a11y-high-contrast .hud-label { color: white; background-color: black; }
```

On a canvas, or in code, read the setting and listen to `Changed`. The audit does not judge these colours: aim for
7:1.

## For what only your game knows

```csharp
float seconds = settings.DisplayTime(noticeText, 3f);          // how long to leave a notice on screen
if (settings.TryGetTimeLimit(30f, out var limit)) StartTimer(limit);   // false: the player wants no limit
if (settings.Suspended) return;                                // freeze your own timers
```

To scale or tint an element yourself: `ToolkitTextScale`, `ToolkitPanelOpacity`, `CanvasTextScale`,
`CanvasPanelOpacity`.

## Input (needs the Input System)

```csharp
var input = new AccessibleInput(actionsAsset);     // or the actions one by one; Dispose it with your game
input.MarkEssential(submit);                       // menus must stay usable
input.ActiveTogether("Gameplay", "Always");        // maps active at once; one map's actions already are
input.Apply(saved);                                // InputPreferencesData, saved with input.Capture()
```

**Reassigning.** `Rebind(action, index, done)` waits for the player's next key; `Assign` applies one you chose.
The result says `Conflict` (show the commands in `Conflicts`, then `Swap(result)` or drop it) or
`EssentialWouldBeLost`. `KeyName` is the text for your hints, `Changed` tells you to refresh them.

**Hold, toggle, single press.** Read held commands through `Held`, and let the player choose:

```csharp
var run = input.Held(runAction);
if (run.IsActive) Run();                       // held, or toggled on
var open = input.Held(openAction);             // an action with a Hold interaction
if (open.Confirmed) Open();                    // held long enough, or one press

input.SetHoldMode(runAction, HoldMode.Toggle); // Hold (authored), Toggle, Press
```

Toggled commands switch off when `ReadingSettings.Current.Suspended` is set.

**Repeated presses.** For a command the player must mash (forcing a door, a quick time event), read it through
`Repeated` and give them the choice (XAG 107):

```csharp
var push = input.Repeated(forceAction, heldPerSecond: 5f);
input.SetRepeatMode(forceAction, RepeatMode.Hold);   // or Press, or Authored (mash, the default)

// in Update
if (push.Completed) Open();                          // Press: one press does it all
else if (push.Pressed) Push();                       // one counted press, mashed or held
```

**Delay between presses.** `ReadingSettings.Current.PressDelay = 0.5f;` makes a command ignore a second press for
that long, for hands that press twice without meaning to. It is off by default, goes up to 1 s, and is saved with the
reading settings. Read single presses through `Pressed` so that they honour it:

```csharp
var use = input.Pressed(useAction);
if (use.WasPressed) Use();
```

Held commands and `graphdialoguesystem`'s dialogue controls honour it too. Not concerned: actions your game reads
directly, menus driven by Unity's UI input module, movement and sticks, and mashing the player chose to keep.

**Sticks and analog controls.** `SetSensitivity(look, 1.5f)` (0.1 to 3) and `SetInverted(look, false, true)`; your
code reads the action as before.

The interactive rebinding is Unity's. The player cancels it with Start for a controller key and Escape otherwise:
pass another `cancelPath` to let them assign that control. Games using the old input manager get none of this.

## Not there yet

Screen reader announcements and mono audio.
