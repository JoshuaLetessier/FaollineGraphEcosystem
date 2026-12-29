# Plan: repeated presses and delay between presses (spec 079)

**Branch**: `079-repeated-presses` | **Spec**: [spec.md](spec.md)

## Design
- `com.faolline.accessibility/Runtime`: `ReadingSettings.PressDelay` (0..1 s, saved in `ReadingSettingsData`), and
  `PressCooldown`, one per command, measured in real time. The delay lives with the reading settings, not the input
  preferences (FR-006), because the dialogue controls must honour it without an `AccessibleInput`.
- `InputSystem`: `RepeatMode` (Authored, Hold, Press), `RepeatedInput` (`Pressed`, `Completed`), `PressedInput`;
  `AccessibleInput.Repeated/Pressed/SetRepeatMode/GetRepeatMode`; modes saved in `InputPreferencesData.repeats`.
  `HeldInput` applies the delay to confirmations and toggle presses.
- `com.faolline.graphdialoguesystem`: `DialogueControls` applies it to advance, replay and number-key choices.
- Audit: one manual check.

## Constitution check
Tests with the code; one class per file; XML docs; no new assembly or reference; minor version bumps
(accessibility 0.9.0, graphdialoguesystem 0.37.0). No violation.
