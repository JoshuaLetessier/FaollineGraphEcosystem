# Implementation Plan: Accessible input

**Branch**: `070-accessible-input` | **Spec**: [spec.md](spec.md) | accessibility 0.3.0, graphdialoguesystem 0.32.0

New assembly `com.faolline.accessibility.InputSystem`, compiled only with `com.unity.inputsystem`.

| Topic | Decision | Why |
|---|---|---|
| Entry point | `AccessibleInput`, built by the game over its asset or actions | it declares what is essential and active together |
| Active together | same action map by default, `ActiveTogether(mapA, mapB)` for more | no declaration for the usual case |
| Rebinding | the engine's interactive rebind; the package decides whether to apply | conflicts and essential commands |
| Saved data | own entries keyed by "map/action" and authored path | code-made actions get new ids at every construction |
| Held commands | `HeldInput.IsActive` and `.Confirmed` | the game never knows the mode |
| Sensitivity, inversion | a scale processor added to the binding override | game code reads the action as before |
| Dialogue | `DialogueControls.ChoiceActions`, nine actions | reassignable |

Failing tests first. Behaviour needing device events is tested in PlayMode.
