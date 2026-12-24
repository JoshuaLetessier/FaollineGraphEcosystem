# Accessibility backlog (after 066)

Noted on 2026-12-24. Nothing here is specified or approved; order is open.

## Cryptique (`B:\Project\Cryptique`)

| Item | Helps with |
|---|---|
| Move from ecosystem `v1.4.22` to the version that ships 066 (breaking changes in between) | required for 066 |
| Reach interactable objects without aiming with the mouse (cycle through them) | motor |
| Text size and dialogue background opacity | low vision |
| Toast types told apart by an icon or a word, not only by the colour of a border (red and green today) | colour blindness |
| Toast duration adjustable, slide animation can be turned off | slow reading, motion |
| Options screen gathering these and the 066 settings | all |
| Puzzle design rules (3 puzzles planned for Everfrost): no clue by colour alone or sound alone, no mandatory timer | colour blindness, hearing, motor |
| Pipeline document lists accessibility as out of scope: revisit | |

## Ecosystem

| Item | Note |
|---|---|
| Settings library independent from graphs | destination of the 066 settings; wait to see what is really reusable |
| Text size, contrast, motion, flashes, separate volumes, mono audio | settings the game applies to its own rendering |
| Descriptive captions (sound, speaker, direction) | translatable with the existing localization |
| Screen reader announcements of lines and choices | Unity 6.3+ covers Windows, macOS, Android, iOS |
| "Where am I" journal for memory and attention | graphquest already holds the states |
| Editor accessibility audit | line without voice, text too long for its time, forced time limit |

## Open ideas

- **Name of the ecosystem**: to reconsider if libraries without graphs multiply.
- **Graphs for accessibility**: possible uses are progressive help or hint sequences written as a graph, and the audit,
  which would read the graphs that already exist. No graph is needed for the settings themselves.
