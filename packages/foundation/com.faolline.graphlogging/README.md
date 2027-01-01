# Faolline GraphLogging

**Version**: 0.5.0 — **Unity**: 6000.7+ — **Depends on**: nothing

Shared, category-based logging control for the Faolline graph ecosystem. Any package routes its
`Debug.Log`/`Debug.LogWarning` through `Logging` instead of calling Unity's console API directly, and the
user gets one project-wide settings asset to silence noisy categories — without editing lib source.

---

## Installation

See [`../INSTALL.md`](../../../docs/INSTALL.md) for the full install guide (module selector or manual git URL).

```
https://github.com/JoshuaLetessier/FaollineGraphEcosystem.git?path=/packages/foundation/com.faolline.graphlogging#master
```

## What it gives you

- **Four levels**, each taking a `category` string first (and an optional `UnityEngine.Object context`, as in
  `Debug.Log(message, context)`, to keep click-to-ping):
  ```csharp
  using Faolline.GraphLogging;

  Logging.Info("GraphCore.Runtime", "Signal raised: DoorUnlocked");          // diagnostic chatter — off by default
  Logging.Report("GraphCore.Editor", "Generated 12 signal constant(s).");    // result the user asked for — always shown
  Logging.Warning("GraphDialogue.Runtime", "No speaker set for line 12", this);
  Logging.WarningOnce("GraphCore.Runtime", key, "Variable 'hp' not found");  // once per key per session
  Logging.Error("GraphSave.Runtime", "Failed to write slot 'autosave'");     // never gated
  ```
  - **`Info`** is diagnostic chatter (a Run's step trace, an automatic rebuild): **off by default**, turned on per
    lib in the settings when you need it.
  - **`Report`** is the result of something the user explicitly asked for — a Validate button, a menu command, a
    Log action placed in a graph: always shown.
  - **`Warning`** is something probably wrong: on by default, can be silenced per lib. **`WarningOnce`** prints a
    given warning once per key until the next domain reload / play session — for checks that run every frame or
    every evaluation (`ResetWarningsOnce()` forgets them).
  - **`Error`** is never gated — a real problem must always be visible.
- **The lib prefix is added for you**: every line reads `[GraphCore] …` — the category's group — unless the
  message already starts with it (`Logging.Format`). Write the message only.
- **`GraphLoggingSettings`** — a project-wide `ScriptableObject`, loaded from `Resources`, with a per-GROUP
  Info/Warning toggle (see below). No settings asset, or a group not in it yet, means: warnings and errors shown,
  Info hidden.
- **Self-registering categories** — a category (and its group, the first time one of its members logs)
  appears in the settings inspector the first time it logs (`EnsureCategoryKnown`, Editor-only). No
  upfront registry to maintain: as packages adopt `Logging`, their categories just show up.

## Settings UI

**Faolline ▸ Diagnostics ▸ Log Settings** creates (if missing) and selects the settings asset at
`Assets/Resources/GraphLoggingSettings.asset`. Verbosity is set **per group** — the prefix before the
first `.` in a category (e.g. every `"GraphCore.*"` category groups under **GraphCore**) — each group
foldable with its own persistent Info/Warning default: flip a whole package's logging on or off in one
click, and any category discovered later under that group inherits the same default automatically (a lib
silenced today stays silenced as it grows new log call sites, with nothing to revisit). A category row
under an expanded group only needs its own toggle when it must diverge from its group — set one, and it
clears itself automatically the moment it stops diverging, so the exception list never accumulates stale
entries.

## Category naming convention

Categories are `"<Lib>.Runtime"` for runtime code and `"<Lib>.Editor"` for editor code (e.g. `"GraphCore.Runtime"`,
`"GraphDialogue.Editor"`), or `"<Lib>.<Area>"` for a functional area that deserves its own toggle
(`"GraphCore.Context"`, `"GraphLocalization.AutoBuild"`). The part before `.` is the group: the settings UI's
per-lib toggle and the `[Lib]` prefix of every line.

## Adopting this in your own package

1. Add `com.faolline.graphlogging` as a dependency (any tier can — it has none of its own).
2. Replace `Debug.Log`/`LogWarning`/`LogError` call sites with `Logging.Info` / `Report` / `Warning` / `Error`
   under `"<YourPackage>.Runtime"` or `"<YourPackage>.Editor"`; write the message without a `[YourPackage]` tag
   (the prefix is added). Feedback on a click in an editor window (an action refused, a hint) belongs in the window
   (a notification, a status line), not in the console.
3. Nothing else to register — the category appears in the settings asset the first time it actually logs.

## Architecture

```
com.faolline.graphlogging/
  Runtime/
    Logging.cs                    ← the Info/Report/Warning/WarningOnce/Error facade
    GraphLoggingSettings.cs       ← project-wide settings asset (per-group defaults, per-category overrides)
    GraphLoggingSettingsLoader.cs ← Resources.Load wrapper + default asset path
  Editor/
    GraphLoggingMenu.cs           ← Faolline ▸ Diagnostics ▸ Log Settings (create-or-select)
    GraphLoggingSettingsEditor.cs ← grouped, foldable inspector with per-group default toggles
```

## Layering

A T0 foundation leaf with **zero dependencies** — see [`../ARCHITECTURE.md`](../../../docs/ARCHITECTURE.md). Both
`graphcore.Runtime` and `graphlocalization` depend on it directly for exactly this reason: `graphlocalization`
is itself a near-zero-dependency T0 package and could not otherwise share a logging facility with `graphcore`
without breaking that invariant. Any other package, at any tier, can adopt it the same way without pulling in
`graphcore`.

## French editor windows

**Preferences > Faolline** chooses English or French for the windows and inspectors of the Faolline packages; the choice
is yours alone, not the project's. Console messages, menus and field names Unity makes from code stay in English.

In your own editor code, `Tr.T("Save")` and `Tr.F("{0} graphs", count)` show the French given by a class implementing
`IFrenchTexts`, and the English when there is none.
