# Quickstart and manual check

## In a game

1. Add `DialogueControls` next to `DialogueDriver` (or call `Bind` from your own presenter). A Canvas view needs an
   `EventSystem`; UI Toolkit does not.
2. From the options screen, write to `DialogueReadingSettings.Current`.
3. Save `Current.Capture()` with your save system; `Apply` it at start.
4. Set `TimersSuspended` while the options or pause screen is open.

## Manual pass (what tests cannot prove)

On a dialogue with a choice and one unavailable option, for Canvas and for UI Toolkit:

- [ ] Finish it with the mouse only
- [ ] Finish it with the keyboard only
- [ ] Finish it with a gamepad only; the highlight is always visible
- [ ] Finish it by touch (device or Device Simulator)
- [ ] Change speed, auto-advance and time limit during the dialogue
- [ ] A long voice with auto-advance is heard to the end
