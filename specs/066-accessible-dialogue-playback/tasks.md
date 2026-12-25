# Tasks: Accessible dialogue playback

Paths are relative to the repo root. `GDS` = `com.faolline.graphdialoguesystem`. Tests are written first.

## Phase 1: Setup

- [x] T001 Create the assembly `GDS/Reading/com.faolline.graphdialoguesystem.Reading.asmdef` (no references) and reference it from `GDS/UI/Runtime/*.asmdef` and both UI test asmdefs
- [x] T002 Declare the new assembly in `com.faolline.graphTest/Tests/EditMode/Architecture/DependencyMatrixTests.cs`
- [x] T003 Record the current test results as baseline

## Phase 2: Foundational

- [x] T004 Tests for defaults, clamping, `Changed`, capture/apply/reset in `GDS/UI/Tests/EditMode/ReadingSettingsTests.cs`
- [x] T005 Implement `DialogueReadingSettings`, `ReadingSettingsData`, `AutoAdvanceMode` in `GDS/Reading/`
- [x] T006 Check engine focus navigation in both UI systems (research R6); record the result in `research.md`

## Phase 3: US1 - Play without precise keyboard use (P1)

- [x] T007 [US1] Tests for pointer advance, first-choice focus, one press one step, unchanged behaviour without the component, in `GDS/UI/Tests/EditMode/DialogueControlsTests.cs`
- [x] T008 [US1] Add `GDS/UI/Runtime/IDialogueInteractiveView.cs`; implement it in `CanvasDialogueView.cs` and `UIToolkitDialogueView.cs`
- [x] T009 [US1] Implement `GDS/UI/Runtime/DialogueControls.cs`
- [x] T010 [US1] Make `GDS/UI/Runtime/DialogueDriver.cs` defer its input to the component
- [x] T011 [US1] Visible focus style in `GDS/Samples~/DialogueUI/UIToolkit/DialogueView.uss`; bind the controls in `GDS/Samples~/GameFlowDialogueBridge/FlowDialogueBridge.cs`

## Phase 4: US2 - Adjust reading while playing (P2)

- [x] T012 [US2] Tests for auto-advance override, per-character time, time limit off and multiplied, suspension, in `GDS/UI/Tests/EditMode/PlaybackReadingSettingsTests.cs`
- [x] T013 [US2] Apply the settings in `GDS/UI/Runtime/DialoguePlaybackController.cs`
- [x] T014 [US2] PlayMode tests for live text speed and instant text in `GDS/UI/Tests/PlayMode/ReadingSpeedPlayModeTests.cs`
- [x] T015 [US2] Read the speed on each frame in `GDS/UI/Runtime/DialogueViewBase.cs`

## Phase 5: US3 - Voice heard in full (P3)

- [x] T016 [US3] Tests for long, short and looping voice in `GDS/UI/Tests/EditMode/VoiceWaitTests.cs`
- [x] T017 [US3] Hold auto-advance while the voice plays in `DialoguePlaybackController.cs`

## Phase 6: Polish

- [x] T018 README, CHANGELOG, version 0.29.0 in `GDS/`; check `INSTALL.md`, `README.md`, module metadata
- [ ] T019 Full EditMode and PlayMode suites on the dev project; Play without domain reload
- [x] T020 Check Unity 6.7 if an editor is available; list the manual pass left for the user (`quickstart.md`)

## Dependencies

T001 → T005 → US1, US2, US3. T006 before T008. US2 and US3 edit the same controller, so they run in order.
MVP: phases 1 to 3.

## Results (2026-12-24)

- 6000.7.0f1: EditMode 1859 passed, 2 skipped; PlayMode 57 passed.
- 6000.3.28f1 (blank project): dialogue package, EditMode 1106 passed with each input mode; PlayMode 18 passed with the Input System, 11 with the legacy input manager (DialogueControls PlayMode tests need the Input System).
- Manual pass with an Xbox gamepad by the user, Canvas and UI Toolkit: passed (dev scene `Assets/AccessibilityTest`).
- Not run: 6000.6, a player build, touch.
- T019 open: Play without domain reload was not tried by hand.
