# Data model

## DialogueReadingSettings (one per running game)

| Field | Default | Meaning | Rule |
|---|---|---|---|
| TextSpeed | 1 | multiplier of the view's characters per second | > 0, clamped to 0.1–10 |
| InstantText | false | show lines at once | |
| AutoAdvance | Authored | Authored, On, Off | |
| AutoAdvanceDelay | -1 | seconds; -1 = authored | -1 or ≥ 0 |
| DelayPerCharacter | 0 | extra seconds per visible character | ≥ 0 |
| ChoiceTimeMultiplier | 1 | multiplies the authored choice time | ≥ 1 |
| NoChoiceTimeLimit | false | never pick for the player | wins over the multiplier |
| TimersSuspended | false | freezes reading and choice timers | not saved |

`Changed` is raised when a value really changes.

`ReadingSettingsData` is the serializable copy of every saved field; `Capture()` and `Apply(data)` convert.
`ResetToDefaults()` restores the table above.

## DialogueControls (one per dialogue presentation)

| Field | Default |
|---|---|
| advance action | Space, Enter, gamepad south |
| advance on pointer / touch | on |
| focus choices | on |
| number keys 1–9 pick a choice | on |

State: unbound → bound to (controller, view) → unbound on destroy or rebind.
